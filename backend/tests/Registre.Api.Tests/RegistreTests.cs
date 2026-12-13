using System.Net;
using System.Net.Http.Json;

namespace Registre.Api.Tests;

public class RegistreTests : IAsyncLifetime
{
    private readonly ClanFixture _clan = new();
    private HttpClient Chief => _clan.Chief;

    public Task InitializeAsync() => _clan.InitializeAsync();
    public Task DisposeAsync() => _clan.DisposeAsync();

    private async Task<int> WareAsync(string name = "Lingot de fer") =>
        (await Chief.Post("/api/items", new { name, buyPrice = 5, sellPrice = 9, contributionValue = 7 })).Id();

    private Task StockAsync(int itemId, int quantity) =>
        Chief.Post("/api/movements/adjustments", new { itemId, quantity, gold = 0, reason = "Recensement" });

    private Task CoinAsync(decimal gold) =>
        Chief.Post("/api/movements/adjustments", new { quantity = 0, gold, reason = "Recensement" });

    private async Task<int> QuantityAsync(int itemId) =>
        (await Chief.Get("/api/items")).EnumerateArray().Single(i => i.Id() == itemId).GetProperty("quantity").GetInt32();

    private async Task<decimal> CoffersAsync() => (await Chief.Get("/api/treasury")).GetProperty("gold").GetDecimal();

    private static object Contract(string type, int itemId, int quantity, decimal price) => new
    {
        type,
        counterparty = "Belethor",
        lines = new[] { new { itemId, quantity, unitPrice = price } },
    };

    [Fact]
    public async Task Strangers_read_nothing_and_the_clan_is_founded_once()
    {
        var stranger = _clan.Anonymous();

        Assert.Equal(HttpStatusCode.Unauthorized, (await stranger.GetAsync("/api/items")).StatusCode);
        var again = await stranger.PostAsJsonAsync("/api/auth/found",
            new { clanName = "Autre", name = "Intrus", login = "intrus", password = "motdepasse" });
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
    }

    [Fact]
    public async Task A_deposit_fills_the_stores_and_counts_for_the_member()
    {
        var ware = await WareAsync();
        var me = (await Chief.Get("/api/auth/status")).GetProperty("member").Id();

        await Chief.Post("/api/movements", new { kind = "deposit", memberId = me, itemId = ware, quantity = 3, gold = 100 });
        await Chief.Post("/api/movements", new { kind = "withdrawal", memberId = me, itemId = ware, quantity = 1, gold = 0 });

        Assert.Equal(2, await QuantityAsync(ware));
        Assert.Equal(100, await CoffersAsync());
        var member = (await Chief.Get("/api/members")).EnumerateArray().Single(m => m.Id() == me);
        Assert.Equal(100 + 3 * 7 - 7, member.GetProperty("contribution").GetDecimal());
    }

    [Fact]
    public async Task A_sale_moves_goods_and_coin_only_once()
    {
        var ware = await WareAsync();
        await StockAsync(ware, 5);
        var order = (await Chief.Post("/api/orders", Contract("sale", ware, 4, 10))).Id();

        await Chief.Post($"/api/orders/{order}/fulfill");
        var twice = await Chief.PostAsync($"/api/orders/{order}/fulfill", null);

        Assert.Equal(HttpStatusCode.Conflict, twice.StatusCode);
        Assert.Equal(1, await QuantityAsync(ware));
        Assert.Equal(40, await CoffersAsync());
    }

