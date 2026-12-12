using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using Npgsql;

namespace Registre.Api.Tests;

/// <summary>A fresh database per test, dropped afterwards. Needs the compose Postgres to be up.</summary>
public sealed class ClanFixture : IAsyncLifetime
{
    private readonly string _connection = new NpgsqlConnectionStringBuilder(
        Environment.GetEnvironmentVariable("REGISTRE_TEST_DB")
        ?? "Host=127.0.0.1;Port=5432;Username=registre;Password=registre")
    {
        Database = $"registre_test_{Guid.NewGuid():N}",
        Pooling = false,
    }.ConnectionString;

    private WebApplicationFactory<Program> _factory = null!;

    public HttpClient Chief { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.UseSetting("ConnectionStrings:Registre", _connection));
        Chief = Anonymous();
        await Chief.Post("/api/auth/found", new { clanName = "Clan d'essai", name = "Ysolde", login = "ysolde", password = "motdepasse" });
    }

    public async Task DisposeAsync()
    {
        await _factory.DisposeAsync();
        var target = new NpgsqlConnectionStringBuilder(_connection);
        var name = target.Database;
        target.Database = "postgres";
        await using var connection = new NpgsqlConnection(target.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{name}\" WITH (FORCE)", connection);
        await command.ExecuteNonQueryAsync();
    }

    public HttpClient Anonymous()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Registre-Request", "1");
        return client;
    }

    /// <summary>Enrols a member with the given rank name and returns their signed-in client.</summary>
    public async Task<HttpClient> EnrolAsync(string name, string rank)
    {
        var ranks = await Chief.Get("/api/ranks");
        var rankId = ranks.EnumerateArray().Single(r => r.GetProperty("name").GetString() == rank).GetProperty("id").GetInt32();
        var login = name.ToLowerInvariant();
        await Chief.Post("/api/members", new { name, rankId, login, password = "motdepasse" });

        var client = Anonymous();
        await client.Post("/api/auth/login", new { login, password = "motdepasse" });
        return client;
    }
}

public static class ClientExtensions
{
    public static async Task<JsonElement> Get(this HttpClient client, string url) =>
        await client.GetFromJsonAsync<JsonElement>(url);

    public static async Task<JsonElement> Post(this HttpClient client, string url, object? body = null)
    {
        var response = await client.PostAsJsonAsync(url, body ?? new { });
        var content = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{url} → {(int)response.StatusCode} {content}");
        return content.Length == 0 ? default : JsonSerializer.Deserialize<JsonElement>(content);
    }

    public static int Id(this JsonElement element) => element.GetProperty("id").GetInt32();

    public static HttpClient InSecretMode(this HttpClient client)
    {
        client.DefaultRequestHeaders.Add("X-Registre-Secret", "1");
        return client;
    }
}
