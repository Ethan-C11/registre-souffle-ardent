using Microsoft.EntityFrameworkCore;
using Registre.Api.Common;
using Registre.Api.Data;

namespace Registre.Api.Features;

public record ItemRequest(string Name, string? Category, string? Unit, long BuyPrice, long SellPrice, long ContributionValue);
public record ItemDto(
    int Id, string Name, string Category, string Unit, int Quantity,
    long BuyPrice, long SellPrice, long ContributionValue, bool Archived);

public record MovementRequest(MovementKind Kind, int MemberId, int? ItemId, int Quantity, long Gold, string? Reason, bool IsSecret);
public record AdjustmentRequest(int? ItemId, int Quantity, long Gold, string? Reason, bool IsSecret);
public record MovementDto(
    int Id, DateTimeOffset OccurredAt, MovementKind Kind, int? ItemId, string? Item, int Quantity, long Gold, long Value,
    int? MemberId, string? Member, string RecordedBy, int? OrderId, string Reason, bool IsSecret);

public static class InventoryEndpoints
{
    public static void MapInventory(this IEndpointRouteBuilder api)
    {
        var items = api.MapGroup("/items");

        items.MapGet("/", async (RegistreDbContext db, CurrentMember current) =>
        {
            await current.GetAsync();
            return await db.Items.OrderBy(i => i.Category).ThenBy(i => i.Name)
                .Select(i => new ItemDto(i.Id, i.Name, i.Category, i.Unit, i.Quantity,
                    i.BuyPrice, i.SellPrice, i.ContributionValue, i.Archived))
                .ToListAsync();
        });

        items.MapPost("/", async (ItemRequest request, RegistreDbContext db, CurrentMember current) =>
        {
            await current.RequireAsync(Permissions.InventoryManage);
            var item = new Item { Name = "" };
            Apply(item, request);
            db.Items.Add(item);
            await db.SaveChangesAsync();
            return new { item.Id };
        });

        items.MapPut("/{id:int}", async (int id, ItemRequest request, RegistreDbContext db, CurrentMember current) =>
        {
            await current.RequireAsync(Permissions.InventoryManage);
            var item = await db.Items.FindAsync(id) ?? throw RegistreException.NotFound();
            Apply(item, request);
            await db.SaveChangesAsync();
            return new { item.Id };
        });

        items.MapPost("/{id:int}/archive", async (int id, RegistreDbContext db, CurrentMember current, Ledger ledger) =>
        {
            await current.RequireAsync(Permissions.InventoryManage);
            return await ledger.WriteAsync(async () =>
            {
                var item = await db.Items.FindAsync(id) ?? throw RegistreException.NotFound();
                if (!item.Archived && item.Quantity > 0)
                    throw RegistreException.Conflict("Videz les réserves avant de rayer cette marchandise.");
                item.Archived = !item.Archived;
                return new { item.Id };
            });
        });

        api.MapGet("/treasury", async (RegistreDbContext db, CurrentMember current) =>
        {
            await current.GetAsync();
            var secrets = await current.SeesSecretsAsync();
            var gold = await db.Movements.Where(m => secrets || !m.IsSecret).SumAsync(m => m.Gold);
            var goods = await db.Items.SumAsync(i => i.Quantity * i.SellPrice);
            return new { gold, goods };
        });

        var movements = api.MapGroup("/movements");

        movements.MapGet("/", async (
            DateOnly? week, int? memberId, int? itemId, bool? byOrder,
            RegistreDbContext db, CurrentMember current, Calendar calendar) =>
        {
            await current.GetAsync();
            var secrets = await current.SeesSecretsAsync();
            var query = db.Movements.Where(m => secrets || !m.IsSecret);
            if (week is { } day)
            {
                var (from, to) = calendar.Week(day);
                query = query.Where(m => m.OccurredAt >= from && m.OccurredAt < to);
            }
            if (memberId is not null) query = query.Where(m => m.MemberId == memberId);
            if (itemId is not null) query = query.Where(m => m.ItemId == itemId);
            if (byOrder is { } linked) query = query.Where(m => (m.OrderId != null) == linked);

            return await Project(query.OrderByDescending(m => m.OccurredAt).ThenByDescending(m => m.Id).Take(500))
                .ToListAsync();
        });

        movements.MapPost("/", async (MovementRequest request, RegistreDbContext db, CurrentMember current, Ledger ledger) =>
        {
            var actor = await current.RequireAsync(Permissions.MovementsRecord);
            await current.GuardSecretAsync(request.IsSecret);
            if (request.Kind is not (MovementKind.Deposit or MovementKind.Withdrawal))
                throw RegistreException.Invalid("Seuls un apport ou un retrait s'inscrivent ici.");

            var gold = Check.Amount(request.Gold, "Septims", Check.MaxGold);
            var quantity = (int)Check.Amount(request.Quantity, "Quantité", Check.MaxQuantity);
            if (request.ItemId is null) quantity = 0;
            if (quantity == 0 && gold == 0) throw RegistreException.Invalid("Rien à inscrire.");
            var sign = request.Kind == MovementKind.Deposit ? 1 : -1;

            return await ledger.WriteAsync(async () =>
            {
                if (!await db.Members.AnyAsync(m => m.Id == request.MemberId && m.LeftAt == null))
                    throw RegistreException.Invalid("Ce membre ne figure pas au registre.");
                var item = quantity == 0 ? null : await db.Items.FindAsync(request.ItemId);
                if (quantity != 0 && item is null) throw RegistreException.Invalid("Marchandise inconnue.");

                await ledger.RecordAsync(new Movement
                {
                    Kind = request.Kind,
                    MemberId = request.MemberId,
                    RecordedById = actor.Id,
                    ItemId = item?.Id,
                    Quantity = sign * quantity,
                    Gold = sign * gold,
                    Value = sign * (gold + quantity * (item?.ContributionValue ?? 0)),
                    Reason = Check.Text(request.Reason),
                    IsSecret = request.IsSecret,
                });
                return Results.NoContent();
            });
        });

        movements.MapPost("/adjustments", async (AdjustmentRequest request, CurrentMember current, Ledger ledger) =>
        {
            var actor = await current.RequireAsync(Permissions.InventoryAdjust);
            await current.GuardSecretAsync(request.IsSecret);
            var reason = Check.Text(request.Reason);
            if (reason.Length == 0) throw RegistreException.Invalid("Toute correction doit être justifiée.");
            var quantity = request.ItemId is null ? 0 : request.Quantity;
            if (Math.Abs((long)quantity) > Check.MaxQuantity || request.Gold is < -Check.MaxGold or > Check.MaxGold)
                throw RegistreException.Invalid("Nombre hors de mesure.");
            if (quantity == 0 && request.Gold == 0) throw RegistreException.Invalid("Rien à corriger.");

            return await ledger.WriteAsync(async () =>
            {
                await ledger.RecordAsync(new Movement
                {
                    Kind = MovementKind.Adjustment,
                    RecordedById = actor.Id,
                    ItemId = quantity == 0 ? null : request.ItemId,
                    Quantity = quantity,
                    Gold = request.Gold,
                    Reason = reason,
                    IsSecret = request.IsSecret,
                });
                return Results.NoContent();
            });
        });
    }

    public static IQueryable<MovementDto> Project(IQueryable<Movement> query) => query.Select(m => new MovementDto(
        m.Id, m.OccurredAt, m.Kind, m.ItemId, m.Item!.Name, m.Quantity, m.Gold, m.Value,
        m.MemberId, m.Member!.Name, m.RecordedBy.Name, m.OrderId, m.Reason, m.IsSecret));

    private static void Apply(Item item, ItemRequest request)
    {
        item.Name = Check.Name(request.Name, "Nom");
        item.Category = Check.Text(request.Category);
        item.Unit = Check.Text(request.Unit);
        item.BuyPrice = Check.Amount(request.BuyPrice, "Prix d'achat", Check.MaxPrice);
        item.SellPrice = Check.Amount(request.SellPrice, "Prix de vente", Check.MaxPrice);
        item.ContributionValue = Check.Amount(request.ContributionValue, "Valeur de participation", Check.MaxPrice);
    }
}
