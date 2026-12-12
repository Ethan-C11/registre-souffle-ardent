using Microsoft.EntityFrameworkCore;
using Registre.Api.Common;
using Registre.Api.Data;

namespace Registre.Api.Features;

public record LineRequest(int ItemId, int Quantity, long UnitPrice);
public record OrderRequest(
    TradeType Type, string Counterparty, int? SupplierId, string? Notes, DateOnly? DueDate, bool IsSecret,
    List<LineRequest> Lines);
public record RecurringOrderRequest(
    string Label, TradeType Type, string Counterparty, int? SupplierId, string? Notes, int IntervalDays,
    DateOnly NextDate, bool Active, bool IsSecret, List<LineRequest> Lines, DateOnly? SeenNextDate = null);

public record LineDto(int ItemId, string Item, int Quantity, long UnitPrice);
public record OrderDto(
    int Id, TradeType Type, OrderStatus Status, string Counterparty, int? SupplierId, string Notes, DateOnly? DueDate,
    bool IsSecret, string CreatedBy, DateTimeOffset CreatedAt, string? ClosedBy, DateTimeOffset? ClosedAt,
    int? RecurringOrderId, string? RecurringLabel, long Total, IReadOnlyList<LineDto> Lines);
public record RecurringOrderDto(
    int Id, string Label, TradeType Type, string Counterparty, int? SupplierId, string Notes, int IntervalDays,
    DateOnly NextDate, bool Active, bool IsSecret, long Total, IReadOnlyList<LineDto> Lines);

