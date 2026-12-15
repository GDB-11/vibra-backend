using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using BindSharp;
using Dapper;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;
using Vibra.Migrations.Tests;
using Vibra.Modules.Catalog.Api;
using Vibra.Modules.Streaming.Api;
using Vibra.Modules.Streaming.Application.Errors;
using Vibra.Modules.Streaming.Application.Services;
using Vibra.Modules.Streaming.Application.Storage;
using Vibra.Shared.Api;

namespace Vibra.Modules.Streaming.Tests;

/// <summary>Reloj que la prueba adelanta a mano.</summary>
public sealed class AdjustableClock : TimeProvider
{
    private DateTimeOffset _now = new(2001, 3, 4, 5, 6, 7, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => _now;

    public void Advance(TimeSpan time) => _now += time;
}

/// <summary><c>vibra-music</c> en memoria.</summary>
internal sealed class FakeAudioStorage : IAudioObjectStorage
{
    public ConcurrentDictionary<Guid, byte[]> Uploads { get; } = new();

    public ConcurrentDictionary<Guid, byte[]> Tracks { get; } = new();

    public ConcurrentDictionary<Guid, byte[]> Previews { get; } = new();

    /// <summary>Simula que R2 no acepta la vista previa.</summary>
    public bool FailPreviewUploads { get; set; }

    /// <summary>Simula que R2 no responde al descargar.</summary>
    public bool FailDownloads { get; set; }

    /// <summary>Archivos temporales que se pidieron, para comprobar que se borran.</summary>
    public ConcurrentBag<string> Destinations { get; } = [];

    public Task<Result<UploadUrl, StorageError>> CreateUploadUrlAsync(
        Guid uploadKey, CancellationToken cancellationToken) =>
        Ok(new UploadUrl(
            new Uri($"https://r2.example.test/uploads/{uploadKey}.flac?firma=secreta"),
            new DateTimeOffset(2001, 3, 4, 5, 21, 7, TimeSpan.Zero)));

    public Task<Result<long?, StorageError>> FindUploadSizeAsync(
        Guid uploadKey, CancellationToken cancellationToken) =>
        Ok(Uploads.TryGetValue(uploadKey, out var content) ? (long?)content.Length : null);

    public async Task<Result<DownloadOutcome, StorageError>> DownloadUploadAsync(
        Guid uploadKey, string destinationPath, long maxBytes, CancellationToken cancellationToken)
    {
        if (FailDownloads)
            return new DownloadUploadFailed(new HttpRequestException("R2 no responde."));

        if (!Uploads.TryGetValue(uploadKey, out var content))
            return DownloadOutcome.Missing;

        if (content.Length > maxBytes)
            return DownloadOutcome.TooLarge;

        Destinations.Add(destinationPath);
        await File.WriteAllBytesAsync(destinationPath, content, cancellationToken);

        return DownloadOutcome.Downloaded;
    }

    public async Task<Result<Unit, StorageError>> UploadTrackAsync(
        Guid fileKey, string sourcePath, CancellationToken cancellationToken)
    {
        Assert.True(Tracks.TryAdd(fileKey, await File.ReadAllBytesAsync(sourcePath, cancellationToken)));

        return Unit.Value;
    }

    public async Task<Result<Unit, StorageError>> UploadPreviewAsync(
        Guid fileKey, string sourcePath, CancellationToken cancellationToken)
    {
        if (FailPreviewUploads)
            return new UploadPreviewFailed(new HttpRequestException("R2 no responde."));

        Destinations.Add(sourcePath);
        Assert.True(Previews.TryAdd(fileKey, await File.ReadAllBytesAsync(sourcePath, cancellationToken)));

        return Unit.Value;
    }

    private static Task<Result<T, StorageError>> Ok<T>(T value) =>
        Task.FromResult(Result<T, StorageError>.Success(value));
}

/// <summary>
/// La API real y el procesador del worker sobre la misma base, con el almacenamiento en memoria.
/// La cuenta con sesión es administradora.
/// </summary>
internal sealed class IngestApi : IAsyncDisposable
{
    public const long MaxUploadBytes = 2 * 1024 * 1024;

    private readonly WebApplicationFactory<Program> _host;
    private readonly ServiceProvider _worker;

    private IngestApi(string connectionString)
    {
        ConnectionString = connectionString;
        _host = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:Postgres", connectionString);
            builder.UseSetting("Database:MigrateOnStartup", "true");
            builder.UseSetting("Jwt:SigningKey", "clave-solo-para-pruebas-0123456789abcdef");
            builder.UseSetting("Streaming:CdnBaseUrl", StreamingApi.CdnBaseUrl);
            builder.UseSetting("Streaming:SigningKey", StreamingApi.SigningKey);
            builder.UseSetting("Ingest:MaxUploadBytes", MaxUploadBytes.ToString());
            builder.ConfigureServices(services =>
            {
                services.AddSingleton<TimeProvider>(Clock);
                services.AddSingleton<ILoggerProvider>(Logs);
                services.RemoveAll<IAudioObjectStorage>();
                services.AddSingleton<IAudioObjectStorage>(Storage);
            });
        });
        Client = _host.CreateClient();

