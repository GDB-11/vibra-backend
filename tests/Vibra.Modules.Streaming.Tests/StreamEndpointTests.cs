using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Web;

namespace Vibra.Modules.Streaming.Tests;

public sealed class StreamEndpointTests : IClassFixture<StreamingFixture>
{
    private readonly StreamingApi _api;

    public StreamEndpointTests(StreamingFixture fixture)
    {
        _api = fixture.Api;
    }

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

    [Fact]
    public async Task A_ready_track_with_audio_returns_a_signed_cdn_url()
    {
        using var response = await _api.Client.GetAsync($"/v1/tracks/{StreamingFixture.WithAudio}/stream");
        var json = await ReadAsync(response, HttpStatusCode.OK);

        var url = new Uri(json.GetProperty("url").GetString()!);
        var path = $"tracks/{StreamingFixture.FullFileKey}.flac";
        var expiresAt = _api.Clock.GetUtcNow().Add(StreamingApi.Lifetime);
        var query = HttpUtility.ParseQueryString(url.Query);

        Assert.Equal(StreamingApi.CdnBaseUrl, url.GetLeftPart(UriPartial.Authority));
        Assert.Equal("/" + path, url.AbsolutePath);
        Assert.Equal(expiresAt, json.GetProperty("expiresAt").GetDateTimeOffset());
        Assert.Equal(expiresAt.ToUnixTimeSeconds().ToString(), query["exp"]);
        Assert.Equal(Sign(path, expiresAt.ToUnixTimeSeconds()), query["sig"]);
        Assert.Equal(["url", "expiresAt"], json.EnumerateObject().Select(property => property.Name));
    }

    [Fact]
    public async Task The_response_is_not_cacheable()
    {
        using var response = await _api.Client.GetAsync($"/v1/tracks/{StreamingFixture.WithAudio}/stream");

        Assert.Contains("no-store", response.Headers.CacheControl?.ToString());
    }

    [Fact]
    public async Task Signed_urls_are_never_logged()
    {
        using var response = await _api.Client.GetAsync($"/v1/tracks/{StreamingFixture.WithAudio}/stream");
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
    public async Task A_track_without_playable_audio_is_not_found(string trackCode, string type)
    {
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
