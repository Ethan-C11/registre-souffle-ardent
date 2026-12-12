using Microsoft.EntityFrameworkCore;
using Registre.Api.Common;
using Registre.Api.Data;

namespace Registre.Api.Features;

public record SupplierProductRequest(int ItemId, decimal Price);
public record PartyRequest(string Name, string? Location, string? Notes, List<SupplierProductRequest>? Products);
public record SupplierProductDto(int ItemId, string Item, decimal Price);

/// <summary>A client or a supplier, with what has been traded with them.</summary>
public record PartyDto(
    int Id, string Name, string Location, string Notes, IReadOnlyList<SupplierProductDto> Products,
    int Tickets, decimal Total, DateOnly? LastDate);

public static class Parties
{
    /// <summary>
    /// Files the other side of a ticket among the clients or the suppliers. A name met only in hidden tickets
    /// stays hidden until an open one mentions it.
    /// </summary>
    public static async Task AttachAsync(RegistreDbContext db, Order order)
    {
        var lowered = order.Counterparty.ToLower();
        if (order.Type.BringsCoin())
        {
            var client = await db.Clients.FirstOrDefaultAsync(c => c.Name.ToLower() == lowered)
                ?? db.Clients.Add(new Client { Name = order.Counterparty, IsSecret = order.IsSecret }).Entity;
            client.IsSecret &= order.IsSecret;
            order.Client = client;
        }
        else
        {
            var supplier = await db.Suppliers.FirstOrDefaultAsync(s => s.Name.ToLower() == lowered)
                ?? db.Suppliers.Add(new Supplier { Name = order.Counterparty, IsSecret = order.IsSecret }).Entity;
            supplier.IsSecret &= order.IsSecret;
            order.Supplier = supplier;
        }
    }
}

public static class PartyEndpoints
{
    private record Trade(int Tickets, decimal Total, DateOnly LastDate);