        // El mismo registro que Vibra.Worker.
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Ingest:MaxUploadBytes"] = MaxUploadBytes.ToString(),
                ["ObjectStorage:ServiceUrl"] = "https://r2.example.test",
                ["ObjectStorage:AccessKeyId"] = "prueba",
                ["ObjectStorage:SecretAccessKey"] = "prueba",
            })
            .Build();
        var services = new ServiceCollection()
            .AddSingleton<IConfiguration>(configuration)
            .AddSingleton<TimeProvider>(Clock)
            .AddLogging()
            .AddSingleton(_ => NpgsqlDataSource.Create(connectionString))
            .AddStreamingIngestWorker()
            .AddCatalogTrackPublishing();
        services.RemoveAll<IAudioObjectStorage>();
        services.AddSingleton<IAudioObjectStorage>(Storage);
        _worker = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
    }

    public AdjustableClock Clock { get; } = new();

    public CapturingLoggerProvider Logs { get; } = new();

    public FakeAudioStorage Storage { get; } = new();

    public HttpClient Client { get; }

    public string ConnectionString { get; }

    public static async Task<IngestApi> StartAsync(PostgresFixture postgres)
    {
        var api = new IngestApi(await postgres.CreateDatabaseAsync());
        var userCode = await api.SignInAsync();
        api._host.Services.GetRequiredService<IOptions<AdminSettings>>().Value.UserCodes.Add(userCode);

        await api.ExecuteAsync(
            """
            INSERT INTO catalog."Artist" ("Name") VALUES ('Banda');

            INSERT INTO catalog."Album" ("ArtistId", "Title", "ReleaseDate", "PriceCents", "Currency")
            SELECT "ArtistId", 'Disco', '2022-03-01', 2490, 'PEN' FROM catalog."Artist";

            INSERT INTO billing."Plan" ("Interval", "PriceCents", "Currency", "StoreProductId")
            VALUES ('Monthly', 700, 'PEN', 'prueba.mensual');
            """);

        return api;
    }

    /// <summary>Una pista nueva, pendiente y sin audio.</summary>
    public async Task<Guid> AddTrackAsync()
    {
        await using var connection = new NpgsqlConnection(ConnectionString);

        return await connection.ExecuteScalarAsync<Guid>(
            """
            INSERT INTO catalog."Track"
                ("AlbumId", "Title", "DiscNumber", "TrackNumber", "DurationMs", "Status", "PriceCents", "Currency")
            SELECT "AlbumId", 'Nueva', 1, (SELECT count(*) + 1 FROM catalog."Track"), 1, 'Pending', 340, 'PEN'
            FROM catalog."Album"
            RETURNING "TrackCode"
            """);
    }

    /// <summary>Crea un trabajo y devuelve su código y la clave de subida.</summary>
    public async Task<(Guid Id, Guid UploadKey)> CreateJobAsync(Guid trackCode)
    {
        using var response = await Client.PostAsJsonAsync("/v1/ingest-jobs", new { trackId = trackCode });
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var id = body.GetProperty("id").GetGuid();

        return (id, await ScalarAsync<Guid>(
            """SELECT "UploadKey" FROM streaming."IngestJob" WHERE "IngestJobCode" = @id""", new { id }));
    }

    /// <summary>Crea un trabajo, sube el contenido y lo deja en cola.</summary>
    public async Task<(Guid Id, Guid UploadKey)> QueueJobAsync(Guid trackCode, byte[] content)
    {
        var job = await CreateJobAsync(trackCode);
        Storage.Uploads[job.UploadKey] = content;
        using var response = await CompleteAsync(job.Id);
        response.EnsureSuccessStatusCode();

        return job;
    }

    public Task<HttpResponseMessage> CompleteAsync(Guid jobCode) =>
        Client.PostAsync($"/v1/ingest-jobs/{jobCode}/complete", null);

    public Task<JsonElement> ReadJobAsync(Guid jobCode) =>
        Client.GetFromJsonAsync<JsonElement>($"/v1/ingest-jobs/{jobCode}");

    public async Task<Result<bool, StreamingModuleError>> ProcessNextAsync()
    {
        await using var scope = _worker.CreateAsyncScope();

        return await scope.ServiceProvider.GetRequiredService<IIngestProcessor>()
            .ProcessNextAsync(CancellationToken.None);
    }

    public async Task ExecuteAsync(string sql, object? parameters = null)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.ExecuteAsync(sql, parameters);
    }

    public async Task<T?> ScalarAsync<T>(string sql, object? parameters = null)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);

        return await connection.ExecuteScalarAsync<T>(sql, parameters);
    }

    /// <summary>Registra otra cuenta, sin permisos, y devuelve su token.</summary>
    public async Task<AuthenticationHeaderValue> RegisterListenerAsync()
    {
        using var response = await RegisterAsync();
        var tokens = await response.Content.ReadFromJsonAsync<JsonElement>();

        return new AuthenticationHeaderValue("Bearer", tokens.GetProperty("accessToken").GetString());
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await _host.DisposeAsync();
        await _worker.DisposeAsync();
    }

    private Task<HttpResponseMessage> RegisterAsync() =>
        Client.PostAsJsonAsync("/v1/auth/register", new
        {
            email = $"persona-{Guid.NewGuid():N}@example.com",
            password = "Correcta-123",
            displayName = "Persona",
        });

    private async Task<string> SignInAsync()
    {
        Client.DefaultRequestHeaders.Authorization = await RegisterListenerAsync();
        var me = await Client.GetFromJsonAsync<JsonElement>("/v1/me");

        return me.GetProperty("id").GetString()!;
    }
}
