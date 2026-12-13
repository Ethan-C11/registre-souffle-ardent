using CultureInfo = System.Globalization.CultureInfo;
using Microsoft.EntityFrameworkCore;
using Registre.Api.Common;
using Registre.Api.Data;

namespace Registre.Api.Features;

public record ItemRequest(
    string Name, int? CategoryId, decimal BuyPrice, decimal SellPrice, decimal ContributionValue,
    int? Quantity = null, int SeenQuantity = 0, int? ContributorId = null, string? Notes = null);
public record ItemDto(
    int Id, string Name, int? CategoryId, int Quantity,
    decimal? BuyPrice, decimal SellPrice, decimal? ContributionValue, bool Archived, string Notes);

public record CategoryRequest(int Number, string Name);
public record CategoryDto(int Id, int Number, string Name);
public record ClassifyRequest(List<int> ItemIds, int? CategoryId);

public record MovementRequest(
    MovementKind Kind, int MemberId, int? ItemId, int Quantity, decimal Gold, string? Reason);
public record AdjustmentRequest(int? ItemId, int Quantity, decimal Gold, string? Reason, int? ContributorId = null);
public record OffBookRequest(int? ItemId, int Quantity, decimal Gold);
public record PurgeRequest(string? Confirmation);
public record MovementDto(
    int Id, DateTimeOffset OccurredAt, MovementKind Kind, int? ItemId, string? Item, int Quantity, decimal Gold,
    decimal Value, int? MemberId, string? Member, string RecordedBy, int? OrderId, string Reason, bool IsSecret);

