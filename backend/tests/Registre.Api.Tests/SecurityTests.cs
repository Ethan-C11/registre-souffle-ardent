using System.Text.Json;
using System.Net;
using System.Net.Http.Json;

namespace Registre.Api.Tests;

public class SecurityTests : IAsyncLifetime
{
    private readonly ClanFixture _clan = new();
    private HttpClient Chief => _clan.Chief;

    public Task InitializeAsync() => _clan.InitializeAsync();
    public Task DisposeAsync() => _clan.DisposeAsync();

    private async Task<int> WareAsync(string name = "Fer") =>
        (await Chief.Post("/api/items", new { name, buyPrice = 3, sellPrice = 9, contributionValue = 7 })).Id();

    private static object Contract(int itemId, int quantity = 1, decimal price = 10, object? type = null) => new
    {
        type = type ?? "sale",
        counterparty = "Belethor",
        lines = new[] { new { itemId, quantity, unitPrice = price } },
    };

    private static object Coin(decimal gold) => new { quantity = 0, gold, reason = "Recensement" };

    private static object Credentials(string login, string password) => new { login, password };

    private async Task<HttpStatusCode> PostStatusAsync(string url, object? body = null, HttpClient? client = null) =>
        (await (client ?? Chief).PostAsJsonAsync(url, body ?? new { })).StatusCode;

    [Fact]
    public async Task Oversized_and_unknown_values_are_refused()
    {
        var ware = await WareAsync();

        Assert.Equal(HttpStatusCode.BadRequest, await PostStatusAsync("/api/orders", Contract(ware, 1_000_000_000, 1_000_000_000)));
        Assert.Equal(HttpStatusCode.BadRequest, await PostStatusAsync("/api/orders", Contract(ware, type: 99)));
        Assert.Equal(HttpStatusCode.BadRequest, await PostStatusAsync("/api/orders", Contract(ware, type: "99")));
        Assert.Equal(HttpStatusCode.BadRequest,
            await PostStatusAsync("/api/orders", new { type = "sale", counterparty = "X", lines = new object?[] { null } }));
        Assert.Equal(HttpStatusCode.BadRequest, (await Chief.GetAsync("/api/reports/week?week=0001-01-01")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Chief.GetAsync("/api/orders")).StatusCode);
    }

    [Fact]
    public async Task An_unrecorded_dealing_moves_stock_and_coin_and_leaves_nothing_behind()
    {
        var ware = await WareAsync();
        await Chief.Post("/api/off-book", new { quantity = 0, gold = 100 });
        await Chief.Post("/api/off-book", new { itemId = ware, quantity = 5, gold = -40.50m });

        Assert.Equal(59.50m, (await Chief.Get("/api/treasury")).GetProperty("gold").GetDecimal());
        Assert.Equal(5, (await Chief.Get("/api/items"))[0].GetProperty("quantity").GetInt32());
        Assert.Empty(await DealingsAsync());
        Assert.Empty((await Chief.Get("/api/orders")).EnumerateArray());

        // The coin is real: it can be spent in the open, and no more than there is.
        Assert.Equal(HttpStatusCode.Conflict, await PostStatusAsync("/api/off-book", new { quantity = 0, gold = -60 }));
        Assert.Equal(HttpStatusCode.Conflict, await PostStatusAsync("/api/off-book", new { itemId = ware, quantity = -6, gold = 0 }));
        await Chief.Post("/api/movements/adjustments", Coin(-59.50m));
        Assert.Equal(0, (await Chief.Get("/api/treasury")).GetProperty("gold").GetDecimal());
    }

    [Fact]
    public async Task Only_admins_deal_off_the_books_whatever_a_rank_is_granted()
    {
        var everything = (await Chief.Get("/api/ranks")).EnumerateArray()
            .Single(r => r.GetProperty("isFounder").GetBoolean()).GetProperty("permissions");
        await Chief.Post("/api/ranks", new { name = "Second", permissions = everything });
        var second = await _clan.EnrolAsync("Vex", "Second");
        var owner = await _clan.EnrolAsync("Delphine", "Propriétaire");

        foreach (var client in new[] { second, owner })
        {
            Assert.Equal(HttpStatusCode.Forbidden,
                await PostStatusAsync("/api/off-book", new { quantity = 0, gold = 10 }, client));
            Assert.False((await client.Get("/api/auth/status")).GetProperty("member").GetProperty("isAdmin").GetBoolean());
        }
    }