    [Fact]
    public async Task Stores_and_coffers_never_go_below_zero()
    {
        var ware = await WareAsync();
        var sale = (await Chief.Post("/api/orders", Contract("sale", ware, 1, 10))).Id();
        var purchase = (await Chief.Post("/api/orders", Contract("purchase", ware, 1, 10))).Id();

        Assert.Equal(HttpStatusCode.Conflict, (await Chief.PostAsync($"/api/orders/{sale}/fulfill", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Chief.PostAsync($"/api/orders/{purchase}/fulfill", null)).StatusCode);
        Assert.Equal(0, await QuantityAsync(ware));
        Assert.Equal(0, await CoffersAsync());
    }

    [Fact]
    public async Task A_recurring_engagement_writes_a_contract_and_advances_its_date()
    {
        var ware = await WareAsync();
        var engagement = (await Chief.Post("/api/recurring-orders", new
        {
            label = "Fer de Rivebois",
            type = "purchase",
            counterparty = "Alvor",
            intervalDays = 7,
            nextDate = "2026-01-05",
            active = true,
            lines = new[] { new { itemId = ware, quantity = 2, unitPrice = 5 } },
        })).Id();

        await Chief.Post($"/api/recurring-orders/{engagement}/generate");

        var contract = (await Chief.Get("/api/orders")).EnumerateArray().Single();
        Assert.Equal("2026-01-05", contract.GetProperty("dueDate").GetString());
        var template = (await Chief.Get("/api/recurring-orders")).EnumerateArray().Single();
        Assert.Equal("2026-01-12", template.GetProperty("nextDate").GetString());
    }

    [Fact]
    public async Task The_stock_typed_on_a_ware_is_written_as_a_correction()
    {
        object Leaf(int quantity, int seen) => new
        {
            name = "Lingot d'or",
            buyPrice = 1,
            sellPrice = 2,
            contributionValue = 2,
            quantity,
            seenQuantity = seen,
        };
        var id = (await Chief.Post("/api/items", Leaf(12, 0))).Id();

        Assert.Equal(HttpStatusCode.Conflict, (await Chief.PutAsJsonAsync($"/api/items/{id}", Leaf(3, 5))).StatusCode);
        (await Chief.PutAsJsonAsync($"/api/items/{id}", Leaf(9, 12))).EnsureSuccessStatusCode();
        (await Chief.PutAsJsonAsync($"/api/items/{id}", Leaf(9, 9))).EnsureSuccessStatusCode();

        Assert.Equal(9, (await Chief.Get("/api/items"))[0].GetProperty("quantity").GetInt32());
        var written = (await Chief.Get("/api/movements")).EnumerateArray()
            .Where(m => m.GetProperty("kind").GetString() == "adjustment")
            .Select(m => m.GetProperty("quantity").GetInt32());
        Assert.Equal([-3, 12], written);
    }

    [Fact]
    public async Task Every_change_to_a_ware_is_written_in_the_chronicle()
    {
        object Leaf(string name, decimal sell) => new { name, buyPrice = 1, sellPrice = sell, contributionValue = 2 };
        var id = (await Chief.Post("/api/items", Leaf("Ambre", 2))).Id();
        var category = (await Chief.Post("/api/categories", new { number = 77, name = "Gemmes" })).Id();

        (await Chief.PutAsJsonAsync($"/api/items/{id}", Leaf("Ambre brut", 2.5m))).EnsureSuccessStatusCode();
        (await Chief.PutAsJsonAsync($"/api/items/{id}", Leaf("Ambre brut", 2.5m))).EnsureSuccessStatusCode();
        await Chief.Post("/api/items/classify", new { itemIds = new[] { id }, categoryId = category });
        await Chief.Post($"/api/items/{id}/archive");

        var notes = (await Chief.Get("/api/movements")).EnumerateArray()
            .Select(m => m.GetProperty("reason").GetString()!).Reverse();
        Assert.Equal(
            [
                "Marchandise créée : achat 1, vente 2, participation 2",
                "Nom : Ambre → Ambre brut ; Prix de vente : 2 → 2,5",
                "Catégorie : Sans catégorie → Gemmes",
                "Marchandise supprimée",
            ],
            notes);
    }

    [Fact]
    public async Task Entries_can_be_amended_with_their_lines()
    {
        var iron = await WareAsync();
        var leather = await WareAsync("Cuir");
        object Supplier(int item) => new { name = "Alvor", products = new[] { new { itemId = item, price = 4 } } };
        object Engagement(int item) => new
        {
            label = "Livraison",
            type = "purchase",
            counterparty = "Alvor",
            intervalDays = 7,
            nextDate = "2026-01-05",
            active = true,
            seenNextDate = "2026-01-05",
            lines = new[] { new { itemId = item, quantity = 2, unitPrice = 5 } },
        };
        var supplier = (await Chief.Post("/api/suppliers", Supplier(iron))).Id();
        var engagement = (await Chief.Post("/api/recurring-orders", Engagement(iron))).Id();

        Assert.True((await Chief.PutAsJsonAsync($"/api/suppliers/{supplier}", Supplier(leather))).IsSuccessStatusCode);
        Assert.True((await Chief.PutAsJsonAsync($"/api/recurring-orders/{engagement}", Engagement(leather))).IsSuccessStatusCode);

        var product = (await Chief.Get("/api/suppliers"))[0].GetProperty("products").EnumerateArray().Single();
        Assert.Equal(leather, product.GetProperty("itemId").GetInt32());
        var line = (await Chief.Get("/api/recurring-orders"))[0].GetProperty("lines").EnumerateArray().Single();
        Assert.Equal(leather, line.GetProperty("itemId").GetInt32());
    }

    [Fact]
    public async Task Nobody_rises_above_their_own_rank_and_the_departed_are_shut_out()
    {
        var recruit = await _clan.EnrolAsync("Faendal", "Membre");
        var forbidden = await recruit.PostAsJsonAsync("/api/items", new { name = "Arc" });
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

        var recruiter = (await Chief.Post("/api/ranks", new { name = "Recruteur", permissions = new[] { "members.manage" } })).Id();
        var steward = await _clan.EnrolAsync("Delphine", "Recruteur");
        var ranks = await Chief.Get("/api/ranks");
        var chiefRank = ranks.EnumerateArray().Single(r => r.GetProperty("isFounder").GetBoolean()).Id();
        var promotion = await steward.PostAsJsonAsync("/api/members", new { name = "Complice", rankId = chiefRank });
        Assert.Equal(HttpStatusCode.Forbidden, promotion.StatusCode);
        Assert.True(recruiter > 0);

        var faendal = (await Chief.Get("/api/members")).EnumerateArray().Single(m => m.GetProperty("name").GetString() == "Faendal").Id();
        await Chief.DeleteAsync($"/api/members/{faendal}");
        Assert.Equal(HttpStatusCode.Unauthorized, (await recruit.GetAsync("/api/items")).StatusCode);
    }
}