public static class InventoryEndpoints
{
    public static void MapInventory(this IEndpointRouteBuilder api)
    {
        var items = api.MapGroup("/items");

        items.MapGet("/", async (RegistreDbContext db, CurrentMember current) =>
        {
            var viewer = await current.RequireTabOrRegisterAsync(Tabs.Coffers);
            // A visitor is shown the wares for sale: what is in store and what it sells for, nothing else.
            var all = viewer.Rank.Permissions.Contains(Permissions.RegisterView);
            return await db.Items.Where(i => all || !i.Archived).OrderBy(i => i.Name)
                .Select(i => new ItemDto(i.Id, i.Name, i.CategoryId, i.Quantity,
                    all ? i.BuyPrice : null, i.SellPrice, all ? i.ContributionValue : null, i.Archived,
                    all ? i.Notes : ""))
                .ToListAsync();
        });

        items.MapPost("/", async (ItemRequest request, RegistreDbContext db, CurrentMember current, Ledger ledger) =>
        {
            var actor = await current.RequireAsync(Permissions.InventoryManage);
            return await ledger.WriteAsync(async () =>
            {
                var item = new Item { Name = "" };
                await ApplyAsync(db, item, request);
                db.Items.Add(item);
                await db.SaveChangesAsync();
                await NoteAsync(ledger, actor, item,
                    $"Marchandise créée : achat {Figure(item.BuyPrice)}, vente {Figure(item.SellPrice)}, " +
                    $"participation {Figure(item.ContributionValue)}");
                await SetStockAsync(current, ledger, actor, item, request);
                return new { item.Id };
            });
        });

        items.MapPut("/{id:int}", async (
            int id, ItemRequest request, RegistreDbContext db, CurrentMember current, Ledger ledger) =>
        {
            var actor = await current.RequireAsync(Permissions.InventoryManage);
            return await ledger.WriteAsync(async () =>
            {
                var item = await db.Items.FindAsync(id) ?? throw RegistreException.NotFound();
                var before = await DescribeAsync(db, item);
                await ApplyAsync(db, item, request);
                var changes = before.Zip(await DescribeAsync(db, item))
                    .Where(pair => pair.First.Value != pair.Second.Value)
                    .Select(pair => $"{pair.First.Label} : {pair.First.Value} → {pair.Second.Value}")
                    .ToList();
                if (changes.Count > 0) await NoteAsync(ledger, actor, item, string.Join(" ; ", changes));
                await SetStockAsync(current, ledger, actor, item, request);
                return new { item.Id };
            });
        });

        items.MapPost("/classify", async (
            ClassifyRequest request, RegistreDbContext db, CurrentMember current, Ledger ledger) =>
        {
            var actor = await current.RequireAsync(Permissions.InventoryManage);
            await CheckCategoryAsync(db, request.CategoryId);
            var ids = request.ItemIds ?? [];
            return await ledger.WriteAsync(async () =>
            {
                var target = await CategoryNameAsync(db, request.CategoryId);
                foreach (var item in await db.Items.Where(i => ids.Contains(i.Id)).ToListAsync())
                {
                    if (item.CategoryId == request.CategoryId) continue;
                    var former = await CategoryNameAsync(db, item.CategoryId);
                    item.CategoryId = request.CategoryId;
                    await NoteAsync(ledger, actor, item, $"Catégorie : {former} → {target}");
                }
                return Results.NoContent();
            });
        });

        items.MapPost("/{id:int}/archive", async (int id, RegistreDbContext db, CurrentMember current, Ledger ledger) =>
        {
            var actor = await current.RequireAsync(Permissions.InventoryManage);
            return await ledger.WriteAsync(async () =>
            {
                var item = await db.Items.FindAsync(id) ?? throw RegistreException.NotFound();
                if (!item.Archived && item.Quantity > 0)
                    throw RegistreException.Conflict("Videz le stock avant de supprimer cette marchandise.");
                item.Archived = !item.Archived;
                await NoteAsync(ledger, actor, item,
                    item.Archived ? "Marchandise supprimée" : "Marchandise restaurée");
                return new { item.Id };
            });
        });

        var categories = api.MapGroup("/categories");

        categories.MapGet("/", async (RegistreDbContext db, CurrentMember current) =>
        {
            await current.RequireTabOrRegisterAsync(Tabs.Coffers);
            return await db.Categories.OrderBy(c => c.Number).ThenBy(c => c.Name)
                .Select(c => new CategoryDto(c.Id, c.Number, c.Name))
                .ToListAsync();
        });

        categories.MapPost("/", async (CategoryRequest request, RegistreDbContext db, CurrentMember current) =>
        {
            await current.RequireAsync(Permissions.InventoryManage);
            var category = new Category { Name = "" };
            Apply(category, request);
            db.Categories.Add(category);
            await db.SaveChangesAsync();
            return new { category.Id };
        });

        categories.MapPut("/{id:int}", async (int id, CategoryRequest request, RegistreDbContext db, CurrentMember current) =>
        {
            await current.RequireAsync(Permissions.InventoryManage);
            var category = await db.Categories.FindAsync(id) ?? throw RegistreException.NotFound();
            Apply(category, request);
            await db.SaveChangesAsync();
            return new { category.Id };
        });

        // The wares of a removed category simply lose their label.
        categories.MapDelete("/{id:int}", async (int id, RegistreDbContext db, CurrentMember current) =>
        {
            await current.RequireAsync(Permissions.InventoryManage);
            var category = await db.Categories.FindAsync(id) ?? throw RegistreException.NotFound();
            db.Categories.Remove(category);
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        api.MapGet("/treasury", async (RegistreDbContext db, CurrentMember current, Ledger ledger) =>
        {
            await current.RequireAsync(Permissions.RegisterView);
            var gold = await ledger.CoffersAsync();
            var goods = await db.Items.SumAsync(i => i.Quantity * i.SellPrice);
            return new { gold, goods };
        });

        // Stock and coin change hands outside the register: only the admins can read the line kept of it.
        api.MapPost("/off-book", async (OffBookRequest request, CurrentMember current, Ledger ledger) =>
        {
            var actor = await current.RequireAdminAsync();
            var quantity = request.ItemId is null ? 0 : request.Quantity;
            if (quantity is < -Check.MaxQuantity or > Check.MaxQuantity)
                throw RegistreException.Invalid("Quantité : nombre trop grand ou invalide.");
            var gold = Math.Sign(request.Gold) * Check.Amount(Math.Abs(request.Gold), "Septims", Check.MaxGold);
            if (quantity == 0 && gold == 0) throw RegistreException.Invalid("Rien à échanger.");

            return await ledger.WriteAsync(async () =>
            {
                await ledger.ApplyOffBookAsync(new Movement
                {
                    Kind = MovementKind.Adjustment,
                    RecordedById = actor.Id,
                    ItemId = quantity == 0 ? null : request.ItemId,
                    Quantity = quantity,
                    Gold = gold,
                });
                return Results.NoContent();
            });
        });

        var movements = api.MapGroup("/movements");

        movements.MapGet("/", async (
            DateOnly? week, int? memberId, int? itemId, bool? byOrder, bool? secret,
            RegistreDbContext db, CurrentMember current, Calendar calendar) =>
        {
            var viewer = await current.RequireAsync(Permissions.RegisterView);
            await current.RequireTabAsync(Tabs.Chronicle);
            var query = db.Movements.AsQueryable();
            // Only the admins may lift the veil on the secret lines; for anyone else the wish is ignored.
            if (secret == true && viewer.Rank.IsFounder) query = query.IgnoreQueryFilters();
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

        // Every line goes, coffers, stock and participations stay as they are.
        movements.MapPost("/purge", async (PurgeRequest request, RegistreDbContext db, CurrentMember current, Ledger ledger) =>
        {
            await current.RequireAdminAsync();
            if (request.Confirmation != "PURGER") throw RegistreException.Invalid("Tapez PURGER pour confirmer.");
            return await ledger.WriteAsync(async () =>
            {
                await ledger.ForgetAsync(await db.Movements.IgnoreQueryFilters().ToListAsync());
                return Results.NoContent();
            });
        });

        movements.MapPost("/", async (MovementRequest request, RegistreDbContext db, CurrentMember current, Ledger ledger) =>
        {
            var actor = await current.RequireAsync(Permissions.MovementsRecord);
            if (request.Kind is not (MovementKind.Deposit or MovementKind.Withdrawal))
                throw RegistreException.Invalid("Seuls un apport ou un retrait s'enregistrent ici.");

            var gold = Check.Amount(request.Gold, "Septims", Check.MaxGold);
            var quantity = request.ItemId is null ? 0 : Check.Quantity(request.Quantity);
            if (quantity == 0 && gold == 0) throw RegistreException.Invalid("Rien à enregistrer.");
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
                });
                return Results.NoContent();
            });
        });

        movements.MapPost("/adjustments", async (AdjustmentRequest request, CurrentMember current, Ledger ledger) =>
        {
            var actor = await current.RequireAsync(Permissions.InventoryAdjust);
            var reason = Check.Text(request.Reason);
            if (reason.Length == 0) throw RegistreException.Invalid("Toute correction doit être justifiée.");
            var quantity = request.ItemId is null ? 0 : request.Quantity;
            if (quantity is < -Check.MaxQuantity or > Check.MaxQuantity)
                throw RegistreException.Invalid("Quantité : nombre trop grand ou invalide.");
            var gold = Math.Sign(request.Gold) * Check.Amount(Math.Abs(request.Gold), "Septims", Check.MaxGold);
            if (quantity == 0 && gold == 0) throw RegistreException.Invalid("Rien à corriger.");

            return await ledger.WriteAsync(async () =>
            {
                var movement = new Movement
                {
                    Kind = MovementKind.Adjustment,
                    RecordedById = actor.Id,
                    ItemId = quantity == 0 ? null : request.ItemId,
                    Quantity = quantity,
                    Gold = gold,
                    Reason = reason,
                };
                await ledger.CreditAsync(movement, await ledger.CheckContributorAsync(request.ContributorId));
                await ledger.RecordAsync(movement);
                return Results.NoContent();
            });
        });
    }

