using Microsoft.EntityFrameworkCore;
using Registre.Api.Common;
using Registre.Api.Data;

namespace Registre.Api.Features;

public record SupplierProductRequest(int ItemId, long Price);
public record SupplierRequest(string Name, string? Location, string? Notes, List<SupplierProductRequest> Products);
public record SupplierProductDto(int ItemId, string Item, long Price);
public record SupplierDto(int Id, string Name, string Location, string Notes, IReadOnlyList<SupplierProductDto> Products);

public static class SupplierEndpoints
{
    public static void MapSuppliers(this IEndpointRouteBuilder api)
    {
        var suppliers = api.MapGroup("/suppliers");

        suppliers.MapGet("/", async (RegistreDbContext db, CurrentMember current) =>
        {
            await current.GetAsync();
            var found = await db.Suppliers.Include(s => s.Products).ThenInclude(p => p.Item)
                .OrderBy(s => s.Name).ToListAsync();
            return found.Select(s => new SupplierDto(s.Id, s.Name, s.Location, s.Notes,
                s.Products.OrderBy(p => p.Item.Name)
                    .Select(p => new SupplierProductDto(p.ItemId, p.Item.Name, p.Price)).ToList()));
        });

        suppliers.MapPost("/", async (SupplierRequest request, RegistreDbContext db, CurrentMember current) =>
        {
            await current.RequireAsync(Permissions.SuppliersManage);
            var supplier = new Supplier { Name = "" };
            Apply(supplier, request);
            db.Suppliers.Add(supplier);
            await db.SaveChangesAsync();
            return new { supplier.Id };
        });

        suppliers.MapPut("/{id:int}", async (int id, SupplierRequest request, RegistreDbContext db, CurrentMember current) =>
        {
            await current.RequireAsync(Permissions.SuppliersManage);
            var supplier = await db.Suppliers.Include(s => s.Products).SingleOrDefaultAsync(s => s.Id == id)
                ?? throw RegistreException.NotFound();
            Apply(supplier, request);
            await db.SaveChangesAsync();
            return new { supplier.Id };
        });

        suppliers.MapDelete("/{id:int}", async (int id, RegistreDbContext db, CurrentMember current) =>
        {
            await current.RequireAsync(Permissions.SuppliersManage);
            var supplier = await db.Suppliers.FindAsync(id) ?? throw RegistreException.NotFound();
            db.Suppliers.Remove(supplier);
            await db.SaveChangesAsync();
            return Results.NoContent();
        });
    }

    private static void Apply(Supplier supplier, SupplierRequest request)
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
