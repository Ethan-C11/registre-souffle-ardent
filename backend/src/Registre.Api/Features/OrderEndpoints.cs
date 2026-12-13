using Microsoft.EntityFrameworkCore;
using Registre.Api.Common;
using Registre.Api.Data;

namespace Registre.Api.Features;

public record LineRequest(int? ItemId, string? Label, int Quantity, decimal UnitPrice);
public record OrderRequest(
    TradeType Type, string Counterparty, DateOnly? Date, int? HandlerId, string? Notes, DateOnly? DueDate,
    List<LineRequest> Lines, int? ContributorId = null);
public record RecurringOrderRequest(
    string Label, TradeType Type, string Counterparty, string? Notes, int IntervalDays,
    DateOnly NextDate, bool Active, List<LineRequest> Lines, DateOnly? SeenNextDate = null, bool IsOffBook = false,
    int? ContributorId = null);
public record OffBookOrderRequest(TradeType Type, List<LineRequest> Lines);
public record EraseRequest(bool Restore);

public record LineDto(int? ItemId, string Label, string? Item, int Quantity, decimal UnitPrice);
public record OrderDto(
    int Id, TradeType Type, OrderStatus Status, string Counterparty, DateOnly Date, int HandlerId, string Handler,
    string Notes, DateOnly? DueDate, string CreatedBy, string? ClosedBy, DateTimeOffset? ClosedAt,
    int? RecurringOrderId, string? RecurringLabel, decimal Total, IReadOnlyList<LineDto> Lines, string? Contributor);
public record RecurringOrderDto(
    int Id, string Label, TradeType Type, string Counterparty, string Notes, int IntervalDays,
    DateOnly NextDate, bool Active, bool IsOffBook, decimal Total, IReadOnlyList<LineDto> Lines, int? ContributorId);

