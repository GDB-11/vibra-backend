using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Vibra.Migrations.Tests;
using static Vibra.Modules.Billing.Tests.EntitlementData;

namespace Vibra.Modules.Billing.Tests;

/// <summary>
/// <c>isLocked</c> en las lecturas del catálogo (decisión 009): misma regla que la reproducción,
/// calculada para el usuario autenticado.
/// </summary>
public sealed class CatalogLockTests : IClassFixture<PostgresFixture>
{
    private static readonly Guid Band = new("a0000000-0000-4000-8000-000000000001");

    private readonly PostgresFixture _postgres;

    public CatalogLockTests(PostgresFixture postgres)
    {
        _postgres = postgres;
    }

    [Fact]
    public async Task Non_subscriber_sees_everything_locked()
    {
        var (api, _) = await StartAsync();
        await using var disposable = api;

        await AssertEveryReadAsync(api.Client, locked: true);
    }

    [Fact]
    public async Task Subscriber_sees_everything_unlocked()
    {
        var (api, data) = await StartAsync();
        await using var _ = api;
        await data.AddSubscriptionAsync(TimeSpan.FromDays(10));

        await AssertEveryReadAsync(api.Client, locked: false);
    }

    [Fact]
    public async Task Purchased_track_unlocks_only_that_track_and_not_its_album()
    {
        var (api, data) = await StartAsync();
        await using var _ = api;
        await data.PurchaseTrackAsync(FirstTrack);

        var tracks = await LocksAsync(api.Client, "/v1/tracks");
        var albums = await LocksAsync(api.Client, "/v1/albums");

        Assert.False(tracks[FirstTrack]);
        Assert.True(tracks[SecondTrack]);
        Assert.True(tracks[OtherAlbumTrack]);
        // Comprar una pista suelta no desbloquea el álbum.
        Assert.True(albums[FirstAlbum]);
        Assert.True(albums[SecondAlbum]);
    }

    [Fact]
    public async Task Purchased_album_unlocks_the_album_and_all_its_tracks()
    {
        var (api, data) = await StartAsync();
        await using var _ = api;
        await data.PurchaseAlbumAsync(FirstAlbum);

        var albums = await LocksAsync(api.Client, "/v1/albums");
        var tracks = await LocksAsync(api.Client, "/v1/tracks");
        var albumTracks = await LocksAsync(api.Client, $"/v1/albums/{FirstAlbum}/tracks");
        var otherAlbumTracks = await LocksAsync(api.Client, $"/v1/albums/{SecondAlbum}/tracks");
        var artistAlbums = await LocksAsync(api.Client, $"/v1/artists/{Band}/albums");
        var newReleases = await LocksAsync(api.Client, "/v1/albums/new-releases");

        Assert.False(albums[FirstAlbum]);
        Assert.True(albums[SecondAlbum]);
        Assert.False(tracks[FirstTrack]);
        Assert.False(tracks[SecondTrack]);
        Assert.True(tracks[OtherAlbumTrack]);
        Assert.All(albumTracks.Values, locked => Assert.False(locked));
        Assert.All(otherAlbumTracks.Values, locked => Assert.True(locked));
        Assert.False(artistAlbums[FirstAlbum]);
        Assert.True(artistAlbums[SecondAlbum]);
        Assert.False(newReleases[FirstAlbum]);
        Assert.True(newReleases[SecondAlbum]);
        // Un álbum que gana pistas después las incluye (decisión 009).
        await data.AddTrackAsync(new Guid("d0000000-0000-4000-8000-000000000009"), FirstAlbum, 3);
        Assert.All((await LocksAsync(api.Client, $"/v1/albums/{FirstAlbum}/tracks")).Values, locked => Assert.False(locked));
    }