    public static IQueryable<MovementDto> Project(IQueryable<Movement> query) => query.Select(m => new MovementDto(
        m.Id, m.OccurredAt, m.Kind, m.ItemId, m.Item!.Name, m.Quantity, m.Gold, m.Value,
        m.MemberId, m.Member!.Name, m.RecordedBy.Name, m.OrderId, m.Reason, m.IsSecret));

    private static void Apply(Category category, CategoryRequest request)
    {
        if (request.Number is < 1 or > 3999) throw RegistreException.Invalid("Le numéro va de 1 à 3999.");
        category.Number = request.Number;
        category.Name = Check.Name(request.Name, "Nom de la catégorie");
    }

    private static Task NoteAsync(Ledger ledger, Member actor, Item item, string note) =>
        ledger.RecordAsync(new Movement
        {
            Kind = MovementKind.ItemChange,
            RecordedById = actor.Id,
            ItemId = item.Id,
            Reason = note,
        });

    private static async Task<(string Label, string Value)[]> DescribeAsync(RegistreDbContext db, Item item) =>
    [
        ("Nom", item.Name),
        ("Catégorie", await CategoryNameAsync(db, item.CategoryId)),
        ("Prix d'achat", Figure(item.BuyPrice)),
        ("Prix de vente", Figure(item.SellPrice)),
        ("Participation", Figure(item.ContributionValue)),
        ("Remarques", item.Notes.Length == 0 ? "aucune" : item.Notes),
    ];