public static class OrderEndpoints
{
    public static void MapOrders(this IEndpointRouteBuilder api)
    {
        var orders = api.MapGroup("/orders");

        orders.MapGet("/", async (
            int? clientId, int? supplierId, int? handlerId, RegistreDbContext db, CurrentMember current) =>
        {
            await current.RequireAsync(Permissions.RegisterView);
            var visible = WithDetails(db.Orders);
            if (clientId is not null) visible = visible.Where(o => o.ClientId == clientId);
            if (supplierId is not null) visible = visible.Where(o => o.SupplierId == supplierId);
            if (handlerId is not null) visible = visible.Where(o => o.HandlerId == handlerId);

            var open = await visible.Where(o => o.Status == OrderStatus.Open).ToListAsync();
            var closed = await visible.Where(o => o.Status != OrderStatus.Open)
                .OrderByDescending(o => o.Date).ThenByDescending(o => o.Id)
                .Take(500)
                .ToListAsync();
            return open.Concat(closed)
                .OrderByDescending(o => o.Date).ThenByDescending(o => o.Id)
                .Select(ToDto);
        });

        orders.MapPost("/", async (
            OrderRequest request, RegistreDbContext db, CurrentMember current, Ledger ledger, Calendar calendar) =>
        {
            var actor = await current.RequireAsync(Permissions.OrdersManage);
            var date = Calendar.Check(request.Date ?? calendar.Today);
            if (date > calendar.Today) throw RegistreException.Invalid("Un ticket ne peut être daté de demain.");

            return await ledger.WriteAsync(async () =>
            {
                var handlerId = request.HandlerId ?? actor.Id;
                if (!await db.Members.AnyAsync(m => m.Id == handlerId && m.LeftAt == null))
                    throw RegistreException.Invalid("Cet employé ne figure pas au registre.");

                var order = new Order
                {
                    Type = request.Type,
                    Counterparty = Check.Name(request.Counterparty, "Autre partie"),
                    Date = date,
                    HandlerId = handlerId,
                    Notes = Check.Text(request.Notes),
                    DueDate = request.DueDate,
                    ContributorId = request.Type == TradeType.Purchase
                        ? await ledger.CheckContributorAsync(request.ContributorId)
                        : null,
                    CreatedById = actor.Id,
                    CreatedAt = DateTimeOffset.UtcNow,
                    Lines = (await CheckLinesAsync(db, request.Type, request.Lines))
                        .Select(l => new OrderLine
                        {
                            ItemId = l.ItemId, Label = l.Label!, Quantity = l.Quantity, UnitPrice = l.UnitPrice,
                        })
                        .ToList(),
                };
                await Parties.AttachAsync(db, order);
                db.Orders.Add(order);
                await db.SaveChangesAsync();
                return new { order.Id };
            });
        });

        // Carried out at once and never written: there is no open ticket to come back to.
        orders.MapPost("/off-book", async (
            OffBookOrderRequest request, RegistreDbContext db, CurrentMember current, Ledger ledger) =>
        {
            var actor = await current.RequireAdminAsync();
            return await ledger.WriteAsync(async () =>
            {
                var lines = await CheckLinesAsync(db, request.Type, request.Lines);
                await CarryOutOffBookAsync(
                    ledger, actor, request.Type, "", lines.Select(l => (l.ItemId, l.Quantity, l.UnitPrice)));
                return Results.NoContent();
            });
        });

        orders.MapPost("/{id:int}/fulfill", async (
            int id, RegistreDbContext db, CurrentMember current, Ledger ledger, Calendar calendar) =>
        {
            var actor = await current.RequireAsync(Permissions.OrdersFulfill);
            return await ledger.WriteAsync(async () =>
            {
                var order = await OpenOrderAsync(db, id);
                var sign = order.Type.BringsCoin() ? 1 : -1;
                var occurredAt = calendar.At(order.Date);

                foreach (var line in order.Lines)
                {
                    // The coin is written once per line so that each ware shows what it brought or cost.
                    var movement = new Movement
                    {
                        Kind = order.Type switch
                        {
                            TradeType.Sale => MovementKind.Sale,
                            TradeType.Purchase => MovementKind.Purchase,
                            TradeType.ServiceRendered => MovementKind.ServiceRendered,
                            _ => MovementKind.ServicePaid,
                        },
                        ItemId = line.ItemId,
                        Quantity = line.ItemId is null ? 0 : -sign * line.Quantity,
                        Gold = sign * line.Quantity * line.UnitPrice,
                        OrderId = order.Id,
                        RecordedById = actor.Id,
                        Reason = line.ItemId is null ? $"{order.Counterparty} : {line.Label}" : order.Counterparty,
                        OccurredAt = occurredAt,
                    };
                    await ledger.CreditAsync(movement, order.ContributorId);
                    await ledger.RecordAsync(movement);
                }

                Close(order, OrderStatus.Fulfilled, actor);
                return Results.NoContent();
            });
        });

        orders.MapPost("/{id:int}/cancel", async (int id, RegistreDbContext db, CurrentMember current, Ledger ledger) =>
        {
            var actor = await current.RequireAsync(Permissions.OrdersManage);
            return await ledger.WriteAsync(async () =>
            {
                Close(await OpenOrderAsync(db, id), OrderStatus.Cancelled, actor);
                return Results.NoContent();
            });
        });

        // The ticket leaves the register for good, with its lines; what it moved is put back only if asked.
        orders.MapPost("/{id:int}/erase", async (
            int id, EraseRequest request, RegistreDbContext db, CurrentMember current, Ledger ledger) =>
        {
            await current.RequireAdminAsync();
            return await ledger.WriteAsync(async () =>
            {
                var order = await db.Orders.Include(o => o.Lines).SingleOrDefaultAsync(o => o.Id == id)
                    ?? throw RegistreException.NotFound();
                var written = await db.Movements.IgnoreQueryFilters().Where(m => m.OrderId == id).ToListAsync();
                if (!request.Restore)
                    await ledger.ForgetAsync(written);
                else if (order.Status == OrderStatus.Fulfilled && written.Count == 0)
                    throw RegistreException.Conflict("La chronique a été purgée : supprimez ce ticket sans rien remettre.");
                else
                    await ledger.UndoAsync(written);

                db.Orders.Remove(order);
                return Results.NoContent();
            });
        });

        var recurring = api.MapGroup("/recurring-orders");

        recurring.MapGet("/", async (RegistreDbContext db, CurrentMember current) =>
        {
            var viewer = await current.RequireAsync(Permissions.RegisterView);
            var found = await db.RecurringOrders.Include(o => o.Lines).ThenInclude(l => l.Item)
                .Where(o => viewer.Rank.IsFounder || !o.IsOffBook)
                .OrderByDescending(o => o.Active).ThenBy(o => o.NextDate)
                .ToListAsync();
            return found.Select(o => new RecurringOrderDto(
                o.Id, o.Label, o.Type, o.Counterparty, o.Notes, o.IntervalDays, o.NextDate, o.Active, o.IsOffBook,
                o.Lines.Sum(l => l.Quantity * l.UnitPrice),
                o.Lines.Select(l => new LineDto(l.ItemId, l.Label, l.Item?.Name, l.Quantity, l.UnitPrice)).ToList(),
                o.ContributorId));
        });

        recurring.MapPost("/", async (RecurringOrderRequest request, RegistreDbContext db, CurrentMember current) =>
        {
            await current.RequireAsync(Permissions.OrdersManage);
            if (request.IsOffBook) await current.RequireAdminAsync();
            var order = new RecurringOrder { Label = "", Counterparty = "" };
            await ApplyAsync(db, order, request);
            db.RecurringOrders.Add(order);
            await db.SaveChangesAsync();
            return new { order.Id };
        });

        recurring.MapPut("/{id:int}", async (
            int id, RecurringOrderRequest request, RegistreDbContext db, CurrentMember current, Ledger ledger) =>
        {
            var actor = await current.RequireAsync(Permissions.OrdersManage);
            if (request.IsOffBook) await current.RequireAdminAsync();
            return await ledger.WriteAsync(async () =>
            {
                var order = await LoadRecurringAsync(db, id, actor);
                // A leaf opened before a ticket was drawn up would otherwise bring its date back.
                if (request.SeenNextDate != order.NextDate)
                    throw RegistreException.Conflict("L'échéance a changé entre-temps : fermez ce formulaire et rouvrez-le.");
                await ApplyAsync(db, order, request);
                return new { order.Id };
            });
        });

        recurring.MapDelete("/{id:int}", async (int id, RegistreDbContext db, CurrentMember current) =>
        {
            var actor = await current.RequireAsync(Permissions.OrdersManage);
            db.RecurringOrders.Remove(await LoadRecurringAsync(db, id, actor));
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        // Writes the pending due date as an ordinary ticket and moves on to the next one.
        recurring.MapPost("/{id:int}/generate", async (
            int id, RegistreDbContext db, CurrentMember current, Ledger ledger, Calendar calendar) =>
        {
            var actor = await current.RequireAsync(Permissions.OrdersManage);
            return await ledger.WriteAsync(async () =>
            {
                var template = await LoadRecurringAsync(db, id, actor);
                if (!template.Active) throw RegistreException.Conflict("Cette commande récurrente est suspendue.");

                if (template.IsOffBook)
                {
                    await CarryOutOffBookAsync(ledger, actor, template.Type, template.Counterparty,
                        template.Lines.Select(l => (l.ItemId, l.Quantity, l.UnitPrice)));
                    template.NextDate = template.NextDate.AddDays(template.IntervalDays);
                    return Results.NoContent();
                }

                var order = new Order
                {
                    Type = template.Type,
                    Counterparty = template.Counterparty,
                    Date = calendar.Today,
                    HandlerId = actor.Id,
                    Notes = template.Notes,
                    DueDate = template.NextDate,
                    ContributorId = template.ContributorId,
                    CreatedById = actor.Id,
                    CreatedAt = DateTimeOffset.UtcNow,
                    RecurringOrderId = template.Id,
                    Lines = template.Lines
                        .Select(l => new OrderLine
                        {
                            ItemId = l.ItemId, Label = l.Label, Quantity = l.Quantity, UnitPrice = l.UnitPrice,
                        })
                        .ToList(),
                };
                await Parties.AttachAsync(db, order);
                db.Orders.Add(order);
                template.NextDate = template.NextDate.AddDays(template.IntervalDays);
                await db.SaveChangesAsync();
                return Results.Ok(new { order.Id });
            });
        });
    }

    public static IQueryable<Order> WithDetails(IQueryable<Order> query) => query
        .Include(o => o.Lines).ThenInclude(l => l.Item)
        .Include(o => o.Handler)
        .Include(o => o.CreatedBy)
        .Include(o => o.ClosedBy)
        .Include(o => o.RecurringOrder)
        .Include(o => o.Contributor);

    public static OrderDto ToDto(Order o) => new(
            o.Id, o.Type, o.Status, o.Counterparty, o.Date, o.HandlerId, o.Handler.Name, o.Notes, o.DueDate,
            o.CreatedBy.Name, o.ClosedBy?.Name, o.ClosedAt, o.RecurringOrder?.Id, o.RecurringOrder?.Label,
            o.Lines.Sum(l => l.Quantity * l.UnitPrice),
            o.Lines.Select(l => new LineDto(l.ItemId, l.Label, l.Item?.Name, l.Quantity, l.UnitPrice)).ToList(),
            o.Contributor?.Name);

    private static void Close(Order order, OrderStatus status, Member actor)
    {
        order.Status = status;
        order.ClosedById = actor.Id;
        order.ClosedAt = DateTimeOffset.UtcNow;
    }

    private static async Task<Order> OpenOrderAsync(RegistreDbContext db, int id)
    {
        var order = await db.Orders.Include(o => o.Lines)
            .SingleOrDefaultAsync(o => o.Id == id)
            ?? throw RegistreException.NotFound();
        if (order.Status != OrderStatus.Open) throw RegistreException.Conflict("Ce ticket est déjà terminé.");
        return order;
    }

    /// <summary>To anyone but an admin, an off-book recurring order does not exist.</summary>
    private static async Task<RecurringOrder> LoadRecurringAsync(RegistreDbContext db, int id, Member actor) =>
        await db.RecurringOrders.Include(o => o.Lines)
            .SingleOrDefaultAsync(o => o.Id == id && (actor.Rank.IsFounder || !o.IsOffBook))
        ?? throw RegistreException.NotFound();

    private static async Task CarryOutOffBookAsync(
        Ledger ledger, Member actor, TradeType type, string counterparty,
        IEnumerable<(int? ItemId, int Quantity, decimal UnitPrice)> lines)
    {
        var sign = type.BringsCoin() ? 1 : -1;
        foreach (var (itemId, quantity, unitPrice) in lines)
            await ledger.ApplyOffBookAsync(new Movement
            {
                Kind = type switch
                {
                    TradeType.Sale => MovementKind.Sale,
                    TradeType.Purchase => MovementKind.Purchase,
                    TradeType.ServiceRendered => MovementKind.ServiceRendered,
                    _ => MovementKind.ServicePaid,
                },
                RecordedById = actor.Id,
                ItemId = itemId,
                Quantity = itemId is null ? 0 : -sign * quantity,
                Gold = sign * quantity * unitPrice,
                Reason = counterparty,
            });
    }

    /// <summary>Sales and purchases name wares; services are described in words.</summary>
    private static async Task<List<LineRequest>> CheckLinesAsync(
        RegistreDbContext db, TradeType type, List<LineRequest>? lines)
    {
        if (lines is null || lines.Count is 0 or > 50)
            throw RegistreException.Invalid("Un ticket compte de 1 à 50 lignes.");

        var result = new List<LineRequest>();
        foreach (var line in lines)
        {
            if (line is null) throw RegistreException.Invalid("Une ligne est illisible.");
            if (Check.Quantity(line.Quantity) == 0)
                throw RegistreException.Invalid("Chaque ligne doit porter une quantité.");
            Check.Amount(line.UnitPrice, "Prix", Check.MaxPrice);
            result.Add(type.MovesGoods()
                ? line with { ItemId = line.ItemId ?? throw RegistreException.Invalid("Choisissez une marchandise."), Label = "" }
                : line with { ItemId = null, Label = Check.Name(line.Label, "Prestation") });
        }

        var ids = result.Where(l => l.ItemId != null).Select(l => l.ItemId!.Value).Distinct().ToList();
        if (await db.Items.CountAsync(i => ids.Contains(i.Id) && !i.Archived) != ids.Count)
            throw RegistreException.Invalid("Marchandise inconnue ou supprimée.");
        return result;
    }

    private static async Task ApplyAsync(RegistreDbContext db, RecurringOrder order, RecurringOrderRequest request)
    {
        if (request.IntervalDays is < 1 or > 365) throw RegistreException.Invalid("La fréquence va de 1 à 365 jours.");

        order.Label = Check.Name(request.Label, "Intitulé");
        order.Type = request.Type;
        order.Counterparty = Check.Name(request.Counterparty, "Autre partie");
        order.Notes = Check.Text(request.Notes);
        order.IntervalDays = request.IntervalDays;
        order.NextDate = Calendar.Check(request.NextDate);
        order.Active = request.Active;
        order.IsOffBook = request.IsOffBook;
        order.ContributorId = null;
        if (request.ContributorId is { } contributor && request.Type == TradeType.Purchase && !request.IsOffBook)
        {
            if (!await db.Members.AnyAsync(m => m.Id == contributor && m.LeftAt == null))
                throw RegistreException.Invalid("Ce membre ne figure pas au registre.");
            order.ContributorId = contributor;
        }
        order.Lines = (await CheckLinesAsync(db, request.Type, request.Lines))
            .Select(l => new RecurringOrderLine
            {
                ItemId = l.ItemId, Label = l.Label!, Quantity = l.Quantity, UnitPrice = l.UnitPrice,
            })
            .ToList();
    }
}
