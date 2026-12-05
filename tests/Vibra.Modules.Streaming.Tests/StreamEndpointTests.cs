using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Web;

namespace Vibra.Modules.Streaming.Tests;

public sealed class StreamEndpointTests : IClassFixture<StreamingFixture>, IAsyncLifetime
{
    private readonly StreamingFixture _fixture;
    private readonly StreamingApi _api;

    public StreamEndpointTests(StreamingFixture fixture)
    {
        _fixture = fixture;
        _api = fixture.Api;
    }

    // La base es común a la clase: cada prueba empieza sin derechos.
    public Task InitializeAsync() => _api.ClearAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private static string StreamRoute(Guid trackCode) => $"/v1/tracks/{trackCode}/stream";

    private static async Task<JsonElement> ReadAsync(HttpResponseMessage response, HttpStatusCode status)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(status == response.StatusCode, $"{response.StatusCode}: {body}");

        return JsonDocument.Parse(body).RootElement.Clone();
    }

    private static string Sign(string path, long expiry)
    {
        var hash = HMACSHA256.HashData(
            Encoding.UTF8.GetBytes(StreamingApi.SigningKey), Encoding.UTF8.GetBytes($"{path}\n{expiry}"));

        return Convert.ToBase64String(hash).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    private void AssertSignedUrl(string? value, string path)
    {
        var url = new Uri(value!);
        var expiry = _api.Clock.GetUtcNow().Add(StreamingApi.Lifetime).ToUnixTimeSeconds();
        var query = HttpUtility.ParseQueryString(url.Query);

        Assert.Equal(StreamingApi.CdnBaseUrl, url.GetLeftPart(UriPartial.Authority));
        Assert.Equal("/" + path, url.AbsolutePath);
        Assert.Equal(expiry.ToString(), query["exp"]);
        Assert.Equal(Sign(path, expiry), query["sig"]);
    }

    private async Task AssertFullTrackAsync()
    {
        using var response = await _api.Client.GetAsync(StreamRoute(StreamingFixture.WithAudio));
        var json = await ReadAsync(response, HttpStatusCode.OK);

        AssertSignedUrl(json.GetProperty("url").GetString(), $"tracks/{StreamingFixture.FullFileKey}.flac");
        Assert.Equal(
            _api.Clock.GetUtcNow().Add(StreamingApi.Lifetime), json.GetProperty("expiresAt").GetDateTimeOffset());
        Assert.Equal(["url", "expiresAt"], json.EnumerateObject().Select(property => property.Name));
    }

    private async Task<JsonElement> ReadLockedAsync(Guid trackCode)
    {
        using var response = await _api.Client.GetAsync(StreamRoute(trackCode));
        var problem = await ReadAsync(response, HttpStatusCode.Forbidden);

        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("no-store", response.Headers.CacheControl?.ToString());
        Assert.Equal("urn:vibra:problem:playback-locked", problem.GetProperty("type").GetString());
        Assert.True(problem.TryGetProperty("traceId", out _));
        Assert.DoesNotContain(".flac", problem.ToString());

        return problem;
    }

    private async Task AssertLockedWithPreviewAsync()
    {
        var problem = await ReadLockedAsync(StreamingFixture.WithAudio);

        AssertSignedUrl(
            problem.GetProperty("previewUrl").GetString(), $"previews/{StreamingFixture.PreviewFileKey}.m4a");
    }

    [Fact]
    public async Task An_active_subscription_returns_the_signed_full_track()
    {
        await _api.SubscribeAsync(TimeSpan.FromDays(1));

        await AssertFullTrackAsync();
    }

    [Fact]
    public async Task A_purchased_track_returns_the_signed_full_track()
    {
        await _api.PurchaseTrackAsync(StreamingFixture.WithAudio);

        await AssertFullTrackAsync();
    }

    [Fact]
    public async Task A_purchased_album_returns_the_signed_full_track()
    {
        await _api.PurchaseAlbumAsync(StreamingFixture.Album);

        await AssertFullTrackAsync();
    }

    [Fact]
    public async Task Without_rights_the_track_is_locked_with_a_signed_preview() =>
        await AssertLockedWithPreviewAsync();

    [Fact]
    public async Task An_expired_subscription_leaves_the_track_locked()
    {
        await _api.SubscribeAsync(TimeSpan.Zero);

        await AssertLockedWithPreviewAsync();
    }

    [Fact]
    public async Task Buying_another_track_leaves_the_track_locked()
    {
        await _api.PurchaseTrackAsync(StreamingFixture.WithoutAudio);

        await AssertLockedWithPreviewAsync();
    }

    [Fact]
    public async Task Another_accounts_purchase_leaves_the_track_locked()
    {
        await _api.PurchaseTrackAsync(StreamingFixture.WithAudio, await _api.AddOtherAccountAsync());

        await AssertLockedWithPreviewAsync();
    }

    [Fact]
    public async Task A_locked_track_without_preview_omits_the_preview_url()
    {
        var problem = await ReadLockedAsync(StreamingFixture.WithoutAudio);

        Assert.False(problem.TryGetProperty("previewUrl", out _));
    }

    [Fact]
    public async Task A_deleted_account_is_unauthorized()
    {
        await using var api = await _fixture.StartApiAsync();
        await api.ExecuteAsync("""DELETE FROM identity."RefreshToken"; DELETE FROM identity."User";""");

        using var response = await api.Client.GetAsync(StreamRoute(StreamingFixture.WithAudio));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task The_response_is_not_cacheable()
    {
        await _api.SubscribeAsync(TimeSpan.FromDays(1));

        using var response = await _api.Client.GetAsync($"/v1/tracks/{StreamingFixture.WithAudio}/stream");

        Assert.Contains("no-store", response.Headers.CacheControl?.ToString());
    }

    [Fact]
    public async Task Signed_urls_are_never_logged()
    {
        var preview = (await ReadLockedAsync(StreamingFixture.WithAudio)).GetProperty("previewUrl").GetString()!;
        await _api.SubscribeAsync(TimeSpan.FromDays(1));
        using var response = await _api.Client.GetAsync(StreamRoute(StreamingFixture.WithAudio));
        var full = (await ReadAsync(response, HttpStatusCode.OK)).GetProperty("url").GetString()!;

        Assert.DoesNotContain(
            _api.Logs.Lines, line => line.Contains(full, StringComparison.Ordinal)
                || line.Contains(preview, StringComparison.Ordinal)
                || line.Contains("sig=", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("d0000000-0000-4000-8000-000000000002", "audio-not-available")]
    [InlineData("d0000000-0000-4000-8000-000000000004", "audio-not-available")] // Solo hay vista previa.
    [InlineData("d0000000-0000-4000-8000-000000000003", "track-not-found")]      // Pendiente, aunque tenga archivo.
    [InlineData("d0000000-0000-4000-8000-0000000000ff", "track-not-found")]
    public async Task A_track_without_playable_audio_is_not_found(string trackCode, string type)
    {
        await _api.SubscribeAsync(TimeSpan.FromDays(1));

        using var response = await _api.Client.GetAsync($"/v1/tracks/{trackCode}/stream");
        var problem = await ReadAsync(response, HttpStatusCode.NotFound);

        Assert.Equal("urn:vibra:problem:" + type, problem.GetProperty("type").GetString());
        Assert.DoesNotContain("sig=", problem.ToString());
    }

    [Fact]
    public async Task A_route_that_is_not_a_guid_is_not_found()
    {
        using var response = await _api.Client.GetAsync("/v1/tracks/no-es-un-guid/stream");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Query_parameters_are_rejected()
    {
        using var response = await _api.Client.GetAsync($"/v1/tracks/{StreamingFixture.WithAudio}/stream?x=1");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Anonymous_requests_are_unauthorized()
    {
        var saved = _api.Client.DefaultRequestHeaders.Authorization;
        _api.Client.DefaultRequestHeaders.Authorization = null;
        try
        {
            using var response = await _api.Client.GetAsync($"/v1/tracks/{StreamingFixture.WithAudio}/stream");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
        finally
        {
            _api.Client.DefaultRequestHeaders.Authorization = saved;
        }
    }
}