    [Fact]
    public async Task Off_book_tickets_and_recurring_orders_stay_between_admins()
    {
        var ware = await WareAsync();
        await Chief.Post("/api/off-book", new { quantity = 0, gold = 100 });
        var lines = new[] { new { itemId = ware, quantity = 4, unitPrice = 5 } };
        var owner = await _clan.EnrolAsync("Delphine", "Propriétaire");
        object Recurring(bool offBook) => new
        {
            label = "Contrebande",
            type = "purchase",
            counterparty = "Alvor",
            intervalDays = 7,
            nextDate = "2026-01-05",
            seenNextDate = "2026-01-05",
            active = true,
            isOffBook = offBook,
            lines,
        };

        await Chief.Post("/api/orders/off-book", new { type = "purchase", lines });
        var id = (await Chief.Post("/api/recurring-orders", Recurring(true))).Id();

        // The owner manages tickets, yet sees nothing of it and cannot do the same.
        Assert.Empty((await owner.Get("/api/recurring-orders")).EnumerateArray());
        Assert.Equal(HttpStatusCode.NotFound, await PostStatusAsync($"/api/recurring-orders/{id}/generate", client: owner));
        Assert.Equal(HttpStatusCode.NotFound, (await owner.DeleteAsync($"/api/recurring-orders/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await owner.PutAsJsonAsync($"/api/recurring-orders/{id}", Recurring(false))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, await PostStatusAsync("/api/recurring-orders", Recurring(true), owner));
        Assert.Equal(HttpStatusCode.Forbidden,
            await PostStatusAsync("/api/orders/off-book", new { type = "sale", lines }, owner));

        await Chief.Post($"/api/recurring-orders/{id}/generate");

        Assert.Equal(60, (await Chief.Get("/api/treasury")).GetProperty("gold").GetDecimal());
        Assert.Equal(8, (await Chief.Get("/api/items"))[0].GetProperty("quantity").GetInt32());
        Assert.Equal("2026-01-12", (await Chief.Get("/api/recurring-orders"))[0].GetProperty("nextDate").GetString());
        Assert.Empty(await DealingsAsync());
        foreach (var url in new[] { "/api/orders", "/api/suppliers", "/api/clients" })
            Assert.Empty((await Chief.Get(url)).EnumerateArray());
    }

    /// <summary>The chronicle, without the leaves written when the wares themselves were drawn up.</summary>
    private async Task<IEnumerable<JsonElement>> DealingsAsync() =>
        (await Chief.Get("/api/movements")).EnumerateArray().Where(m => m.GetProperty("kind").GetString() != "itemChange");

    [Fact]
    public async Task An_outdated_recurring_order_leaf_is_refused()
    {
        var ware = await WareAsync();
        object Recurring(string seen) => new
        {
            label = "Fer",
            type = "purchase",
            counterparty = "Alvor",
            intervalDays = 7,
            nextDate = "2026-01-05",
            seenNextDate = seen,
            active = true,
            lines = new[] { new { itemId = ware, quantity = 1, unitPrice = 3 } },
        };
        var id = (await Chief.Post("/api/recurring-orders", Recurring("2026-01-05"))).Id();
        await Chief.Post($"/api/recurring-orders/{id}/generate");

        // The leaf was opened before the ticket was drawn up.
        var stale = await Chief.PutAsJsonAsync($"/api/recurring-orders/{id}", Recurring("2026-01-05"));
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
    }

    [Fact]
    public async Task A_struck_off_ware_stays_empty()
    {
        var ware = await WareAsync();
        var purchase = (await Chief.Post("/api/orders", Contract(ware, type: "purchase", price: 0))).Id();
        await Chief.Post($"/api/items/{ware}/archive");

        Assert.Equal(HttpStatusCode.Conflict, await PostStatusAsync($"/api/orders/{purchase}/fulfill"));
        Assert.Equal(HttpStatusCode.BadRequest, await PostStatusAsync("/api/orders", Contract(ware)));
    }

    [Fact]
    public async Task Closing_the_register_ends_every_copy_of_the_session()
    {
        var first = await _clan.EnrolAsync("Faendal", "Propriétaire");
        var copy = _clan.Anonymous();
        await copy.Post("/api/auth/login", Credentials("faendal", "motdepasse"));

        await first.Post("/api/auth/logout");

        Assert.Equal(HttpStatusCode.Unauthorized, (await copy.GetAsync("/api/items")).StatusCode);
    }

    [Fact]
    public async Task Guessing_is_slowed_per_name_without_shutting_out_the_others()
    {
        await _clan.EnrolAsync("Faendal", "Propriétaire");
        var guesser = _clan.Anonymous();
        for (var i = 0; i < 5; i++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized,
                await PostStatusAsync("/api/auth/login", Credentials("faendal", "mauvais-mot"), guesser));
        }

        Assert.Equal(HttpStatusCode.TooManyRequests,
            await PostStatusAsync("/api/auth/login", Credentials("faendal", "motdepasse"), guesser));
        Assert.Equal(HttpStatusCode.OK,
            await PostStatusAsync("/api/auth/login", Credentials("ysolde", "motdepasse"), guesser));
    }

    [Fact]
    public async Task One_cannot_reset_their_own_password_or_borrow_a_name()
    {
        var me = (await Chief.Get("/api/auth/status")).GetProperty("member").Id();
        var rankId = (await Chief.Get("/api/ranks"))[0].Id();

        var reset = await Chief.PutAsJsonAsync($"/api/members/{me}",
            new { name = "Ysolde", rankId, login = "ysolde", password = "autre-mot-de-passe" });
        var twin = await PostStatusAsync("/api/members", new { name = "YSOLDE", rankId });

        Assert.Equal(HttpStatusCode.BadRequest, reset.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, twin);
    }

    [Fact]
    public async Task A_form_from_elsewhere_cannot_act_and_answers_are_protected()
    {
        var outsider = _clan.Anonymous();
        outsider.DefaultRequestHeaders.Remove("X-Registre-Request");

        var forged = await outsider.PostAsync("/api/auth/logout", new FormUrlEncodedContent([]));
        var read = await Chief.GetAsync("/api/items");

        Assert.Equal(HttpStatusCode.Forbidden, forged.StatusCode);
        Assert.Equal("DENY", read.Headers.GetValues("X-Frame-Options").Single());
        Assert.Contains("frame-ancestors 'none'", read.Headers.GetValues("Content-Security-Policy").Single());
        Assert.True(read.Headers.CacheControl!.NoStore);
    }
}
