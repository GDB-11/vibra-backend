using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Vibra.Migrations.Tests;

namespace Vibra.Modules.Streaming.Tests;

public sealed class IngestEndpointTests : IAsyncLifetime
{
    private const string Route = "/v1/ingest-jobs";

    private static readonly byte[] Content = [1, 2, 3];

    private readonly PostgresFixture _postgres = new();
    private IngestApi _api = null!;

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

    private static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status, string? type = null)
    {
        using (response)
        {
            var body = await response.Content.ReadAsStringAsync();
            Assert.True(status == response.StatusCode, $"{response.StatusCode}: {body}");
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

            if (type is not null)
                Assert.Equal(
                    $"urn:vibra:problem:{type}",
                    JsonDocument.Parse(body).RootElement.GetProperty("type").GetString());
        }
    }

    [Fact]
    public async Task Only_administrators_can_use_the_endpoints()
    {
        var job = Guid.NewGuid();
        var listener = await _api.RegisterListenerAsync();

        foreach (var (token, status) in new[] { (listener, HttpStatusCode.Forbidden), (null, HttpStatusCode.Unauthorized) })
        {
            _api.Client.DefaultRequestHeaders.Authorization = token;

            await AssertProblemAsync(await _api.Client.PostAsJsonAsync(Route, new { trackId = job }), status);
            await AssertProblemAsync(await _api.CompleteAsync(job), status);
            await AssertProblemAsync(await _api.Client.GetAsync($"{Route}/{job}"), status);
        }
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"trackId":null}""")]
    [InlineData("""{"trackId":"00000000-0000-0000-0000-000000000000"}""")]
    [InlineData("""{"trackId":"no"}""")]
    [InlineData("""{"trackId":"d0000000-0000-4000-8000-000000000001","extra":1}""")]
    [InlineData("")]
    public async Task Rejects_an_invalid_body(string body)
    {
        using var content = new StringContent(body, Encoding.UTF8, "application/json");

        await AssertProblemAsync(await _api.Client.PostAsync(Route, content), HttpStatusCode.BadRequest, "validation");
    }

    [Fact]
    public async Task Creates_a_job_with_an_upload_url_that_is_not_logged()
    {
        var track = await _api.AddTrackAsync();

        using var response = await _api.Client.PostAsJsonAsync(Route, new { trackId = track });
        var job = await response.Content.ReadFromJsonAsync<JsonElement>();
        var id = job.GetProperty("id").GetGuid();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal($"{Route}/{id}", response.Headers.Location?.AbsolutePath);
        Assert.Contains("no-store", response.Headers.CacheControl?.ToString());
        Assert.Equal(track, job.GetProperty("trackId").GetGuid());
        Assert.Equal("AwaitingUpload", job.GetProperty("status").GetString());
        Assert.StartsWith("https://", job.GetProperty("uploadUrl").GetString());
        Assert.Equal(TimeSpan.Zero, job.GetProperty("uploadExpiresAt").GetDateTimeOffset().Offset);
        Assert.DoesNotContain(_api.Logs.Lines, line => line.Contains("firma=secreta"));
    }

    [Fact]
    public async Task Rejects_an_unknown_track_and_one_with_audio()
    {
        var track = await _api.AddTrackAsync();
        await _api.ExecuteAsync(
            """
            INSERT INTO streaming."AudioFile"
                ("TrackId", "Kind", "FileKey", "SizeBytes", "DurationMs", "SampleRateHz", "BitDepth", "Channels")
            SELECT "TrackId", 'Full', gen_random_uuid(), 1, 1, 44100, 16, 2
            FROM catalog."Track" WHERE "TrackCode" = @track
            """,
            new { track });

        await AssertProblemAsync(
            await _api.Client.PostAsJsonAsync(Route, new { trackId = Guid.NewGuid() }),
            HttpStatusCode.NotFound, "track-not-found");
        await AssertProblemAsync(
            await _api.Client.PostAsJsonAsync(Route, new { trackId = track }),
            HttpStatusCode.Conflict, "track-already-has-audio");
    }

    [Fact]
    public async Task Queues_a_job_only_when_the_file_is_there_and_fits()
    {
        var (id, uploadKey) = await _api.CreateJobAsync(await _api.AddTrackAsync());

        await AssertProblemAsync(await _api.CompleteAsync(id), HttpStatusCode.Conflict, "upload-missing");

        _api.Storage.Uploads[uploadKey] = new byte[IngestApi.MaxUploadBytes + 1];
        await AssertProblemAsync(await _api.CompleteAsync(id), HttpStatusCode.Conflict, "upload-too-large");

        _api.Storage.Uploads[uploadKey] = Content;

        for (var attempt = 0; attempt < 2; attempt++)
        {
            using var response = await _api.CompleteAsync(id);
            var job = await response.Content.ReadFromJsonAsync<JsonElement>();

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("Queued", job.GetProperty("status").GetString());
            Assert.Equal(JsonValueKind.Null, job.GetProperty("errorMessage").ValueKind);
        }
    }

    [Fact]
    public async Task Allows_one_active_job_per_track()
    {
        var track = await _api.AddTrackAsync();
        var (second, secondKey) = await _api.CreateJobAsync(track);
        _api.Storage.Uploads[secondKey] = Content;
        await _api.QueueJobAsync(track, Content);

        await AssertProblemAsync(await _api.CompleteAsync(second), HttpStatusCode.Conflict, "ingest-job-active");
    }

    [Fact]
    public async Task Does_not_recognise_an_unknown_job_or_a_query()
    {
        await AssertProblemAsync(await _api.CompleteAsync(Guid.NewGuid()), HttpStatusCode.NotFound, "ingest-job-not-found");
        await AssertProblemAsync(
            await _api.Client.GetAsync($"{Route}/{Guid.NewGuid()}"), HttpStatusCode.NotFound, "ingest-job-not-found");
        await AssertProblemAsync(
            await _api.Client.GetAsync($"{Route}/{Guid.NewGuid()}?x=1"), HttpStatusCode.BadRequest, "validation");
    }
}
