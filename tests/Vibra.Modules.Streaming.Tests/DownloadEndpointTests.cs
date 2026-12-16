using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Web;

namespace Vibra.Modules.Streaming.Tests;

public sealed class DownloadEndpointTests : IClassFixture<StreamingFixture>, IAsyncLifetime
{
    private readonly StreamingFixture _fixture;
    private readonly StreamingApi _api;

    public DownloadEndpointTests(StreamingFixture fixture)
    {
        _fixture = fixture;
        _api = fixture.Api;
    }

    // La base es común a la clase: cada prueba empieza sin derechos.
    public Task InitializeAsync() => _api.ClearAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private static string Route(Guid trackCode) => $"/v1/tracks/{trackCode}/download";

    private static async Task<JsonElement> ReadAsync(HttpResponseMessage response, HttpStatusCode status)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(status == response.StatusCode, $"{response.StatusCode}: {body}");

        return JsonDocument.Parse(body).RootElement.Clone();
    }

    private async Task<JsonElement> ReadGrantedAsync()
    {
        using var response = await _api.Client.GetAsync(Route(StreamingFixture.WithAudio));
        var json = await ReadAsync(response, HttpStatusCode.OK);

        var path = $"tracks/{StreamingFixture.FullFileKey}.flac";
        var expiry = _api.Clock.GetUtcNow().Add(StreamingApi.Lifetime).ToUnixTimeSeconds();
        var hash = HMACSHA256.HashData(
            Encoding.UTF8.GetBytes(StreamingApi.SigningKey), Encoding.UTF8.GetBytes($"{path}\n{expiry}"));
        var signature = Convert.ToBase64String(hash).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        var url = new Uri(json.GetProperty("url").GetString()!);
        var query = HttpUtility.ParseQueryString(url.Query);
        Assert.Equal(StreamingApi.CdnBaseUrl, url.GetLeftPart(UriPartial.Authority));
        Assert.Equal("/" + path, url.AbsolutePath);
        Assert.Equal(expiry.ToString(), query["exp"]);
        Assert.Equal(signature, query["sig"]);
        Assert.Equal(
            _api.Clock.GetUtcNow().Add(StreamingApi.Lifetime), json.GetProperty("expiresAt").GetDateTimeOffset());

        return json.GetProperty("availableUntil");
    }

    private async Task AssertLockedAsync()
    {
        using var response = await _api.Client.GetAsync(Route(StreamingFixture.WithAudio));
        var problem = await ReadAsync(response, HttpStatusCode.Forbidden);

        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("no-store", response.Headers.CacheControl?.ToString());
        Assert.Equal("urn:vibra:problem:download-locked", problem.GetProperty("type").GetString());
        Assert.True(problem.TryGetProperty("traceId", out _));
        Assert.False(problem.TryGetProperty("previewUrl", out _));
        Assert.DoesNotContain("sig=", problem.ToString());
        Assert.DoesNotContain(".flac", problem.ToString());
    }

    [Fact]
    public async Task An_active_subscription_is_available_until_the_period_ends()
    {
        await _api.SubscribeAsync(TimeSpan.FromDays(1));

        var availableUntil = await ReadGrantedAsync();

        Assert.Equal(_api.Clock.GetUtcNow().AddDays(1), availableUntil.GetDateTimeOffset());
        Assert.Equal(TimeSpan.Zero, availableUntil.GetDateTimeOffset().Offset);
    }

    [Fact]
    public async Task A_purchased_track_has_no_limit()
    {
        await _api.PurchaseTrackAsync(StreamingFixture.WithAudio);

        Assert.Equal(JsonValueKind.Null, (await ReadGrantedAsync()).ValueKind);
    }

    [Fact]
    public async Task A_purchased_album_has_no_limit()
    {
        await _api.PurchaseAlbumAsync(StreamingFixture.Album);

        Assert.Equal(JsonValueKind.Null, (await ReadGrantedAsync()).ValueKind);
    }

    [Fact]
    public async Task A_purchase_wins_over_the_subscription()
    {
        await _api.SubscribeAsync(TimeSpan.FromDays(1));
        await _api.PurchaseTrackAsync(StreamingFixture.WithAudio);

        Assert.Equal(JsonValueKind.Null, (await ReadGrantedAsync()).ValueKind);
    }

    [Fact]
    public async Task Without_rights_the_download_is_locked() => await AssertLockedAsync();

    [Fact]
    public async Task A_subscription_that_ends_right_now_is_locked()
    {
        await _api.SubscribeAsync(TimeSpan.Zero);

        await AssertLockedAsync();
    }

    [Fact]
    public async Task Buying_another_track_leaves_the_download_locked()
    {
        await _api.PurchaseTrackAsync(StreamingFixture.WithoutAudio);

        await AssertLockedAsync();
    }

    [Fact]
    public async Task Another_accounts_purchase_leaves_the_download_locked()
    {
        await _api.PurchaseTrackAsync(StreamingFixture.WithAudio, await _api.AddOtherAccountAsync());

        await AssertLockedAsync();
    }

    [Fact]
    public async Task A_deleted_account_is_unauthorized()
    {
        await using var api = await _fixture.StartApiAsync();
        await api.ExecuteAsync("""DELETE FROM identity."RefreshToken"; DELETE FROM identity."User";""");

        using var response = await api.Client.GetAsync(Route(StreamingFixture.WithAudio));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task The_response_is_not_cacheable()
    {
        await _api.SubscribeAsync(TimeSpan.FromDays(1));

        using var response = await _api.Client.GetAsync(Route(StreamingFixture.WithAudio));

        Assert.Contains("no-store", response.Headers.CacheControl?.ToString());
    }

    [Fact]
    public async Task Signed_urls_are_never_logged()
    {
        await _api.SubscribeAsync(TimeSpan.FromDays(1));
        using var response = await _api.Client.GetAsync(Route(StreamingFixture.WithAudio));
        var url = (await ReadAsync(response, HttpStatusCode.OK)).GetProperty("url").GetString()!;

        Assert.DoesNotContain(
            _api.Logs.Lines, line => line.Contains(url, StringComparison.Ordinal)
                || line.Contains("sig=", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("d0000000-0000-4000-8000-000000000002", "audio-not-available")]
    [InlineData("d0000000-0000-4000-8000-000000000004", "audio-not-available")] // Solo hay vista previa.
    [InlineData("d0000000-0000-4000-8000-000000000003", "track-not-found")]      // Pendiente, aunque tenga archivo.
    [InlineData("d0000000-0000-4000-8000-0000000000ff", "track-not-found")]
    public async Task A_track_without_downloadable_audio_is_not_found(string trackCode, string type)
    {
        await _api.SubscribeAsync(TimeSpan.FromDays(1));

        using var response = await _api.Client.GetAsync($"/v1/tracks/{trackCode}/download");
        var problem = await ReadAsync(response, HttpStatusCode.NotFound);

        Assert.Equal("urn:vibra:problem:" + type, problem.GetProperty("type").GetString());
    }

    [Fact]
    public async Task A_route_that_is_not_a_guid_is_not_found()
    {
        using var response = await _api.Client.GetAsync("/v1/tracks/no-es-un-guid/download");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Query_parameters_are_rejected()
    {
        using var response = await _api.Client.GetAsync(Route(StreamingFixture.WithAudio) + "?x=1");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Anonymous_requests_are_unauthorized()
    {
        var saved = _api.Client.DefaultRequestHeaders.Authorization;
        _api.Client.DefaultRequestHeaders.Authorization = null;
        try
        {
            using var response = await _api.Client.GetAsync(Route(StreamingFixture.WithAudio));

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
        finally
        {
            _api.Client.DefaultRequestHeaders.Authorization = saved;
        }
    }
}
