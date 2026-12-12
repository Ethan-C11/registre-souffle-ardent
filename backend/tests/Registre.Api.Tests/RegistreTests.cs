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

    private Task CoinAsync(long gold) =>
        Chief.Post("/api/movements/adjustments", new { quantity = 0, gold, reason = "Recensement" });

    private async Task<int> QuantityAsync(int itemId) =>
        (await Chief.Get("/api/items")).EnumerateArray().Single(i => i.Id() == itemId).GetProperty("quantity").GetInt32();

    private async Task<long> CoffersAsync() => (await Chief.Get("/api/treasury")).GetProperty("gold").GetInt64();

    private static object Contract(string type, int itemId, int quantity, long price, bool secret = false) => new
    {
        type,
        counterparty = "Belethor",
        isSecret = secret,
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
        Assert.Equal(100 + 3 * 7 - 7, member.GetProperty("contribution").GetInt64());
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
    public async Task Secret_contracts_show_only_in_secret_mode_to_those_allowed()
    {
        var ware = await WareAsync("Skouma");
        await StockAsync(ware, 5);
        var lieutenant = await _clan.EnrolAsync("Brynjolf", "Intendant");
        var shadow = await _clan.EnrolAsync("Vex", "Chef de clan");

        var refused = await Chief.PostAsJsonAsync("/api/orders", Contract("sale", ware, 2, 50, secret: true));
        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);

        shadow.InSecretMode();
        var order = (await shadow.Post("/api/orders", Contract("sale", ware, 2, 50, secret: true))).Id();
        await shadow.Post($"/api/orders/{order}/fulfill");

        Assert.Single((await shadow.Get("/api/orders")).EnumerateArray());
        Assert.Empty((await Chief.Get("/api/orders")).EnumerateArray());
        lieutenant.InSecretMode();
        Assert.Empty((await lieutenant.Get("/api/orders")).EnumerateArray());

        var today = DateTime.Today.ToString("yyyy-MM-dd");
        var open = await Chief.Get($"/api/reports/week?week={today}");
        var hidden = await shadow.Get($"/api/reports/week?week={today}");
        Assert.Equal(0, open.GetProperty("closingGold").GetInt64());
        Assert.Equal(100, hidden.GetProperty("closingGold").GetInt64());
        Assert.Equal(0, (await Chief.Get($"/api/taxes/preview?week={today}")).GetProperty("revenue").GetInt64());
    }

    [Fact]
    public async Task The_tithe_is_levied_on_sales_and_paid_from_the_coffers()
    {
        var ware = await WareAsync();
        await StockAsync(ware, 10);
        await CoinAsync(500);
        var order = (await Chief.Post("/api/orders", Contract("sale", ware, 3, 35))).Id();
        await Chief.Post($"/api/orders/{order}/fulfill");

        var today = DateTime.Today.ToString("yyyy-MM-dd");
        var tax = (await Chief.Post("/api/taxes", new { weekStart = today })).Id();
        await Chief.Post($"/api/taxes/{tax}/pay");

        // 10 % of 105, rounded up.
        Assert.Equal(500 + 105 - 11, await CoffersAsync());
        var report = await Chief.Get($"/api/reports/week?week={today}");
        Assert.Equal(11, report.GetProperty("tax").GetProperty("amount").GetInt64());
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
        var recruit = await _clan.EnrolAsync("Faendal", "Recrue");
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
