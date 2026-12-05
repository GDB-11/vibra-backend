using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Dapper;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;
using Vibra.Migrations.Tests;

namespace Vibra.Modules.Streaming.Tests;

/// <summary>Reloj que solo avanza cuando la prueba lo pide.</summary>
public sealed class FakeClock : TimeProvider
{
    // Lejos del reloj real: si algo usara el reloj del sistema, las pruebas fallarían.
    private readonly DateTimeOffset _now = new(2001, 3, 4, 5, 6, 7, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => _now;
}

/// <summary>Guarda todo lo que se registra, para comprobar que no se filtra una URL firmada.</summary>
public sealed class CapturingLoggerProvider : ILoggerProvider
{
    private readonly List<string> _lines = [];

    public IReadOnlyList<string> Lines
    {
        get
        {
            lock (_lines)
                return [.. _lines];
        }
    }

    public ILogger CreateLogger(string categoryName) => new Capture(this);

    public void Dispose()
    {
    }

    private sealed class Capture : ILogger
    {
        private readonly CapturingLoggerProvider _owner;

        public Capture(CapturingLoggerProvider owner)
        {
            _owner = owner;
        }

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            lock (_owner._lines)
                _owner._lines.Add(formatter(state, exception) + exception);
        }
    }
}

/// <summary>El host real sobre una base vacía migrada, con una sesión iniciada.</summary>
public sealed class StreamingApi : IAsyncDisposable
{
    public const string CdnBaseUrl = "https://cdn.example.test";
    public const string SigningKey = "clave-de-streaming-solo-para-pruebas-0123456789";
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);

    private readonly WebApplicationFactory<Program> _host;

    private StreamingApi(string connectionString)
    {
        ConnectionString = connectionString;
        _host = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:Postgres", connectionString);
            builder.UseSetting("Database:MigrateOnStartup", "true");
            builder.UseSetting("Jwt:SigningKey", "clave-solo-para-pruebas-0123456789abcdef");
            builder.UseSetting("Streaming:CdnBaseUrl", CdnBaseUrl + "/");
            builder.UseSetting("Streaming:SigningKey", SigningKey);
            builder.UseSetting("Streaming:UrlLifetime", Lifetime.ToString());
            builder.ConfigureServices(services =>
            {
                services.AddSingleton<TimeProvider>(Clock);
                services.AddSingleton<ILoggerProvider>(Logs);
            });
        });
        Client = _host.CreateClient();
    }

    public FakeClock Clock { get; } = new();

    public CapturingLoggerProvider Logs { get; } = new();

    public HttpClient Client { get; }

    public string ConnectionString { get; }

    /// <summary>Correo de la cuenta con la sesión iniciada.</summary>
    public string Email { get; } = $"persona-{Guid.NewGuid():N}@example.com";

    public static async Task<StreamingApi> StartAsync(PostgresFixture postgres)
    {
        var api = new StreamingApi(await postgres.CreateDatabaseAsync());
        await api.SignInAsync();

        return api;
    }

    public async Task ExecuteAsync(string sql, object? parameters = null)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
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
            email = Email,
            password = "Correcta-123",
            displayName = "Persona",
        });
        var tokens = await response.Content.ReadFromJsonAsync<JsonElement>();

        Client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokens.GetProperty("accessToken").GetString());
    }
}

/// <summary>
/// Una API con una pista lista con audio completo y vista previa, una lista sin audio, una pendiente con
/// audio y una que solo tiene vista previa. La cuenta empieza sin derechos.
/// </summary>
public sealed class StreamingFixture : IAsyncLifetime
{
    public static readonly Guid WithAudio = new("d0000000-0000-4000-8000-000000000001");
    public static readonly Guid WithoutAudio = new("d0000000-0000-4000-8000-000000000002");
    public static readonly Guid Pending = new("d0000000-0000-4000-8000-000000000003");
    public static readonly Guid OnlyPreview = new("d0000000-0000-4000-8000-000000000004");
    public static readonly Guid FullFileKey = new("f0000000-0000-4000-8000-000000000001");
    public static readonly Guid Album = new("b0000000-0000-4000-8000-000000000001");
    public static readonly Guid PendingFileKey = new("f0000000-0000-4000-8000-000000000003");
    public static readonly Guid OnlyPreviewFileKey = new("f0000000-0000-4000-8000-000000000004");
    public static readonly Guid PreviewFileKey = new("f0000000-0000-4000-8000-000000000005");

    private readonly PostgresFixture _postgres = new();

    public StreamingApi Api { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _postgres.InitializeAsync();
        Api = await StartApiAsync();
    }

    /// <summary>Otra API con su propia base y los mismos datos.</summary>
    public async Task<StreamingApi> StartApiAsync()
    {
        var api = await StreamingApi.StartAsync(_postgres);
        await api.ExecuteAsync(
            """
            INSERT INTO catalog."Artist" ("ArtistCode", "Name") VALUES ('a0000000-0000-4000-8000-000000000001', 'Banda');

            INSERT INTO catalog."Album" ("AlbumCode", "ArtistId", "Title", "ReleaseDate", "PriceCents", "Currency")
            SELECT 'b0000000-0000-4000-8000-000000000001', "ArtistId", 'Doble', '2022-03-01', 2490, 'PEN'
            FROM catalog."Artist";

            INSERT INTO catalog."Track"
                ("TrackCode", "AlbumId", "Title", "DiscNumber", "TrackNumber", "DurationMs", "Status", "PriceCents", "Currency")
            SELECT v.code::uuid, al."AlbumId", v.title, 1, v.number, 200000, v.status, 340, 'PEN'
            FROM (VALUES
                ('d0000000-0000-4000-8000-000000000001', 'Con audio', 1, 'Ready'),
                ('d0000000-0000-4000-8000-000000000002', 'Sin audio', 2, 'Ready'),
                ('d0000000-0000-4000-8000-000000000003', 'Pendiente', 3, 'Pending'),
                ('d0000000-0000-4000-8000-000000000004', 'Solo vista previa', 4, 'Ready')
            ) AS v(code, title, number, status)
            CROSS JOIN catalog."Album" al;

            INSERT INTO streaming."AudioFile"
                ("TrackId", "Kind", "FileKey", "SizeBytes", "DurationMs", "SampleRateHz", "BitDepth", "Channels")
            SELECT t."TrackId", v.kind, v.key::uuid, 1000, 200000, 44100, 16, 2
            FROM (VALUES
                ('d0000000-0000-4000-8000-000000000001', 'Full', 'f0000000-0000-4000-8000-000000000001'),
                ('d0000000-0000-4000-8000-000000000003', 'Full', 'f0000000-0000-4000-8000-000000000003'),
                ('d0000000-0000-4000-8000-000000000004', 'Preview', 'f0000000-0000-4000-8000-000000000004'),
                ('d0000000-0000-4000-8000-000000000001', 'Preview', 'f0000000-0000-4000-8000-000000000005')
            ) AS v(track, kind, key)
            JOIN catalog."Track" t ON t."TrackCode" = v.track::uuid;

            INSERT INTO billing."Plan" ("PlanCode", "Interval", "PriceCents", "Currency", "StoreProductId")
            VALUES ('11111111-1111-4111-8111-111111111111', 'Monthly', 700, 'PEN', 'prueba.mensual');
            """);

        return api;
    }

    public async Task DisposeAsync()
    {
        await Api.DisposeAsync();
        await _postgres.DisposeAsync();
    }
}