    [Fact]
    public async Task Expired_subscription_locks_again_but_purchases_are_kept()
    {
        var (api, data) = await StartAsync();
        await using var _ = api;
        await data.AddSubscriptionAsync(TimeSpan.FromDays(-1));
        await data.PurchaseTrackAsync(SecondTrack);

        var tracks = await LocksAsync(api.Client, "/v1/tracks");
        var albums = await LocksAsync(api.Client, "/v1/albums");

        Assert.True(tracks[FirstTrack]);
        Assert.False(tracks[SecondTrack]);
        Assert.True(albums[FirstAlbum]);
    }

    [Fact]
    public async Task Two_users_get_different_results_for_the_same_request()
    {
        var (api, data) = await StartAsync();
        await using var _ = api;
        await data.PurchaseAlbumAsync(FirstAlbum);
        using var other = await SignInOtherAsync(api);

        var mine = await LocksAsync(api.Client, "/v1/tracks");
        var theirs = await LocksAsync(other, "/v1/tracks");

        Assert.False(mine[FirstTrack]);
        Assert.True(theirs[FirstTrack]);
        Assert.NotEqual(mine, theirs);
    }

    [Fact]
    public async Task Etag_is_per_user_so_a_304_never_shows_another_users_locks()
    {
        var (api, data) = await StartAsync();
        await using var _ = api;
        await data.PurchaseAlbumAsync(FirstAlbum);
        using var other = await SignInOtherAsync(api);

        using var mine = await api.Client.GetAsync("/v1/tracks");
        var myEtag = mine.Headers.ETag;
        Assert.NotNull(myEtag);

        using var otherPlain = await other.GetAsync("/v1/tracks");
        using var otherWithMyEtag = await SendWithEtagAsync(other, "/v1/tracks", myEtag);
        using var meAgain = await SendWithEtagAsync(api.Client, "/v1/tracks", myEtag);

        Assert.NotEqual(myEtag, otherPlain.Headers.ETag);
        // El ETag de otra persona no vale: respuesta completa con sus propios candados.
        Assert.Equal(HttpStatusCode.OK, otherWithMyEtag.StatusCode);
        Assert.True(Locks(await otherWithMyEtag.Content.ReadFromJsonAsync<JsonElement>())[FirstTrack]);
        Assert.Equal(HttpStatusCode.NotModified, meAgain.StatusCode);
        Assert.Contains("private", mine.Headers.CacheControl!.ToString());
    }

    [Fact]
    public async Task Etag_changes_when_the_user_buys_something()
    {
        var (api, data) = await StartAsync();
        await using var _ = api;

        using var before = await api.Client.GetAsync("/v1/tracks");
        await data.PurchaseTrackAsync(FirstTrack);
        using var after = await SendWithEtagAsync(api.Client, "/v1/tracks", before.Headers.ETag);

        // No debe ser un 304 con el candado viejo.
        Assert.Equal(HttpStatusCode.OK, after.StatusCode);
        Assert.False(Locks(await after.Content.ReadFromJsonAsync<JsonElement>())[FirstTrack]);
    }

    [Fact]
    public async Task Lock_flag_always_agrees_with_the_stream_endpoint()
    {
        var (api, data) = await StartAsync();
        await using var _ = api;
        await api.ExecuteAsync(
            """
            INSERT INTO streaming."AudioFile"
                ("TrackId", "Kind", "FileKey", "SizeBytes", "DurationMs", "SampleRateHz", "BitDepth", "Channels")
            SELECT "TrackId", 'Full', gen_random_uuid(), 1000, 200000, 44100, 16, 2 FROM catalog."Track"
            """);

        await AssertAgreesWithStreamAsync(api.Client, "sin derechos");

        await data.PurchaseTrackAsync(FirstTrack);
        await AssertAgreesWithStreamAsync(api.Client, "pista comprada");

        await data.PurchaseAlbumAsync(SecondAlbum);
        await AssertAgreesWithStreamAsync(api.Client, "álbum comprado");

        await data.AddSubscriptionAsync(TimeSpan.FromDays(10));
        await AssertAgreesWithStreamAsync(api.Client, "suscripción activa");
    }

