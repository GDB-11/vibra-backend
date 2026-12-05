using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Dapper;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Vibra.Migrations.Tests;

namespace Vibra.Modules.Billing.Tests;

/// <summary>Reloj que solo avanza cuando la prueba lo pide.</summary>
public sealed class FakeClock : TimeProvider
{
    // Lejos del reloj real: si algo usara el reloj del sistema, las pruebas fallarían.
    private DateTimeOffset _now = new(2001, 3, 4, 5, 6, 7, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => _now;

    public void Advance(TimeSpan time) => _now += time;
}

/// <summary>El host real sobre una base vacía migrada, con una sesión iniciada.</summary>
public sealed class BillingApi : IAsyncDisposable
{
    private const string Password = "Correcta-123";

    private readonly WebApplicationFactory<Program> _host;
    private readonly string _connectionString;

    private BillingApi(string connectionString, bool? demoMode)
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
            if (demoMode is { } enabled)
                builder.UseSetting("Billing:DemoMode", enabled ? "true" : "false");

            builder.ConfigureServices(services => services.AddSingleton<TimeProvider>(Clock));
        });
        Client = _host.CreateClient();
    }

    public HttpClient Client { get; }

    public FakeClock Clock { get; } = new();

    /// <summary>Correo de la cuenta con la sesión iniciada.</summary>
    public string Email { get; } = $"persona-{Guid.NewGuid():N}@example.com";

    /// <summary>Un ámbito de servicios del host, para llamar a los servicios sin pasar por HTTP.</summary>
    public AsyncServiceScope CreateScope() => _host.Services.CreateAsyncScope();

    /// <summary>Cliente sin sesión.</summary>
    public HttpClient CreateAnonymousClient() => _host.CreateClient();

    /// <param name="demoMode"><c>null</c> deja <c>Billing:DemoMode</c> sin configurar.</param>
    public static async Task<BillingApi> StartAsync(PostgresFixture postgres, bool? demoMode = true)
    {
        var api = new BillingApi(await postgres.CreateDatabaseAsync(), demoMode);
        await api.SignInAsync();

        return api;
    }

    public async Task ExecuteAsync(string sql, object? parameters = null)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.ExecuteAsync(sql, parameters);
    }

    public async Task<T> ScalarAsync<T>(string sql, object? parameters = null)
    {
        await using var connection = new NpgsqlConnection(_connectionString);

        return (await connection.ExecuteScalarAsync<T>(sql, parameters))!;
    }

    /// <summary>Vuelve a iniciar sesión: al avanzar el reloj, el token de acceso caduca.</summary>
    public async Task SignInAgainAsync()
    {
        using var response = await Client.PostAsJsonAsync("/v1/auth/login", new { email = Email, password = Password });
        await UseSessionAsync(response);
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
            email = Email,
            password = Password,
            displayName = "Persona",
        });
        await UseSessionAsync(response);
    }

    private async Task UseSessionAsync(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        var tokens = await response.Content.ReadFromJsonAsync<JsonElement>();

        Client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokens.GetProperty("accessToken").GetString());
    }
}
