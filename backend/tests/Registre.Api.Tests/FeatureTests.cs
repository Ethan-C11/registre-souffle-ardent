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
        string type, object line, string party = "Belethor", string? date = null, HttpClient? by = null)
    {
        var client = by ?? Chief;
        var id = (await client.Post("/api/orders",
            new { type, counterparty = party, date, lines = new[] { line } })).Id();
        await client.Post($"/api/orders/{id}/fulfill");
        return id;
    }

    private static object Ware(int itemId, int quantity, decimal unitPrice) => new { itemId, quantity, unitPrice };
    private static object Service(string label, decimal unitPrice) => new { label, quantity = 1, unitPrice };

    private async Task<JsonElement> WeekAsync(string? start = null) => await Chief.Get($"/api/week?start={start ?? Day()}");
    private static decimal Number(JsonElement element, string name) => element.GetProperty(name).GetDecimal();

    [Fact]
    public async Task A_rank_without_the_register_only_sees_the_wares_and_what_they_sell_for()
    {
        await WareAsync();
        await Chief.Post("/api/ranks", new { name = "Curieux", permissions = Array.Empty<string>(), tabs = new[] { "coffres" } });
        var visitor = await _clan.EnrolAsync("Faendal", "Curieux");

        var ware = (await visitor.Get("/api/items"))[0];
        Assert.Equal(9, Number(ware, "sellPrice"));
        Assert.Equal(1000, ware.GetProperty("quantity").GetInt32());
        Assert.Equal(JsonValueKind.Null, ware.GetProperty("buyPrice").ValueKind);
        Assert.Equal(JsonValueKind.Null, ware.GetProperty("contributionValue").ValueKind);
        foreach (var url in new[]
        {
            "/api/participations", "/api/members", "/api/orders", "/api/week", "/api/clients", "/api/movements",
            "/api/treasury",
        })
            Assert.Equal(HttpStatusCode.Forbidden, (await visitor.GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task A_newcomer_waits_as_a_visitor_and_is_shown_nothing()
    {
        var rank = (await Chief.Get("/api/ranks")).EnumerateArray().Single(r => r.GetProperty("isDefault").GetBoolean());
        Assert.Equal("Visiteur", rank.GetProperty("name").GetString());

        var visitor = await _clan.EnrolAsync("Faendal", "Visiteur");

        Assert.Empty((await visitor.Get("/api/auth/status")).GetProperty("member").GetProperty("tabs").EnumerateArray());
        foreach (var url in new[]
        {
            "/api/items", "/api/categories", "/api/participations", "/api/suppliers", "/api/members", "/api/treasury",
        })
            Assert.Equal(HttpStatusCode.Forbidden, (await visitor.GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task Anyone_may_sign_up_and_waits_until_an_admin_gives_a_rank()
    {
        var newcomer = _clan.Anonymous();
        await newcomer.Post("/api/auth/register", new { name = "Lydia", login = "lydia", password = "motdepasse" });

        Assert.Equal(HttpStatusCode.Forbidden, (await newcomer.GetAsync("/api/items")).StatusCode);
        Assert.Single((await Chief.Get("/api/participations")).EnumerateArray());
        var waiting = (await Chief.Get("/api/members")).EnumerateArray().Single(m => m.GetProperty("waiting").GetBoolean());

        // Taken names are refused, and the waiting rank cannot be opened up for those who sign up.
        Assert.Equal(HttpStatusCode.Conflict, (await _clan.Anonymous().PostAsJsonAsync("/api/auth/register",
            new { name = "Autre", login = "LYDIA", password = "motdepasse" })).StatusCode);
        var ranks = (await Chief.Get("/api/ranks")).EnumerateArray().ToList();
        var visitor = ranks.Single(r => r.GetProperty("isDefault").GetBoolean()).Id();
        await Chief.PutAsJsonAsync($"/api/ranks/{visitor}",
            new { name = "Visiteur", permissions = new[] { "register.view" }, tabs = new[] { "coffres" } });
        Assert.Equal(HttpStatusCode.Forbidden, (await newcomer.GetAsync("/api/items")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Chief.DeleteAsync($"/api/ranks/{visitor}")).StatusCode);

        var member = ranks.Single(r => r.GetProperty("name").GetString() == "Membre").Id();
        (await Chief.PutAsJsonAsync($"/api/members/{waiting.Id()}",
            new { name = "Lydia", rankId = member, login = "lydia" })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, (await newcomer.GetAsync("/api/items")).StatusCode);
    }

    [Fact]
    public async Task A_plain_member_looks_at_three_tabs_and_writes_nothing()
    {
        var ware = await WareAsync();
        var member = await _clan.EnrolAsync("Faendal", "Membre");

        var tabs = (await member.Get("/api/auth/status")).GetProperty("member").GetProperty("tabs")
            .EnumerateArray().Select(t => t.GetString());
        Assert.Equal(["coffres", "participations", "fournisseurs"], tabs);
        foreach (var url in new[] { "/api/items", "/api/participations", "/api/suppliers" })
            Assert.Equal(HttpStatusCode.OK, (await member.GetAsync(url)).StatusCode);
        foreach (var url in new[] { "/api/orders", "/api/recurring-orders", "/api/suppliers", "/api/expenses" })
            Assert.Equal(HttpStatusCode.Forbidden,
                (await member.PostAsJsonAsync(url, new { name = "X", lines = new[] { Ware(ware, 1, 1) } })).StatusCode);
    }

    [Fact]
    public async Task An_employee_buys_and_sells_and_the_one_who_brought_the_wares_is_credited()
    {
        var ware = await WareAsync();
        await Chief.Post("/api/ranks", new
        {
            name = "Marchand",
            permissions = new[] { "register.view", "orders.manage", "orders.fulfill" },
        });
        var employee = await _clan.EnrolAsync("Orloff", "Marchand");
        var id = (await Chief.Get("/api/members")).EnumerateArray()
            .Single(m => m.GetProperty("name").GetString() == "Orloff").Id();

        var ticket = (await employee.Post("/api/orders",
            new { type = "purchase", counterparty = "Orloff", contributorId = id, lines = new[] { Ware(ware, 10, 0) } })).Id();
        await employee.Post($"/api/orders/{ticket}/fulfill");
        await TicketAsync("sale", Ware(ware, 1, 9), by: employee);
        await employee.Post("/api/recurring-orders", new
        {
            label = "Fer", type = "purchase", counterparty = "Orloff", intervalDays = 7, nextDate = Day(),
            active = true, contributorId = id, lines = new[] { Ware(ware, 1, 1) },
        });
        await Chief.Post("/api/movements/adjustments",
            new { itemId = ware, quantity = 2, gold = 0, reason = "Récolte", contributorId = id });

        var share = (await Chief.Get("/api/participations")).EnumerateArray().Single(p => p.Id() == id);
        Assert.Equal(84, Number(share, "contribution"));
        Assert.Equal(HttpStatusCode.Forbidden,
            (await employee.PostAsJsonAsync("/api/items", new { name = "Arc" })).StatusCode);
    }

    [Fact]
    public async Task The_week_adds_its_own_rent_and_citizenships_to_the_tax()
    {
        await Chief.Post("/api/movements/adjustments", new { quantity = 0, gold = 1000, reason = "x" });
        (await Chief.PutAsJsonAsync("/api/tax-scale", new
        {
            brackets = Array.Empty<object>(), rent = 500, citizenshipPrice = 20, citizens = 1,
        })).EnsureSuccessStatusCode();

        async Task<JsonElement> ForecastAsync(string day) =>
            (await Chief.Get($"/api/week?start={day}")).GetProperty("forecast");
        async Task ChargeAsync(string day, int? rent, int citizens) =>
            (await Chief.PutAsJsonAsync("/api/week/charges", new { weekStart = day, rent, citizens })).EnsureSuccessStatusCode();

        await ChargeAsync(Day(-7), 650, 3);
        Assert.Equal(710, Number(await ForecastAsync(Day(-7)), "total"));
        // Another week falls back on the rent and citizens of the scale.
        Assert.Equal(520, Number(await ForecastAsync(Day()), "total"));
        await ChargeAsync(Day(), 300, 5);
        Assert.Equal(400, Number(await ForecastAsync(Day()), "total"));

        await Chief.Post("/api/taxes", new { weekStart = Day(), amount = 400 });
        Assert.Equal(100, Number((await Chief.Get("/api/taxes"))[0], "citizenship"));
        Assert.Equal(HttpStatusCode.Conflict, (await Chief.PutAsJsonAsync("/api/week/charges",
            new { weekStart = Day(), rent = 1, citizens = 1 })).StatusCode);
    }

    [Fact]
    public async Task Admins_arrange_the_tabs_and_choose_which_a_rank_is_shown()
    {
        var employee = await _clan.EnrolAsync("Faendal", "Membre");
        async Task<List<string?>> TabsAsync(HttpClient client) => (await client.Get("/api/auth/status"))
            .GetProperty("member").GetProperty("tabs").EnumerateArray().Select(t => t.GetString()).ToList();

        (await Chief.PutAsJsonAsync("/api/tab-order", new { tabs = new[] { "tickets", "coffres" } })).EnsureSuccessStatusCode();
        Assert.Equal(["coffres", "participations"], (await TabsAsync(employee)).Take(2));
        Assert.DoesNotContain("chroniques", await TabsAsync(employee));
        Assert.Equal(HttpStatusCode.Forbidden, (await employee.GetAsync("/api/movements")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await employee.PutAsJsonAsync("/api/tab-order", new { tabs = Array.Empty<string>() })).StatusCode);

        var rank = (await Chief.Get("/api/ranks")).EnumerateArray().Single(r => r.GetProperty("name").GetString() == "Membre");
        var permissions = rank.GetProperty("permissions");
        (await Chief.PutAsJsonAsync($"/api/ranks/{rank.Id()}",
            new { name = "Membre", permissions, tabs = new[] { "chroniques" } })).EnsureSuccessStatusCode();

        Assert.Equal(["chroniques"], await TabsAsync(employee));
        Assert.Equal(HttpStatusCode.OK, (await employee.GetAsync("/api/movements")).StatusCode);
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

        var scale = await owner.PutAsJsonAsync("/api/tax-scale", new { brackets = Array.Empty<object>() });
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
    }

    [Fact]
    public async Task The_week_adds_up_and_the_scale_taxes_it_by_slices()
    {
        var ware = await WareAsync();
        var me = (await Chief.Get("/api/auth/status")).GetProperty("member").Id();
        var put = await Chief.PutAsJsonAsync("/api/tax-scale", new
        {
            brackets = new[] { new { from = 0, rate = 0 }, new { from = 500, rate = 10 }, new { from = 1500, rate = 15 } },
            rent = 200,
        });
        Assert.True(put.IsSuccessStatusCode);

        await TicketAsync("sale", Ware(ware, 200, 10));
        await TicketAsync("serviceRendered", Service("Escorte", 100.50m));
        await TicketAsync("servicePaid", Service("Forge", 20.25m), party: "Alvor");
        await Chief.Post("/api/salaries", new { memberId = me, amount = 30 });
        var note = (await Chief.Post("/api/expenses", new { memberId = me, amount = 10, reason = "Auberge" })).Id();
        await Chief.Post($"/api/expenses/{note}/pay");
        await TicketAsync("purchase", Ware(ware, 10, 4), party: "Alvor");

        var week = await Chief.Get($"/api/week?start={Day()}");
        var totals = week.GetProperty("totals");
        Assert.Equal(2000, Number(totals, "sales"));
        Assert.Equal(40, Number(totals, "purchases"));
        Assert.Equal(10, Number(totals, "expenses"));
        Assert.Equal(30, Number(totals, "salaries"));
        Assert.Equal(20.25m, Number(totals, "servicesPaid"));
        Assert.Equal(2000.25m, Number(totals, "result"));
        var forecast = week.GetProperty("forecast");
        // 0 on the first 500, 100 on the next thousand, 75.04 on the last 500.25.
        Assert.Equal(175.04m, Number(forecast, "tax"));
        Assert.Equal(375.04m, Number(forecast, "total"));

        var before = Number(await Chief.Get("/api/treasury"), "gold");
        // On turnover nothing paid out is taken off; a flow left out is not taxed at all.
        async Task<decimal> BaseAsync(bool onProfit, params string[] flows)
        {
            (await Chief.PutAsJsonAsync("/api/tax-scale",
                new { brackets = Array.Empty<object>(), taxOnProfit = onProfit, taxBase = flows })).EnsureSuccessStatusCode();
            return Number((await WeekAsync()).GetProperty("forecast"), "base");
        }
        Assert.Equal(2100.50m, await BaseAsync(false, "sales", "servicesRendered", "salaries"));
        Assert.Equal(1970m, await BaseAsync(true, "sales", "salaries"));
        await Chief.Put("/api/tax-scale", new
        {
            brackets = new[] { new { from = 0, rate = 0 }, new { from = 500, rate = 10 }, new { from = 1500, rate = 15 } },
            taxBase = new[] { "sales", "servicesRendered", "purchases", "expenses", "salaries", "servicesPaid" },
        });

        await Chief.Post("/api/taxes", new { weekStart = Day(), amount = 375.04m });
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