    public static void MapParties(this IEndpointRouteBuilder api)
    {
        var suppliers = api.MapGroup("/suppliers");

        suppliers.MapGet("/", async (RegistreDbContext db, CurrentMember current) =>
        {
            await current.RequireAsync(Permissions.RegisterView);
            var secrets = await current.SeesSecretsAsync();
            var found = await db.Suppliers.Include(s => s.Products).ThenInclude(p => p.Item)
                .Where(s => secrets || !s.IsSecret)
                .OrderBy(s => s.Name).ToListAsync();
            var trades = await TradesAsync(db, secrets, o => o.SupplierId);
            return found.Select(s => ToDto(s.Id, s.Name, s.Location, s.Notes,
                s.Products.OrderBy(p => p.Item.Name)
                    .Select(p => new SupplierProductDto(p.ItemId, p.Item.Name, p.Price)).ToList(),
                trades));
        });

        suppliers.MapPost("/", async (PartyRequest request, RegistreDbContext db, CurrentMember current, Ledger ledger) =>
        {
            await current.RequireAsync(Permissions.SuppliersManage);
            return await ledger.WriteAsync(async () =>
            {
                var lowered = Check.Name(request.Name, "Nom").ToLower();
                // Writing down a name so far met only in secret simply brings it into the open.
                var supplier = await db.Suppliers.Include(s => s.Products)
                    .FirstOrDefaultAsync(s => s.Name.ToLower() == lowered);
                if (supplier is { IsSecret: false }) throw RegistreException.Conflict("Ce nom figure déjà au registre.");
                supplier ??= db.Suppliers.Add(new Supplier { Name = "" }).Entity;
                supplier.IsSecret = false;
                Apply(supplier, request);
                await db.SaveChangesAsync();
                return new { supplier.Id };
            });
        });

        suppliers.MapPut("/{id:int}", async (int id, PartyRequest request, RegistreDbContext db, CurrentMember current) =>
        {
            await current.RequireAsync(Permissions.SuppliersManage);
            var supplier = await SupplierAsync(db, current, id);
            Apply(supplier, request);
            await db.SaveChangesAsync();
            return new { supplier.Id };
        });

        suppliers.MapDelete("/{id:int}", async (int id, RegistreDbContext db, CurrentMember current) =>
        {
            await current.RequireAsync(Permissions.SuppliersManage);
            db.Suppliers.Remove(await SupplierAsync(db, current, id));
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        var clients = api.MapGroup("/clients");

        clients.MapGet("/", async (RegistreDbContext db, CurrentMember current) =>
        {
            await current.RequireAsync(Permissions.RegisterView);
            var secrets = await current.SeesSecretsAsync();
            var found = await db.Clients.Where(c => secrets || !c.IsSecret).OrderBy(c => c.Name).ToListAsync();
            var trades = await TradesAsync(db, secrets, o => o.ClientId);
            return found.Select(c => ToDto(c.Id, c.Name, c.Location, c.Notes, [], trades));
        });

        clients.MapPost("/", async (PartyRequest request, RegistreDbContext db, CurrentMember current, Ledger ledger) =>
        {
            await current.RequireAsync(Permissions.SuppliersManage);
            return await ledger.WriteAsync(async () =>
            {
                var lowered = Check.Name(request.Name, "Nom").ToLower();
                var client = await db.Clients.FirstOrDefaultAsync(c => c.Name.ToLower() == lowered);
                if (client is { IsSecret: false }) throw RegistreException.Conflict("Ce nom figure déjà au registre.");
                client ??= db.Clients.Add(new Client { Name = "" }).Entity;
                client.IsSecret = false;
                Apply(client, request);
                await db.SaveChangesAsync();
                return new { client.Id };
            });
        });

        clients.MapPut("/{id:int}", async (int id, PartyRequest request, RegistreDbContext db, CurrentMember current) =>
        {
            await current.RequireAsync(Permissions.SuppliersManage);
            var client = await ClientAsync(db, current, id);
            Apply(client, request);
            await db.SaveChangesAsync();
            return new { client.Id };
        });

        clients.MapDelete("/{id:int}", async (int id, RegistreDbContext db, CurrentMember current) =>
        {
            await current.RequireAsync(Permissions.SuppliersManage);
            db.Clients.Remove(await ClientAsync(db, current, id));
            await db.SaveChangesAsync();
            return Results.NoContent();
        });
    }

    private static async Task<Client> ClientAsync(RegistreDbContext db, CurrentMember current, int id)
    {
        var secrets = await current.SeesSecretsAsync();
        return await db.Clients.SingleOrDefaultAsync(c => c.Id == id && (secrets || !c.IsSecret))
            ?? throw RegistreException.NotFound();
    }

    private static async Task<Supplier> SupplierAsync(RegistreDbContext db, CurrentMember current, int id)
    {
        var secrets = await current.SeesSecretsAsync();
        return await db.Suppliers.Include(s => s.Products)
            .SingleOrDefaultAsync(s => s.Id == id && (secrets || !s.IsSecret))
            ?? throw RegistreException.NotFound();
    }

    private static async Task<Dictionary<int, Trade>> TradesAsync(
        RegistreDbContext db, bool secrets, Func<Order, int?> party)
    {
        var orders = await db.Orders.Include(o => o.Lines)
            .Where(o => o.Status != OrderStatus.Cancelled && (secrets || !o.IsSecret))
            .ToListAsync();
        return orders.Where(o => party(o) != null)
            .GroupBy(o => party(o)!.Value)
            .ToDictionary(g => g.Key, g => new Trade(
                g.Count(),
                g.Where(o => o.Status == OrderStatus.Fulfilled).Sum(o => o.Lines.Sum(l => l.Quantity * l.UnitPrice)),
                g.Max(o => o.Date)));
    }

    private static PartyDto ToDto(
        int id, string name, string location, string notes, IReadOnlyList<SupplierProductDto> products,
        Dictionary<int, Trade> trades)
    {
        var trade = trades.GetValueOrDefault(id);
        return new(id, name, location, notes, products, trade?.Tickets ?? 0, trade?.Total ?? 0, trade?.LastDate);
    }

    private static void Apply(Client client, PartyRequest request)
    {
        client.Name = Check.Name(request.Name, "Nom");
        client.Location = Check.Text(request.Location);
        client.Notes = Check.Text(request.Notes);
    }

    private static void Apply(Supplier supplier, PartyRequest request)
    {
        supplier.Name = Check.Name(request.Name, "Nom");
        supplier.Location = Check.Text(request.Location);
        supplier.Notes = Check.Text(request.Notes);
        var products = request.Products ?? [];
        if (products.Any(p => p is null)) throw RegistreException.Invalid("Une ligne est illisible.");
        supplier.Products = products
            .DistinctBy(p => p.ItemId)
            .Select(p => new SupplierProduct { ItemId = p.ItemId, Price = Check.Amount(p.Price, "Prix", Check.MaxPrice) })
            .ToList();
    }
}
