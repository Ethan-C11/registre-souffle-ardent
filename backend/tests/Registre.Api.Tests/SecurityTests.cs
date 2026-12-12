using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Registre.Api.Tests;

public class SecurityTests : IAsyncLifetime
{
    private readonly ClanFixture _clan = new();
    private HttpClient Chief => _clan.Chief;

    public Task InitializeAsync() => _clan.InitializeAsync();
    public Task DisposeAsync() => _clan.DisposeAsync();

    private async Task<int> WareAsync(string name = "Fer") =>
        (await Chief.Post("/api/items", new { name, buyPrice = 3, sellPrice = 9, contributionValue = 7 })).Id();

    private static object Contract(int itemId, int quantity = 1, decimal price = 10, bool secret = false, object? type = null) => new
    {
        type = type ?? "sale",
        counterparty = "Belethor",
        isSecret = secret,
        lines = new[] { new { itemId, quantity, unitPrice = price } },
    };

    private static object Coin(decimal gold, bool secret = false) => new { quantity = 0, gold, reason = "Recensement", isSecret = secret };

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
    public async Task Hidden_entries_leave_no_gap_and_spend_only_hidden_coin()
    {
        var ware = await WareAsync();
        var shadow = (await _clan.EnrolAsync("Vex", "Admin")).InSecretMode();

        var first = (await Chief.Post("/api/orders", Contract(ware))).Id();
        var hidden = (await shadow.Post("/api/orders", Contract(ware, secret: true))).Id();
        var second = (await Chief.Post("/api/orders", Contract(ware))).Id();
        Assert.Equal(first + 1, second);
        Assert.True(hidden > 1_000_000_000);

        await shadow.Post("/api/movements/adjustments", Coin(100, secret: true));
        Assert.Equal(HttpStatusCode.Conflict, await PostStatusAsync("/api/movements/adjustments", Coin(-50)));
        Assert.Equal(0, (await Chief.Get("/api/treasury")).GetProperty("gold").GetDecimal());
        Assert.Equal(100, (await shadow.Get("/api/treasury")).GetProperty("gold").GetDecimal());
    }

    [Fact]
    public async Task A_hidden_engagement_keeps_its_name_to_itself()
    {
        var ware = await WareAsync();
        var shadow = (await _clan.EnrolAsync("Vex", "Admin")).InSecretMode();
        object Engagement(string label, bool secret, string? seen = null) => new
        {
            label,
            type = "purchase",
            counterparty = "Alvor",
            intervalDays = 7,
            nextDate = "2026-01-05",
            seenNextDate = seen,
            active = true,
            isSecret = secret,
            lines = new[] { new { itemId = ware, quantity = 1, unitPrice = 3 } },
        };
        var id = (await Chief.Post("/api/recurring-orders", Engagement("Fer", false))).Id();
        await Chief.Post($"/api/recurring-orders/{id}/generate");

        // The leaf was opened before the contract was drawn up.
        var stale = await shadow.PutAsJsonAsync($"/api/recurring-orders/{id}", Engagement("Contrebande", true, "2026-01-05"));
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        var fresh = await shadow.PutAsJsonAsync($"/api/recurring-orders/{id}", Engagement("Contrebande", true, "2026-01-12"));
        Assert.True(fresh.IsSuccessStatusCode);

        var seen = (await Chief.Get("/api/orders"))[0];
        Assert.Equal(JsonValueKind.Null, seen.GetProperty("recurringLabel").ValueKind);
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
