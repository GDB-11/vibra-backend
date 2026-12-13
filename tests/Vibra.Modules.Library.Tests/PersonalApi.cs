using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Dapper;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Vibra.Migrations.Tests;

namespace Vibra.Modules.Testing;

/// <summary>Reloj que solo avanza cuando la prueba lo pide.</summary>
public sealed class FakeClock : TimeProvider
{
    // Lejos del reloj real: si algo usara el reloj del sistema, las pruebas fallarían.
    private DateTimeOffset _now = new(2001, 3, 4, 5, 6, 7, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => _now;

    public void Advance(TimeSpan time) => _now += time;
}

/// <summary>El host real sobre una base migrada con pistas de prueba y una sesión iniciada.</summary>
public sealed class PersonalApi : IAsyncDisposable
{
    public static readonly Guid First = new("d0000000-0000-4000-8000-000000000001");
    public static readonly Guid Second = new("d0000000-0000-4000-8000-000000000002");
    public static readonly Guid Third = new("d0000000-0000-4000-8000-000000000003");
    public static readonly Guid Pending = new("d0000000-0000-4000-8000-000000000004");

    private const string Catalog =
        """
        INSERT INTO catalog."Artist" ("Name") VALUES ('Banda');

        INSERT INTO catalog."Album" ("ArtistId", "Title", "ReleaseDate", "PriceCents", "Currency")
        SELECT "ArtistId", 'Disco', '2020-01-01', 1000, 'PEN' FROM catalog."Artist";

        INSERT INTO catalog."Track"
            ("TrackCode", "AlbumId", "Title", "DiscNumber", "TrackNumber", "DurationMs", "Status",
             "PriceCents", "Currency")
        SELECT v.code::uuid, al."AlbumId", v.title, 1, v.number, 200000, v.status, 300, 'PEN'
        FROM (VALUES
            ('d0000000-0000-4000-8000-000000000001', 'Uno', 1, 'Ready'),
            ('d0000000-0000-4000-8000-000000000002', 'Dos', 2, 'Ready'),
            ('d0000000-0000-4000-8000-000000000003', 'Tres', 3, 'Ready'),
            ('d0000000-0000-4000-8000-000000000004', 'Borrador', 4, 'Pending')
        ) AS v(code, title, number, status)
        CROSS JOIN catalog."Album" al;
        """;

    private readonly WebApplicationFactory<Program> _host;
    private readonly string _connectionString;

    private PersonalApi(string connectionString)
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
            builder.ConfigureServices(services => services.AddSingleton<TimeProvider>(Clock));
        });
        Client = _host.CreateClient();
    }

    /// <summary>Cliente con la sesión de la primera persona.</summary>
    public HttpClient Client { get; }

    public FakeClock Clock { get; } = new();

    public static async Task<PersonalApi> StartAsync(PostgresFixture postgres)
    {
        var api = new PersonalApi(await postgres.CreateDatabaseAsync());
        await SignInAsync(api.Client);
        await api.ExecuteAsync(Catalog);

        return api;
    }

    /// <summary>Cliente sin sesión.</summary>
    public HttpClient CreateAnonymousClient() => _host.CreateClient();

    /// <summary>Cliente con la sesión de otra persona.</summary>
    public async Task<HttpClient> CreateOtherUserAsync()
    {
        var client = _host.CreateClient();
        await SignInAsync(client);

        return client;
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

    /// <summary>Pide la ruta, comprueba que responde 200 y devuelve el JSON.</summary>
    public async Task<JsonElement> GetJsonAsync(string path)
    {
        using var response = await Client.GetAsync(path);

        return await ReadAsync(response, HttpStatusCode.OK);
    }

    public static async Task<JsonElement> ReadAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        var body = await response.Content.ReadAsStringAsync();

        Assert.True(response.StatusCode == expected, $"{response.RequestMessage?.RequestUri} {response.StatusCode}: {body}");

        return JsonDocument.Parse(body).RootElement.Clone();
    }

    public static async Task AssertStatusAsync(Task<HttpResponseMessage> request, HttpStatusCode expected)
    {
        using var response = await request;
        var body = await response.Content.ReadAsStringAsync();

        Assert.True(response.StatusCode == expected, $"{response.RequestMessage?.RequestUri} {response.StatusCode}: {body}");
    }

    /// <summary>Recorre todas las páginas y devuelve los elementos en orden.</summary>
    public async Task<List<JsonElement>> WalkAsync(string path, int limit)
    {
        var items = new List<JsonElement>();
        string? cursor = null;

        // El tope evita un bucle infinito si un cursor no avanzara.
        for (var page = 0; page < 50; page++)
        {
            var json = await GetJsonAsync(
                $"{path}?limit={limit}" + (cursor is null ? string.Empty : $"&cursor={cursor}"));
            items.AddRange(json.GetProperty("items").EnumerateArray());
            cursor = json.GetProperty("nextCursor").GetString();

            if (cursor is null)
                return items;
        }

        throw new InvalidOperationException("La paginación no termina.");
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await _host.DisposeAsync();
    }

    private static async Task SignInAsync(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync("/v1/auth/register", new
        {
            email = $"persona-{Guid.NewGuid():N}@example.com",
            password = "Correcta-123",
            displayName = "Persona",
        });
        response.EnsureSuccessStatusCode();
        var tokens = await response.Content.ReadFromJsonAsync<JsonElement>();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokens.GetProperty("accessToken").GetString());
    }
}
