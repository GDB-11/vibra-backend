using System.Net;
using Vibra.Migrations.Tests;
using Vibra.Modules.Streaming.Application.Errors;

namespace Vibra.Modules.Streaming.Tests;

public sealed class IngestProcessorTests : IClassFixture<FlacSamples>, IAsyncLifetime
{
    private readonly FlacSamples _samples;
    private readonly PostgresFixture _postgres = new();
    private IngestApi _api = null!;

    public IngestProcessorTests(FlacSamples samples)
    {
        _samples = samples;
    }

    public async Task InitializeAsync()
    {
        await _postgres.InitializeAsync();
        _api = await IngestApi.StartAsync(_postgres);
    }

    public async Task DisposeAsync()
    {
        await _api.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    private byte[] ValidFlac() => File.ReadAllBytes(_samples.Flac(96000, 24, 1));

    private async Task ProcessOneAsync()
    {
        var result = await _api.ProcessNextAsync();

        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.Cause?.ToString() : null);
        Assert.True(result.Value);
    }

    // Se lee de la base: al adelantar el reloj caduca el token de la sesión.
    private async Task AssertStatusAsync(Guid job, string status) =>
        Assert.Equal(
            $"{status}|{status == "Failed"}",
            await _api.ScalarAsync<string>(
                """
                SELECT "Status" || '|' || CASE WHEN "ErrorMessage" IS NULL THEN 'False' ELSE 'True' END
                FROM streaming."IngestJob" WHERE "IngestJobCode" = @job
                """,
                new { job }));

    private Task<string?> TrackStatusAsync(Guid track) =>
        _api.ScalarAsync<string>("""SELECT "Status" FROM catalog."Track" WHERE "TrackCode" = @track""", new { track });

    private Task<long> AudioFilesAsync() => _api.ScalarAsync<long>("""SELECT count(*) FROM streaming."AudioFile" """);

    private Task<Guid> FileKeyAsync(string kind) =>
        _api.ScalarAsync<Guid>("""SELECT "FileKey" FROM streaming."AudioFile" WHERE "Kind" = @kind""", new { kind });

    [Fact]
    public async Task Does_nothing_without_queued_jobs()
    {
        // Un trabajo sin confirmar no se toma.
        await _api.CreateJobAsync(await _api.AddTrackAsync());

        var result = await _api.ProcessNextAsync();

        Assert.True(result.IsSuccess);
        Assert.False(result.Value);
    }

