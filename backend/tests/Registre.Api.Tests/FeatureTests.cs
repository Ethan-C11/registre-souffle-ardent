using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Registre.Api.Tests;

public class FeatureTests : IAsyncLifetime
{
    private readonly ClanFixture _clan = new();
    private HttpClient Chief => _clan.Chief;

    public Task InitializeAsync() => _clan.InitializeAsync();
    public Task DisposeAsync() => _clan.DisposeAsync();

    private static string Day(int offset = 0) => DateTime.Today.AddDays(offset).ToString("yyyy-MM-dd");

    private async Task<int> WareAsync(string name = "Fer", int stock = 1000)
    {
        var id = (await Chief.Post("/api/items", new { name, buyPrice = 3, sellPrice = 9, contributionValue = 7 })).Id();
        await Chief.Post("/api/movements/adjustments", new { itemId = id, quantity = stock, gold = 0, reason = "x" });
        return id;
    }

    private async Task<int> TicketAsync(
        string type, object line, string party = "Belethor", string? date = null, HttpClient? by = null, bool secret = false)
    {
        var client = by ?? Chief;
        var id = (await client.Post("/api/orders",
            new { type, counterparty = party, date, isSecret = secret, lines = new[] { line } })).Id();
        await client.Post($"/api/orders/{id}/fulfill");
        return id;
    }

    private static object Ware(int itemId, int quantity, decimal unitPrice) => new { itemId, quantity, unitPrice };
    private static object Service(string label, decimal unitPrice) => new { label, quantity = 1, unitPrice };

    private async Task<JsonElement> WeekAsync(string? start = null) => await Chief.Get($"/api/week?start={start ?? Day()}");
    private static decimal Number(JsonElement element, string name) => element.GetProperty(name).GetDecimal();