    private static async Task<string> CategoryNameAsync(RegistreDbContext db, int? categoryId) =>
        categoryId is null ? "Sans catégorie" : (await db.Categories.FindAsync(categoryId))!.Name;

    private static string Figure(decimal value) =>
        value.ToString("0.##", CultureInfo.InvariantCulture).Replace('.', ',');

    /// <summary>A new figure typed on the leaf of a ware is a correction like any other, and written as one.</summary>
    private static async Task SetStockAsync(
        CurrentMember current, Ledger ledger, Member actor, Item item, ItemRequest request)
    {
        if (request.Quantity is not { } quantity || quantity == request.SeenQuantity) return;
        await current.RequireAsync(Permissions.InventoryAdjust);
        Check.Quantity(quantity);
        if (item.Quantity != request.SeenQuantity)
            throw RegistreException.Conflict("Les réserves ont changé entre-temps : rouvrez la fiche.");

        var movement = new Movement
        {
            Kind = MovementKind.Adjustment,
            RecordedById = actor.Id,
            ItemId = item.Id,
            Quantity = quantity - item.Quantity,
            Reason = "Stock actuel saisi sur la fiche",
        };
        await ledger.CreditAsync(movement, await ledger.CheckContributorAsync(request.ContributorId));
        await ledger.RecordAsync(movement);
    }

    private static async Task CheckCategoryAsync(RegistreDbContext db, int? categoryId)
    {
        if (categoryId is not null && !await db.Categories.AnyAsync(c => c.Id == categoryId))
            throw RegistreException.Invalid("Catégorie inconnue.");
    }

    private static async Task ApplyAsync(RegistreDbContext db, Item item, ItemRequest request)
    {
        await CheckCategoryAsync(db, request.CategoryId);
        item.Name = Check.Name(request.Name, "Nom");
        item.CategoryId = request.CategoryId;
        item.BuyPrice = Check.Amount(request.BuyPrice, "Prix d'achat", Check.MaxPrice);
        item.SellPrice = Check.Amount(request.SellPrice, "Prix de vente", Check.MaxPrice);
        item.ContributionValue = Check.Amount(request.ContributionValue, "Valeur de participation", Check.MaxPrice);
        item.Notes = Check.Text(request.Notes);
    }
}