public static class OrderEndpoints
{
    public static void MapOrders(this IEndpointRouteBuilder api)
    {
        var orders = api.MapGroup("/orders");

        orders.MapGet("/", async (RegistreDbContext db, CurrentMember current) =>
        {
            await current.GetAsync();
            var secrets = await current.SeesSecretsAsync();
            var visible = WithDetails(db.Orders).Where(o => secrets || !o.IsSecret);
            var open = await visible.Where(o => o.Status == OrderStatus.Open).ToListAsync();
            var closed = await visible.Where(o => o.Status != OrderStatus.Open)
                .OrderByDescending(o => o.CreatedAt)
                .Take(300)
                .ToListAsync();
            return open.Concat(closed).OrderByDescending(o => o.CreatedAt).Select(o => ToDto(o, secrets));
        });

        orders.MapPost("/", async (OrderRequest request, RegistreDbContext db, CurrentMember current) =>
        {
            var actor = await current.RequireAsync(Permissions.OrdersManage);
            await current.GuardSecretAsync(request.IsSecret);
            var order = new Order
            {
                Type = request.Type,
                Counterparty = Check.Name(request.Counterparty, "Autre partie"),
                SupplierId = request.SupplierId,
                Notes = Check.Text(request.Notes),
                DueDate = request.DueDate,
                IsSecret = request.IsSecret,
                CreatedById = actor.Id,
                CreatedAt = DateTimeOffset.UtcNow,
                Lines = (await CheckLinesAsync(db, request.Lines))
                    .Select(l => new OrderLine { ItemId = l.ItemId, Quantity = l.Quantity, UnitPrice = l.UnitPrice })
                    .ToList(),
            };
            db.Orders.Add(order);
            await db.SaveChangesAsync();
            return new { order.Id };
        });

        orders.MapPost("/{id:int}/fulfill", async (int id, RegistreDbContext db, CurrentMember current, Ledger ledger) =>
        {
            var actor = await current.RequireAsync(Permissions.OrdersFulfill);
            var secrets = await current.SeesSecretsAsync();
            return await ledger.WriteAsync(async () =>
            {
                var order = await OpenOrderAsync(db, id, secrets);
                var sign = order.Type == TradeType.Sale ? 1 : -1;

                foreach (var line in order.Lines)
                {
                    // The coin is written once per line so that each ware shows what it brought or cost.
                    await ledger.RecordAsync(new Movement
                    {
                        Kind = order.Type == TradeType.Sale ? MovementKind.Sale : MovementKind.Purchase,
                        ItemId = line.ItemId,
                        Quantity = -sign * line.Quantity,
                        Gold = sign * line.Quantity * line.UnitPrice,
                        OrderId = order.Id,
                        RecordedById = actor.Id,
                        Reason = order.Counterparty,
                        IsSecret = order.IsSecret,
                    });
                }

                Close(order, OrderStatus.Fulfilled, actor);
                return Results.NoContent();
            });
        });

        orders.MapPost("/{id:int}/cancel", async (int id, RegistreDbContext db, CurrentMember current, Ledger ledger) =>
        {
            var actor = await current.RequireAsync(Permissions.OrdersManage);
            var secrets = await current.SeesSecretsAsync();
            return await ledger.WriteAsync(async () =>
            {
                Close(await OpenOrderAsync(db, id, secrets), OrderStatus.Cancelled, actor);
                return Results.NoContent();
            });
        });

        var recurring = api.MapGroup("/recurring-orders");

        recurring.MapGet("/", async (RegistreDbContext db, CurrentMember current) =>
        {
            await current.GetAsync();
            var secrets = await current.SeesSecretsAsync();
            var found = await db.RecurringOrders.Include(o => o.Lines).ThenInclude(l => l.Item)
                .Where(o => secrets || !o.IsSecret)
                .OrderByDescending(o => o.Active).ThenBy(o => o.NextDate)
                .ToListAsync();
            return found.Select(o => new RecurringOrderDto(
                o.Id, o.Label, o.Type, o.Counterparty, o.SupplierId, o.Notes, o.IntervalDays, o.NextDate, o.Active,
                o.IsSecret, o.Lines.Sum(l => l.Quantity * l.UnitPrice),
                o.Lines.Select(l => new LineDto(l.ItemId, l.Item.Name, l.Quantity, l.UnitPrice)).ToList()));
        });

        recurring.MapPost("/", async (RecurringOrderRequest request, RegistreDbContext db, CurrentMember current) =>
        {
            await current.RequireAsync(Permissions.OrdersManage);
            var order = new RecurringOrder { Label = "", Counterparty = "" };
            await ApplyAsync(db, current, order, request);
            db.RecurringOrders.Add(order);
            await db.SaveChangesAsync();
            return new { order.Id };
        });

        recurring.MapPut("/{id:int}", async (
            int id, RecurringOrderRequest request, RegistreDbContext db, CurrentMember current, Ledger ledger) =>
        {
            await current.RequireAsync(Permissions.OrdersManage);
            var secrets = await current.SeesSecretsAsync();
            return await ledger.WriteAsync(async () =>
            {
                var order = await LoadRecurringAsync(db, id, secrets);
                // A leaf opened before a contract was drawn up would otherwise bring its date back.
                if (request.SeenNextDate != order.NextDate)
                    throw RegistreException.Conflict("L'échéance a changé entre-temps : refermez ce feuillet et rouvrez-le.");
                await ApplyAsync(db, current, order, request);
                return new { order.Id };
            });
        });

        recurring.MapDelete("/{id:int}", async (int id, RegistreDbContext db, CurrentMember current) =>
        {
            await current.RequireAsync(Permissions.OrdersManage);
            db.RecurringOrders.Remove(await LoadRecurringAsync(db, id, await current.SeesSecretsAsync()));
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        // Writes the pending due date as an ordinary contract and moves on to the next one.
        recurring.MapPost("/{id:int}/generate", async (int id, RegistreDbContext db, CurrentMember current, Ledger ledger) =>
        {
            var actor = await current.RequireAsync(Permissions.OrdersManage);
            var secrets = await current.SeesSecretsAsync();
            return await ledger.WriteAsync(async () =>
            {
                var template = await LoadRecurringAsync(db, id, secrets);
                if (!template.Active) throw RegistreException.Conflict("Cet engagement est suspendu.");

                var order = new Order
                {
                    Type = template.Type,
                    Counterparty = template.Counterparty,
                    SupplierId = template.SupplierId,
                    Notes = template.Notes,
                    DueDate = template.NextDate,
                    IsSecret = template.IsSecret,
                    CreatedById = actor.Id,
                    CreatedAt = DateTimeOffset.UtcNow,
                    RecurringOrderId = template.Id,
                    Lines = template.Lines
                        .Select(l => new OrderLine { ItemId = l.ItemId, Quantity = l.Quantity, UnitPrice = l.UnitPrice })
                        .ToList(),
                };
                db.Orders.Add(order);
                template.NextDate = template.NextDate.AddDays(template.IntervalDays);
                await db.SaveChangesAsync();
                return new { order.Id };
            });
        });
    }

    public static IQueryable<Order> WithDetails(IQueryable<Order> query) => query
        .Include(o => o.Lines).ThenInclude(l => l.Item)
        .Include(o => o.CreatedBy)
        .Include(o => o.ClosedBy)
        .Include(o => o.RecurringOrder);

    public static OrderDto ToDto(Order o, bool secrets)
    {
        var engagement = o.RecurringOrder is { IsSecret: true } && !secrets ? null : o.RecurringOrder;
        return new(
            o.Id, o.Type, o.Status, o.Counterparty, o.SupplierId, o.Notes, o.DueDate, o.IsSecret,
            o.CreatedBy.Name, o.CreatedAt, o.ClosedBy?.Name, o.ClosedAt, engagement?.Id, engagement?.Label,
            o.Lines.Sum(l => l.Quantity * l.UnitPrice),
            o.Lines.Select(l => new LineDto(l.ItemId, l.Item.Name, l.Quantity, l.UnitPrice)).ToList());
    }

    private static void Close(Order order, OrderStatus status, Member actor)
    {
        order.Status = status;
        order.ClosedById = actor.Id;
        order.ClosedAt = DateTimeOffset.UtcNow;
    }

    private static async Task<Order> OpenOrderAsync(RegistreDbContext db, int id, bool secrets)
    {
        var order = await db.Orders.Include(o => o.Lines)
            .SingleOrDefaultAsync(o => o.Id == id && (secrets || !o.IsSecret))
            ?? throw RegistreException.NotFound();
        if (order.Status != OrderStatus.Open) throw RegistreException.Conflict("Ce contrat est déjà clos.");
        return order;
    }

    private static async Task<RecurringOrder> LoadRecurringAsync(RegistreDbContext db, int id, bool secrets) =>
        await db.RecurringOrders.Include(o => o.Lines)
            .SingleOrDefaultAsync(o => o.Id == id && (secrets || !o.IsSecret))
        ?? throw RegistreException.NotFound();

    private static async Task<List<LineRequest>> CheckLinesAsync(RegistreDbContext db, List<LineRequest>? lines)
    {
        if (lines is null || lines.Count is 0 or > 50)
            throw RegistreException.Invalid("Un contrat compte de 1 à 50 lignes.");
        foreach (var line in lines)
        {
            if (line is null) throw RegistreException.Invalid("Une ligne est illisible.");
            if (line.Quantity <= 0) throw RegistreException.Invalid("Chaque ligne doit porter une quantité.");
            Check.Amount(line.Quantity, "Quantité", Check.MaxQuantity);
            Check.Amount(line.UnitPrice, "Prix", Check.MaxPrice);
        }
        var ids = lines.Select(l => l.ItemId).Distinct().ToList();
        if (await db.Items.CountAsync(i => ids.Contains(i.Id) && !i.Archived) != ids.Count)
            throw RegistreException.Invalid("Marchandise inconnue ou rayée du registre.");
        return lines;
    }

    private static async Task ApplyAsync(RegistreDbContext db, CurrentMember current, RecurringOrder order, RecurringOrderRequest request)
    {
        await current.GuardSecretAsync(request.IsSecret);
        if (request.IntervalDays is < 1 or > 365) throw RegistreException.Invalid("La cadence va de 1 à 365 jours.");

        order.Label = Check.Name(request.Label, "Intitulé");
        order.Type = request.Type;
        order.Counterparty = Check.Name(request.Counterparty, "Autre partie");
        order.SupplierId = request.SupplierId;
        order.Notes = Check.Text(request.Notes);
        order.IntervalDays = request.IntervalDays;
        order.NextDate = Calendar.Check(request.NextDate);
        order.Active = request.Active;
        order.IsSecret = request.IsSecret;
        order.Lines = (await CheckLinesAsync(db, request.Lines))
            .Select(l => new RecurringOrderLine { ItemId = l.ItemId, Quantity = l.Quantity, UnitPrice = l.UnitPrice })
            .ToList();
    }
}