    [Fact]
    public async Task Deleted_account_is_401()
    {
        var (api, _) = await StartAsync();
        await using var disposable = api;
        await api.ExecuteAsync("""DELETE FROM identity."RefreshToken"; DELETE FROM identity."User";""");

        foreach (var route in new[] { "/v1/tracks", "/v1/albums", $"/v1/tracks/{FirstTrack}" })
        {
            using var response = await api.Client.GetAsync(route);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
    }

    [Fact]
    public async Task Without_a_session_it_is_401()
    {
        var (api, _) = await StartAsync();
        await using var disposable = api;
        using var anonymous = api.CreateAnonymousClient();

        using var response = await anonymous.GetAsync("/v1/albums");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // El catálogo y las cuentas se siembran siempre; cada prueba añade solo sus derechos.
    private async Task<(BillingApi Api, EntitlementData Data)> StartAsync()
    {
        var api = await BillingApi.StartAsync(_postgres);

        return (api, await EntitlementData.SeedAsync(api));
    }

    // Sin derechos todo está bloqueado; con suscripción, nada.
    private static async Task AssertEveryReadAsync(HttpClient client, bool locked)
    {
        Assert.All((await LocksAsync(client, "/v1/tracks")).Values, value => Assert.Equal(locked, value));
        Assert.All((await LocksAsync(client, "/v1/albums")).Values, value => Assert.Equal(locked, value));
        Assert.All((await LocksAsync(client, $"/v1/artists/{Band}/albums")).Values, value => Assert.Equal(locked, value));
        Assert.All((await LocksAsync(client, $"/v1/albums/{FirstAlbum}/tracks")).Values, value => Assert.Equal(locked, value));

        var track = await client.GetFromJsonAsync<JsonElement>($"/v1/tracks/{FirstTrack}");
        Assert.Equal(locked, track.GetProperty("isLocked").GetBoolean());

        var album = await client.GetFromJsonAsync<JsonElement>($"/v1/albums/{FirstAlbum}");
        Assert.Equal(locked, album.GetProperty("isLocked").GetBoolean());
    }

    private static async Task AssertAgreesWithStreamAsync(HttpClient client, string situation)
    {
        var locks = await LocksAsync(client, "/v1/tracks");
        Assert.Equal(3, locks.Count);

        foreach (var (code, locked) in locks)
        {
            using var stream = await client.GetAsync($"/v1/tracks/{code}/stream");
            var expected = locked ? HttpStatusCode.Forbidden : HttpStatusCode.OK;

            Assert.True(expected == stream.StatusCode, $"{situation}: pista {code} isLocked={locked} pero el stream dio {stream.StatusCode}.");

            var detail = await client.GetFromJsonAsync<JsonElement>($"/v1/tracks/{code}");
            Assert.Equal(locked, detail.GetProperty("isLocked").GetBoolean());
        }
    }

    private static async Task<Dictionary<Guid, bool>> LocksAsync(HttpClient client, string route) =>
        Locks(await client.GetFromJsonAsync<JsonElement>(route));

    private static Dictionary<Guid, bool> Locks(JsonElement page) =>
        page.GetProperty("items").EnumerateArray().ToDictionary(
            item => item.GetProperty("id").GetGuid(), item => item.GetProperty("isLocked").GetBoolean());

    private static async Task<HttpResponseMessage> SendWithEtagAsync(
        HttpClient client, string route, EntityTagHeaderValue? etag)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, route);
        request.Headers.IfNoneMatch.Add(etag!);

        return await client.SendAsync(request);
    }

    // Segunda cuenta real (con sesión), distinta de la que ya crea BillingApi.
    private static async Task<HttpClient> SignInOtherAsync(BillingApi api)
    {
        var client = api.CreateAnonymousClient();
        using var response = await client.PostAsJsonAsync("/v1/auth/register", new
        {
            email = $"otra-{Guid.NewGuid():N}@example.com",
            password = "Correcta-123",
            displayName = "Otra",
        });
        response.EnsureSuccessStatusCode();
        var tokens = await response.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokens.GetProperty("accessToken").GetString());

        return client;
    }
}