    [Fact]
    public async Task Registers_the_audio_and_publishes_the_track()
    {
        var track = await _api.AddTrackAsync();
        var content = ValidFlac();
        var (job, _) = await _api.QueueJobAsync(track, content);
        Assert.Equal("Queued", (await _api.ReadJobAsync(job)).GetProperty("status").GetString());

        await ProcessOneAsync();

        await AssertStatusAsync(job, "Succeeded");
        Assert.Equal("Ready", await TrackStatusAsync(track));
        var stored = Assert.Single(_api.Storage.Tracks);
        Assert.Equal(content, stored.Value);
        Assert.Equal(
            $"Full|{stored.Key}|{content.Length}|2000|96000|24|1|2000",
            await _api.ScalarAsync<string>(
                """
                SELECT concat_ws('|', a."Kind", a."FileKey", a."SizeBytes", a."DurationMs", a."SampleRateHz",
                                 a."BitDepth", a."Channels", t."DurationMs")
                FROM streaming."AudioFile" a JOIN catalog."Track" t ON t."TrackId" = a."TrackId"
                WHERE a."Kind" = 'Full'
                """));
        var preview = Assert.Single(_api.Storage.Previews);
        Assert.NotEqual(stored.Key, preview.Key);
        Assert.Equal(
            $"{preview.Key}|{preview.Value.Length}|44100|2|t",
            await _api.ScalarAsync<string>(
                """
                SELECT concat_ws('|', "FileKey", "SizeBytes", "SampleRateHz", "Channels", "BitDepth" IS NULL)
                FROM streaming."AudioFile" WHERE "Kind" = 'Preview'
                """));
        Assert.InRange(
            await _api.ScalarAsync<int>("""SELECT "DurationMs" FROM streaming."AudioFile" WHERE "Kind" = 'Preview'"""),
            1900, 2100);
        Assert.All(_api.Storage.Destinations, path => Assert.False(File.Exists(path)));

        // Sin derechos: 403 con la vista previa de la pista ingerida.
        using var locked = await _api.Client.GetAsync($"/v1/tracks/{track}/stream");

        Assert.Equal(HttpStatusCode.Forbidden, locked.StatusCode);
        Assert.Contains($"previews/{preview.Key}.m4a", await locked.Content.ReadAsStringAsync());

        await _api.ExecuteAsync(
            """
            INSERT INTO billing."Subscription"
                ("UserId", "PlanId", "Status", "CurrentPeriodStart", "CurrentPeriodEnd", "CancelAtPeriodEnd")
            SELECT u."UserId", p."PlanId", 'Active', @start, @end, false FROM identity."User" u, billing."Plan" p
            """,
            new { start = _api.Clock.GetUtcNow().AddDays(-1), end = _api.Clock.GetUtcNow().AddDays(29) });
        using var stream = await _api.Client.GetAsync($"/v1/tracks/{track}/stream");

        Assert.Equal(HttpStatusCode.OK, stream.StatusCode);
        Assert.Contains($"tracks/{stored.Key}.flac", await stream.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Fails_an_invalid_file_at_once_and_allows_a_new_job()
    {
        var track = await _api.AddTrackAsync();
        var (job, _) = await _api.QueueJobAsync(track, "no es audio"u8.ToArray());

        await ProcessOneAsync();

        await AssertStatusAsync(job, "Failed");
        Assert.Equal("Pending", await TrackStatusAsync(track));
        Assert.Equal(0, await AudioFilesAsync());
        Assert.Empty(_api.Storage.Tracks);
        Assert.Empty(_api.Storage.Previews);
        Assert.All(_api.Storage.Destinations, path => Assert.False(File.Exists(path)));
        using var again = await _api.CompleteAsync(job);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);

        var (retry, _) = await _api.QueueJobAsync(track, ValidFlac());
        await ProcessOneAsync();
        await AssertStatusAsync(retry, "Succeeded");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Fails_a_file_that_disappeared_or_grew_after_being_confirmed(bool disappeared)
    {
        var (job, uploadKey) = await _api.QueueJobAsync(await _api.AddTrackAsync(), ValidFlac());

        if (disappeared)
            _api.Storage.Uploads.Clear();
        else
            _api.Storage.Uploads[uploadKey] = new byte[IngestApi.MaxUploadBytes + 1];

        await ProcessOneAsync();

        await AssertStatusAsync(job, "Failed");
    }

    [Fact]
    public async Task Retries_an_infrastructure_failure_and_gives_up()
    {
        var (job, _) = await _api.QueueJobAsync(await _api.AddTrackAsync(), ValidFlac());
        _api.Storage.FailDownloads = true;

        for (var attempt = 1; attempt <= 3; attempt++)
        {
            var result = await _api.ProcessNextAsync();

            Assert.True(result.IsFailure);
            Assert.IsType<StreamingModuleError.DataAccess>(result.Error);
            await AssertStatusAsync(job, attempt < 3 ? "Queued" : "Failed");

            // El reintento espera.
            Assert.False((await _api.ProcessNextAsync()).Value);
            _api.Clock.Advance(TimeSpan.FromMinutes(1));
        }
    }

    [Fact]
    public async Task Does_not_publish_a_track_without_its_preview()
    {
        var track = await _api.AddTrackAsync();
        var (job, _) = await _api.QueueJobAsync(track, ValidFlac());
        _api.Storage.FailPreviewUploads = true;

        var result = await _api.ProcessNextAsync();

        Assert.True(result.IsFailure);
        Assert.IsType<StreamingModuleError.DataAccess>(result.Error);
        await AssertStatusAsync(job, "Queued");
        Assert.Equal("Pending", await TrackStatusAsync(track));
        Assert.Equal(0, await AudioFilesAsync());

        _api.Storage.FailPreviewUploads = false;
        _api.Clock.Advance(TimeSpan.FromMinutes(1));
        await ProcessOneAsync();

        await AssertStatusAsync(job, "Succeeded");
        Assert.Equal("Ready", await TrackStatusAsync(track));
        Assert.Equal(2, await AudioFilesAsync());
        Assert.All(_api.Storage.Destinations, path => Assert.False(File.Exists(path)));
    }

    [Fact]
    public async Task Takes_over_an_abandoned_job_and_replaces_what_it_left()
    {
        var track = await _api.AddTrackAsync();
        var (job, _) = await _api.QueueJobAsync(track, ValidFlac());
        // Un worker lo tomó, registró el audio y murió antes de publicar la pista.
        await _api.ExecuteAsync(
            """
            UPDATE streaming."IngestJob" SET "Status" = 'Processing', "StartedAt" = @now, "AttemptCount" = 1;

            INSERT INTO streaming."AudioFile"
                ("TrackId", "Kind", "FileKey", "SizeBytes", "DurationMs", "SampleRateHz", "BitDepth", "Channels")
            SELECT "TrackId", k, gen_random_uuid(), 1, 1, 44100, 16, 2
            FROM streaming."IngestJob", unnest(ARRAY['Full', 'Preview']) AS k;
            """,
            new { now = _api.Clock.GetUtcNow() });

        Assert.False((await _api.ProcessNextAsync()).Value);

        _api.Clock.Advance(TimeSpan.FromMinutes(15));
        await ProcessOneAsync();

        await AssertStatusAsync(job, "Succeeded");
        Assert.Equal("Ready", await TrackStatusAsync(track));
        Assert.Equal(2, await AudioFilesAsync());
        Assert.Equal(Assert.Single(_api.Storage.Tracks).Key, await FileKeyAsync("Full"));
        Assert.Equal(Assert.Single(_api.Storage.Previews).Key, await FileKeyAsync("Preview"));
    }

    [Fact]
    public async Task Gives_up_on_a_job_that_keeps_being_abandoned()
    {
        var (job, _) = await _api.QueueJobAsync(await _api.AddTrackAsync(), ValidFlac());
        await _api.ExecuteAsync(
            """UPDATE streaming."IngestJob" SET "Status" = 'Processing', "StartedAt" = @now, "AttemptCount" = 3""",
            new { now = _api.Clock.GetUtcNow() });
        _api.Clock.Advance(TimeSpan.FromMinutes(15));

        await ProcessOneAsync();

        await AssertStatusAsync(job, "Failed");
        Assert.Empty(_api.Storage.Tracks);
    }
}
