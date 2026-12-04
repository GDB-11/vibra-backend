using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Dapper;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;
using Vibra.Migrations.Tests;

namespace Vibra.Modules.Billing.Tests;

/// <summary>El host real sobre una base vacía migrada, con una sesión iniciada.</summary>
public sealed class BillingApi : IAsyncDisposable
{
    private readonly WebApplicationFactory<Program> _host;
    private readonly string _connectionString;

    private BillingApi(string connectionString)
    {
        _connectionString = connectionString;
        _host = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:Postgres", connectionString);
            builder.UseSetting("Database:MigrateOnStartup", "true");
            builder.UseSetting("Jwt:SigningKey", "clave-solo-para-pruebas-0123456789abcdef");
            builder.UseSetting("Streaming:CdnBaseUrl", "https://cdn.example.test");
            builder.UseSetting("Streaming:SigningKey", "clave-de-streaming-solo-para-pruebas-0123456789");
        });
        Client = _host.CreateClient();
    }

    public HttpClient Client { get; }

    /// <summary>Cliente sin sesión.</summary>
    public HttpClient CreateAnonymousClient() => _host.CreateClient();

    public static async Task<BillingApi> StartAsync(PostgresFixture postgres)
    {
        var api = new BillingApi(await postgres.CreateDatabaseAsync());
        await api.SignInAsync();

        return api;
    }

    public async Task ExecuteAsync(string sql, object? parameters = null)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.ExecuteAsync(sql, parameters);
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await _host.DisposeAsync();
    }

    private async Task SignInAsync()
    {
        using var response = await Client.PostAsJsonAsync("/v1/auth/register", new
        {
            email = $"persona-{Guid.NewGuid():N}@example.com",
            password = "Correcta-123",
            displayName = "Persona",
        });
        var tokens = await response.Content.ReadFromJsonAsync<JsonElement>();

        Client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokens.GetProperty("accessToken").GetString());
    }
}
