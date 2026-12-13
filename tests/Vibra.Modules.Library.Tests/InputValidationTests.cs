using System.Net;
using System.Text;
using Vibra.Migrations.Tests;
using Vibra.Modules.Testing;
using static Vibra.Modules.Library.Tests.LibraryRequests;
using static Vibra.Modules.Testing.PersonalApi;

namespace Vibra.Modules.Library.Tests;

public sealed class InputValidationTests : IClassFixture<PostgresFixture>
{
    private readonly PostgresFixture _postgres;

    public InputValidationTests(PostgresFixture postgres)
    {
        _postgres = postgres;
    }

    [Theory]
    [InlineData("""{}""", "name")]
    [InlineData("""{"name":null}""", "name")]
    [InlineData("""{"name":"   "}""", "name")]
    [InlineData("""{"name":"a\nb"}""", "name")]
    [InlineData("""{"name":"a‮b"}""", "name")]
    [InlineData("""{"name":"​"}""", "name")]
    [InlineData("""{"name":"Lista","extra":1}""", "extra")]
    public async Task Invalid_names_are_rejected(string body, string field)
    {
        await using var api = await PersonalApi.StartAsync(_postgres);
        var playlist = await api.CreatePlaylistAsync();

        await AssertRejectedAsync(api.Client.PostAsync(Playlists, Json(body)), field);
        await AssertRejectedAsync(api.Client.PutAsync($"{Playlists}/{playlist}", Json(body)), field);
    }

    [Fact]
    public async Task The_name_length_is_checked_after_trimming()
    {
        await using var api = await PersonalApi.StartAsync(_postgres);

        await api.CreatePlaylistAsync($"  {new string('a', 100)}  ");
        await api.CreatePlaylistAsync("Música 🎧 日本");
        await AssertRejectedAsync(
            api.Client.PostAsync(Playlists, Json($$"""{"name":"{{new string('a', 101)}}"}""")), "name");
    }

    [Theory]
    [InlineData("""{}""")]
    [InlineData("""{"trackId":null}""")]
    [InlineData("""{"trackId":"00000000-0000-0000-0000-000000000000"}""")]
    [InlineData("""{"trackId":"abc"}""")]
    public async Task Invalid_track_ids_are_rejected(string body)
    {
        await using var api = await PersonalApi.StartAsync(_postgres);
        var playlist = await api.CreatePlaylistAsync();

        await AssertRejectedAsync(api.Client.PostAsync($"{Playlists}/{playlist}/tracks", Json(body)), "trackId");
    }

    [Theory]
    [InlineData("""{}""")]
    [InlineData("""{"position":null}""")]
    [InlineData("""{"position":-1}""")]
    [InlineData("""{"position":"1"}""")]
    public async Task Invalid_positions_are_rejected(string body)
    {
        await using var api = await PersonalApi.StartAsync(_postgres);
        var playlist = await api.CreatePlaylistAsync();
        var entry = await api.AddTrackAsync(playlist, First);

        await AssertRejectedAsync(
            api.Client.PutAsync($"{Playlists}/{playlist}/tracks/{entry}", Json(body)), "position");
    }

    [Theory]
    [InlineData("/v1/me/playlists?limit=0", "limit")]
    [InlineData("/v1/me/playlists?limit=51", "limit")]
    [InlineData("/v1/me/playlists?limit=1&limit=2", "limit")]
    [InlineData("/v1/me/playlists?sort=name", "sort")]
    [InlineData("/v1/me/likes?cursor=abc", "cursor")]
    public async Task Invalid_query_values_are_rejected(string path, string field)
    {
        await using var api = await PersonalApi.StartAsync(_postgres);

        await AssertRejectedAsync(api.Client.GetAsync(path), field);
    }

    [Fact]
    public async Task Detail_routes_take_no_query_and_require_a_uuid()
    {
        await using var api = await PersonalApi.StartAsync(_postgres);
        var playlist = await api.CreatePlaylistAsync();

        await AssertRejectedAsync(api.Client.GetAsync($"{Playlists}/{playlist}?x=1"), "x");
        await AssertStatusAsync(api.Client.GetAsync($"{Playlists}/abc"), HttpStatusCode.NotFound);
        await AssertStatusAsync(api.Client.PutAsync($"{Likes}/abc", null), HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("")]
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    public async Task The_database_also_limits_the_name(string name)
    {
        await using var api = await PersonalApi.StartAsync(_postgres);

        var exception = await Assert.ThrowsAsync<Npgsql.PostgresException>(() => api.ExecuteAsync(
            """
            INSERT INTO library."Playlist" ("UserId", "Name") SELECT "UserId", @Name FROM identity."User"
            """,
            new { Name = name }));

        Assert.Equal("ck_playlist_name", exception.ConstraintName);
    }

    private static StringContent Json(string body) => new(body, Encoding.UTF8, "application/json");

    private static async Task AssertRejectedAsync(Task<HttpResponseMessage> request, string field)
    {
        using var response = await request;
        var problem = await ReadAsync(response, HttpStatusCode.BadRequest);

        Assert.True(problem.GetProperty("errors").TryGetProperty(field, out _), problem.ToString());
    }
}