    [Fact]
    public async Task A_plain_member_only_sees_participations()
    {
        var member = await _clan.EnrolAsync("Faendal", "Membre");

        Assert.Equal(2, (await member.Get("/api/participations")).GetArrayLength());
        foreach (var url in new[] { "/api/items", "/api/members", "/api/orders", "/api/week", "/api/clients", "/api/movements" })
            Assert.Equal(HttpStatusCode.Forbidden, (await member.GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task An_owner_trades_and_recruits_but_does_not_rule()
    {
        var ware = await WareAsync();
        var owner = await _clan.EnrolAsync("Delphine", "Propriétaire");
        var plain = (await Chief.Get("/api/ranks")).EnumerateArray()
            .Single(r => r.GetProperty("name").GetString() == "Membre").Id();

        await owner.Post("/api/members", new { name = "Recrue", rankId = plain });
        await TicketAsync("sale", Ware(ware, 2, 10), by: owner);

        var scale = await owner.PutAsJsonAsync("/api/tax-scale", new { brackets = Array.Empty<object>(), sectors = Array.Empty<object>() });
        var category = await owner.PostAsJsonAsync("/api/categories", new { number = 9, name = "Armes" });
        var salary = await owner.PostAsJsonAsync("/api/salaries", new { memberId = 1, amount = 1 });
        Assert.All(new[] { scale, category, salary }, r => Assert.Equal(HttpStatusCode.Forbidden, r.StatusCode));

        var stats = (await Chief.Get("/api/members")).EnumerateArray().Single(m => m.GetProperty("name").GetString() == "Delphine");
        Assert.Equal(1, stats.GetProperty("tickets").GetInt32());
        Assert.Equal(20, Number(stats, "weekSales"));
        Assert.Equal(Day(), stats.GetProperty("lastTicket").GetString());
    }

    [Fact]
    public async Task A_ticket_counts_for_its_own_day_and_files_the_other_party()
    {
        var ware = await WareAsync();
        await TicketAsync("sale", Ware(ware, 3, 10), date: Day(-7));
        await TicketAsync("sale", Ware(ware, 1, 10), party: "belethor");

        Assert.Equal(30, Number((await WeekAsync(Day(-7))).GetProperty("totals"), "sales"));
        Assert.Equal(10, Number((await WeekAsync()).GetProperty("totals"), "sales"));
        var client = (await Chief.Get("/api/clients")).EnumerateArray().Single();
        Assert.Equal(2, client.GetProperty("tickets").GetInt32());
        Assert.Equal(40, Number(client, "total"));
        Assert.Equal(2, (await Chief.Get($"/api/orders?clientId={client.Id()}")).GetArrayLength());

        var tomorrow = await Chief.PostAsJsonAsync("/api/orders",
            new { type = "sale", counterparty = "X", date = Day(1), lines = new[] { Ware(ware, 1, 1) } });
        Assert.Equal(HttpStatusCode.BadRequest, tomorrow.StatusCode);

        var shadow = (await _clan.EnrolAsync("Vex", "Admin")).InSecretMode();
        await TicketAsync("sale", Ware(ware, 1, 50), party: "Un ami", by: shadow, secret: true);
        Assert.Single((await Chief.Get("/api/clients")).EnumerateArray());
        Assert.Equal(2, (await shadow.Get("/api/clients")).GetArrayLength());
    }

    [Fact]
    public async Task The_week_adds_up_and_the_scale_taxes_it_by_slices()
    {
        var ware = await WareAsync();
        var me = (await Chief.Get("/api/auth/status")).GetProperty("member").Id();
        var put = await Chief.PutAsJsonAsync("/api/tax-scale", new
        {
            brackets = new[] { new { from = 0, rate = 0 }, new { from = 500, rate = 10 }, new { from = 1500, rate = 15 } },
            sectors = new[] { new { name = "Récolte", fee = 200 } },
        });
        Assert.True(put.IsSuccessStatusCode);
        var sector = (await Chief.Get("/api/tax-scale")).GetProperty("sectors")[0].Id();

        await TicketAsync("sale", Ware(ware, 200, 10));
        await TicketAsync("serviceRendered", Service("Escorte", 100.50m));
        await TicketAsync("servicePaid", Service("Forge", 20.25m), party: "Alvor");
        await Chief.Post("/api/salaries", new { memberId = me, amount = 30 });
        var note = (await Chief.Post("/api/expenses", new { memberId = me, amount = 10, reason = "Auberge" })).Id();
        await Chief.Post($"/api/expenses/{note}/pay");
        await TicketAsync("purchase", Ware(ware, 10, 4), party: "Alvor");

        var week = await Chief.Get($"/api/week?start={Day()}&sectorId={sector}");
        var totals = week.GetProperty("totals");
        Assert.Equal(2000, Number(totals, "sales"));
        Assert.Equal(40, Number(totals, "purchases"));
        Assert.Equal(10, Number(totals, "expenses"));
        Assert.Equal(30, Number(totals, "salaries"));
        Assert.Equal(20.25m, Number(totals, "servicesPaid"));
        Assert.Equal(2000.25m, Number(totals, "result"));
        var forecast = week.GetProperty("forecast");
        // 0 on the first 500, 100 on the next thousand, 75.04 on the last 500.25.
        Assert.Equal(175.04m, Number(forecast, "taille"));
        Assert.Equal(375.04m, Number(forecast, "total"));

        var before = Number(await Chief.Get("/api/treasury"), "gold");
        await Chief.Post("/api/taxes", new { weekStart = Day(), sectorId = sector, amount = 375.04m });
        Assert.Equal(before - 375.04m, Number(await Chief.Get("/api/treasury"), "gold"));
        var twice = await Chief.PostAsJsonAsync("/api/taxes", new { weekStart = Day(), amount = 1 });
        Assert.Equal(HttpStatusCode.Conflict, twice.StatusCode);

        var report = await Chief.Get($"/api/reports/week?week={Day()}");
        Assert.Equal(375.04m, Number(report.GetProperty("tax"), "amount"));
    }

    [Fact]
    public async Task Wares_are_filed_under_the_clan_categories()
    {
        var ware = await WareAsync();
        var categories = await Chief.Get("/api/categories");
        Assert.Equal([1, 2, 3, 4, 8], categories.EnumerateArray().Select(c => c.GetProperty("number").GetInt32()));

        await Chief.Post("/api/items/classify", new { itemIds = new[] { ware }, categoryId = categories[0].Id() });
        Assert.Equal(categories[0].Id(), (await Chief.Get("/api/items"))[0].GetProperty("categoryId").GetInt32());

        Assert.True((await Chief.DeleteAsync($"/api/categories/{categories[0].Id()}")).IsSuccessStatusCode);
        Assert.Equal(JsonValueKind.Null, (await Chief.Get("/api/items"))[0].GetProperty("categoryId").ValueKind);
    }
}
