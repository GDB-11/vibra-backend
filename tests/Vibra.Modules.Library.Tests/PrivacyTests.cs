using System.Net;
using System.Net.Http.Json;
using Vibra.Migrations.Tests;
using Vibra.Modules.Testing;
using static Vibra.Modules.Library.Tests.LibraryRequests;
using static Vibra.Modules.Testing.PersonalApi;

namespace Vibra.Modules.Library.Tests;

public sealed class PrivacyTests : IClassFixture<PostgresFixture>
{
    private const string Id = "a0000000-0000-4000-8000-000000000001";

    private readonly PostgresFixture _postgres;

    public PrivacyTests(PostgresFixture postgres)
    {
        _postgres = postgres;
    }

    [Theory]
    [InlineData("GET", "/v1/me/playlists")]
    [InlineData("POST", "/v1/me/playlists")]
    [InlineData("GET", "/v1/me/playlists/" + Id)]
    [InlineData("PUT", "/v1/me/playlists/" + Id)]
    [InlineData("DELETE", "/v1/me/playlists/" + Id)]
    [InlineData("GET", "/v1/me/playlists/" + Id + "/tracks")]
    [InlineData("POST", "/v1/me/playlists/" + Id + "/tracks")]
    [InlineData("PUT", "/v1/me/playlists/" + Id + "/tracks/" + Id)]
    [InlineData("DELETE", "/v1/me/playlists/" + Id + "/tracks/" + Id)]
    [InlineData("GET", "/v1/me/likes")]
    [InlineData("PUT", "/v1/me/likes/" + Id)]
    [InlineData("DELETE", "/v1/me/likes/" + Id)]
    public async Task Every_route_requires_a_session(string method, string path)
    {
        await using var api = await PersonalApi.StartAsync(_postgres);
        using var client = api.CreateAnonymousClient();

        await AssertStatusAsync(
            client.SendAsync(new HttpRequestMessage(new HttpMethod(method), path)), HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Another_user_cannot_read_or_change_a_playlist()
    {
        await using var api = await PersonalApi.StartAsync(_postgres);
        var playlist = await api.CreatePlaylistAsync("Mía");
        var entry = await api.AddTrackAsync(playlist, First);
        using var other = await api.CreateOtherUserAsync();
        var path = $"{Playlists}/{playlist}";

        await AssertStatusAsync(other.GetAsync(path), HttpStatusCode.NotFound);
        await AssertStatusAsync(other.PutAsJsonAsync(path, new { name = "Robada" }), HttpStatusCode.NotFound);
        await AssertStatusAsync(other.DeleteAsync(path), HttpStatusCode.NotFound);
        await AssertStatusAsync(other.GetAsync($"{path}/tracks"), HttpStatusCode.NotFound);
        await AssertStatusAsync(
            other.PostAsJsonAsync($"{path}/tracks", new { trackId = Second }), HttpStatusCode.NotFound);
        await AssertStatusAsync(
            other.PutAsJsonAsync($"{path}/tracks/{entry}", new { position = 0 }), HttpStatusCode.NotFound);
        await AssertStatusAsync(other.DeleteAsync($"{path}/tracks/{entry}"), HttpStatusCode.NotFound);

        Assert.Equal("Mía", (await api.GetJsonAsync(path)).GetProperty("name").GetString());
        Assert.Equal([(entry, First)], await api.EntriesAsync(playlist));
    }

    [Fact]
    public async Task An_entry_cannot_be_reached_through_another_playlist()
    {
        await using var api = await PersonalApi.StartAsync(_postgres);
        var playlist = await api.CreatePlaylistAsync();
        var entry = await api.AddTrackAsync(playlist, First);
        var empty = await api.CreatePlaylistAsync();

        await AssertStatusAsync(
            api.Client.DeleteAsync($"{Playlists}/{empty}/tracks/{entry}"), HttpStatusCode.NotFound);
        await AssertStatusAsync(
            api.Client.PutAsJsonAsync($"{Playlists}/{empty}/tracks/{entry}", new { position = 0 }),
            HttpStatusCode.NotFound);
        Assert.Single(await api.EntriesAsync(playlist));
    }

    [Fact]
    public async Task Each_user_sees_only_their_own_lists_and_cursors()
    {
        await using var api = await PersonalApi.StartAsync(_postgres);
        await api.CreatePlaylistAsync();
        await api.CreatePlaylistAsync();
        await AssertStatusAsync(api.Client.PutAsync($"{Likes}/{First}", null), HttpStatusCode.NoContent);
        await AssertStatusAsync(api.Client.PutAsync($"{Likes}/{Second}", null), HttpStatusCode.NoContent);
        var playlistCursor = (await api.GetJsonAsync($"{Playlists}?limit=1")).GetProperty("nextCursor").GetString();
        var likeCursor = (await api.GetJsonAsync($"{Likes}?limit=1")).GetProperty("nextCursor").GetString();
        using var other = await api.CreateOtherUserAsync();

        foreach (var path in new[] { Playlists, Likes })
        {
            using var response = await other.GetAsync(path);
            Assert.Equal(0, (await ReadAsync(response, HttpStatusCode.OK)).GetProperty("items").GetArrayLength());
        }

        await AssertStatusAsync(other.GetAsync($"{Playlists}?cursor={playlistCursor}"), HttpStatusCode.BadRequest);
        await AssertStatusAsync(other.GetAsync($"{Likes}?cursor={likeCursor}"), HttpStatusCode.BadRequest);
    }
}
