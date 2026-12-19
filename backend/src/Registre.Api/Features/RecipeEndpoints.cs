using Microsoft.EntityFrameworkCore;
using Registre.Api.Common;
using Registre.Api.Data;

namespace Registre.Api.Features;

public record IngredientRequest(int ItemId, int Quantity);
public record RecipeRequest(string Name, int ProductId, int ProductQuantity, List<IngredientRequest> Ingredients);
public record CraftRequest(int Times, bool Secret = false);

public record IngredientDto(int ItemId, string Item, int Quantity, int Stock);
public record RecipeDto(
    int Id, string Name, int ProductId, string Product, int? CategoryId, int ProductQuantity,
    decimal Cost, decimal Worth, IReadOnlyList<IngredientDto> Ingredients);

public static class RecipeEndpoints
{
    private const int MaxIngredients = 30;
    private const int MaxTimes = 10_000;

    public static void MapRecipes(this IEndpointRouteBuilder api)
    {
        var recipes = api.MapGroup("/recipes");

        recipes.MapGet("/", async (RegistreDbContext db, CurrentMember current) =>
        {
            await RequireWorkshopAsync(current);
            var all = await db.Recipes
                .Include(r => r.Product)
                .Include(r => r.Ingredients).ThenInclude(i => i.Item)
                .OrderBy(r => r.Name)
                .ToListAsync();
            return all.Select(r => new RecipeDto(
                r.Id, r.Name, r.ProductId, r.Product.Name, r.Product.CategoryId, r.ProductQuantity,
                // What one craft costs at the buying prices, and what its product sells for.
                r.Ingredients.Sum(i => i.Quantity * i.Item.BuyPrice), r.ProductQuantity * r.Product.SellPrice,
                r.Ingredients.OrderBy(i => i.Item.Name)
                    .Select(i => new IngredientDto(i.ItemId, i.Item.Name, i.Quantity, i.Item.Quantity))
                    .ToList()));
        });

        recipes.MapPost("/", async (RecipeRequest request, RegistreDbContext db, CurrentMember current, Ledger ledger) =>
        {
            await current.RequireAdminAsync();
            return await ledger.WriteAsync(async () =>
            {
                var recipe = new Recipe { Name = "" };
                await ApplyAsync(db, recipe, request);
                db.Recipes.Add(recipe);
                return Results.NoContent();
            });
        });

        recipes.MapPut("/{id:int}", async (
            int id, RecipeRequest request, RegistreDbContext db, CurrentMember current, Ledger ledger) =>
        {
            await current.RequireAdminAsync();
            return await ledger.WriteAsync(async () =>
            {
                await ApplyAsync(db, await LoadAsync(db, id), request);
                return Results.NoContent();
            });
        });

        recipes.MapDelete("/{id:int}", async (int id, RegistreDbContext db, CurrentMember current, Ledger ledger) =>
        {
            await current.RequireAdminAsync();
            return await ledger.WriteAsync(async () =>
            {
                db.Recipes.Remove(await LoadAsync(db, id));
                return Results.NoContent();
            });
        });

        // The ingredients leave the stores and the product enters them, all at once or not at all.
        recipes.MapPost("/{id:int}/craft", async (
            int id, CraftRequest request, RegistreDbContext db, CurrentMember current, Ledger ledger) =>
        {
            var actor = await RequireWorkshopAsync(current);
            if (request.Secret) await current.RequireAdminAsync();
            if (request.Times is < 1 or > MaxTimes)
                throw RegistreException.Invalid($"Le nombre de fabrications va de 1 à {MaxTimes}.");

            return await ledger.WriteAsync(async () =>
            {
                var recipe = await LoadAsync(db, id);
                var ids = recipe.Ingredients.Select(i => i.ItemId).Append(recipe.ProductId).ToList();
                var items = await db.Items.Where(i => ids.Contains(i.Id)).ToDictionaryAsync(i => i.Id);

                // Every shortage is told at once, rather than one per attempt.
                var missing = recipe.Ingredients
                    .Select(i => (items[i.ItemId].Name, Short: (long)i.Quantity * request.Times - items[i.ItemId].Quantity))
                    .Where(i => i.Short > 0)
                    .Select(i => $"{i.Name} (il manque {i.Short})")
                    .ToList();
                if (missing.Count > 0)
                    throw RegistreException.Conflict($"Stock insuffisant : {string.Join(", ", missing)}.");
                var made = (long)recipe.ProductQuantity * request.Times;
                if (made > Check.MaxQuantity) throw RegistreException.Invalid("Les réserves ne peuvent en contenir autant.");

                var changes = recipe.Ingredients
                    .Select(i => (i.ItemId, Quantity: -i.Quantity * request.Times))
                    .Append((ItemId: recipe.ProductId, Quantity: (int)made));
                foreach (var (itemId, quantity) in changes)
                {
                    var line = new Movement
                    {
                        Kind = MovementKind.Transformation,
                        RecordedById = actor.Id,
                        ItemId = itemId,
                        Quantity = quantity,
                        Reason = $"{recipe.Name} × {request.Times}",
                    };
                    if (request.Secret) await ledger.ApplyOffBookAsync(line);
                    else await ledger.RecordAsync(line);
                }
                return Results.NoContent();
            });
        });
    }

    private static async Task<Member> RequireWorkshopAsync(CurrentMember current)
    {
        var member = await current.RequireAsync(Permissions.RegisterView);
        await current.RequireTabAsync(Tabs.Transformation);
        return member;
    }

    private static async Task<Recipe> LoadAsync(RegistreDbContext db, int id) =>
        await db.Recipes.Include(r => r.Ingredients).SingleOrDefaultAsync(r => r.Id == id)
        ?? throw RegistreException.NotFound();

    private static async Task ApplyAsync(RegistreDbContext db, Recipe recipe, RecipeRequest request)
    {
        var lines = request.Ingredients ?? [];
        if (lines.Count is 0 or > MaxIngredients || lines.Any(l => l is null))
            throw RegistreException.Invalid($"Une recette compte de 1 à {MaxIngredients} ingrédients.");
        if (lines.Select(l => l.ItemId).Distinct().Count() != lines.Count)
            throw RegistreException.Invalid("Un ingrédient ne se note qu'une fois.");
        if (lines.Any(l => l.ItemId == request.ProductId))
            throw RegistreException.Invalid("Le produit fini ne peut être son propre ingrédient.");
        if (lines.Any(l => Check.Quantity(l.Quantity) == 0) || Check.Quantity(request.ProductQuantity) == 0)
            throw RegistreException.Invalid("Chaque ligne doit porter une quantité.");

        var ids = lines.Select(l => l.ItemId).Append(request.ProductId).ToList();
        if (await db.Items.CountAsync(i => ids.Contains(i.Id) && !i.Archived) != ids.Count)
            throw RegistreException.Invalid("Marchandise inconnue ou supprimée.");

        recipe.Name = Check.Name(request.Name, "Nom de la recette");
        recipe.ProductId = request.ProductId;
        recipe.ProductQuantity = request.ProductQuantity;
        recipe.Ingredients = lines
            .Select(l => new RecipeIngredient { ItemId = l.ItemId, Quantity = l.Quantity })
            .ToList();
    }
}
