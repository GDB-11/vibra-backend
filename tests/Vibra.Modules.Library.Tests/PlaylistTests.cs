using System.Net;
using System.Net.Http.Json;
using Vibra.Migrations.Tests;
using Vibra.Modules.Testing;
using static Vibra.Modules.Library.Tests.LibraryRequests;
using static Vibra.Modules.Testing.PersonalApi;

namespace Vibra.Modules.Library.Tests;

public sealed class PlaylistTests : IClassFixture<PostgresFixture>
{
    private readonly PostgresFixture _postgres;

    public PlaylistTests(PostgresFixture postgres)
    {
        _postgres = postgres;
    }

    [Fact]
    public async Task A_playlist_is_created_read_renamed_and_deleted()
    {
        await using var api = await PersonalApi.StartAsync(_postgres);

        using var created = await api.Client.PostAsJsonAsync(Playlists, new { name = "  Viaje  " });
        var playlist = await ReadAsync(created, HttpStatusCode.Created);
        var path = $"{Playlists}/{playlist.GetProperty("id").GetGuid()}";

        Assert.EndsWith(path, created.Headers.Location!.ToString());
        Assert.Equal("Viaje", playlist.GetProperty("name").GetString());
        Assert.Equal(0, playlist.GetProperty("trackCount").GetInt32());

        using var renamed = await api.Client.PutAsJsonAsync(path, new { name = "Casa" });
        Assert.Equal("Casa", (await ReadAsync(renamed, HttpStatusCode.OK)).GetProperty("name").GetString());
        Assert.Equal("Casa", (await api.GetJsonAsync(path)).GetProperty("name").GetString());

        await AssertStatusAsync(api.Client.DeleteAsync(path), HttpStatusCode.NoContent);
        await AssertStatusAsync(api.Client.GetAsync(path), HttpStatusCode.NotFound);
        await AssertStatusAsync(api.Client.PutAsJsonAsync(path, new { name = "Otra" }), HttpStatusCode.NotFound);
        await AssertStatusAsync(api.Client.DeleteAsync(path), HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Playlists_are_listed_newest_first_across_pages()
    {
        await using var api = await PersonalApi.StartAsync(_postgres);
        var ids = new List<Guid>();

        for (var index = 0; index < 5; index++)
            ids.Add(await api.CreatePlaylistAsync($"Lista {index}"));

        var listed = await api.WalkAsync(Playlists, 2);

        ids.Reverse();
        Assert.Equal(ids, listed.Select(item => item.GetProperty("id").GetGuid()));
    }

    [Fact]
    public async Task A_track_can_repeat_and_each_copy_is_its_own_entry()
    {
        await using var api = await PersonalApi.StartAsync(_postgres);
        var playlist = await api.CreatePlaylistAsync();

        var first = await api.AddTrackAsync(playlist, First);
        var second = await api.AddTrackAsync(playlist, Second);
        var repeated = await api.AddTrackAsync(playlist, First);

        Assert.NotEqual(first, repeated);
        Assert.Equal([(first, First), (second, Second), (repeated, First)], await api.EntriesAsync(playlist));
        Assert.Equal(3, (await api.GetJsonAsync($"{Playlists}/{playlist}")).GetProperty("trackCount").GetInt32());

        // Quitar una copia conserva la otra.
        await AssertStatusAsync(
            api.Client.DeleteAsync($"{Playlists}/{playlist}/tracks/{first}"), HttpStatusCode.NoContent);
        Assert.Equal([(second, Second), (repeated, First)], await api.EntriesAsync(playlist));
        await AssertStatusAsync(
            api.Client.DeleteAsync($"{Playlists}/{playlist}/tracks/{first}"), HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData(2, 0, new[] { 2, 0, 1 })]
    [InlineData(0, 2, new[] { 1, 2, 0 })]
    [InlineData(0, 1, new[] { 1, 0, 2 })]
    [InlineData(1, 1, new[] { 0, 1, 2 })]
    [InlineData(0, 500, new[] { 1, 2, 0 })]
    public async Task An_entry_moves_to_the_requested_position(int from, int position, int[] expected)
    {
        await using var api = await PersonalApi.StartAsync(_postgres);
        var playlist = await api.CreatePlaylistAsync();
        Guid[] entries =
        [
            await api.AddTrackAsync(playlist, First),
            await api.AddTrackAsync(playlist, Second),
            await api.AddTrackAsync(playlist, Third),
        ];

        await AssertStatusAsync(
            api.Client.PutAsJsonAsync($"{Playlists}/{playlist}/tracks/{entries[from]}", new { position }),
            HttpStatusCode.NoContent);

        Assert.Equal(expected.Select(index => entries[index]), (await api.EntriesAsync(playlist)).Select(e => e.Entry));

        // Lo añadido después queda al final.
        var added = await api.AddTrackAsync(playlist, First);
        Assert.Equal(added, (await api.EntriesAsync(playlist))[^1].Entry);
    }

    [Fact]
    public async Task Concurrent_additions_get_distinct_positions()
    {
        await using var api = await PersonalApi.StartAsync(_postgres);
        var playlist = await api.CreatePlaylistAsync();

        await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => api.AddTrackAsync(playlist, First)));

        Assert.Equal(10, await api.ScalarAsync<int>(
            """SELECT count(DISTINCT "Position")::int FROM library."PlaylistTrack" """));
    }

    [Fact]
    public async Task Deleting_a_playlist_deletes_its_entries()
    {
        await using var api = await PersonalApi.StartAsync(_postgres);
        var playlist = await api.CreatePlaylistAsync();
        await api.AddTrackAsync(playlist, First);

        await AssertStatusAsync(api.Client.DeleteAsync($"{Playlists}/{playlist}"), HttpStatusCode.NoContent);

        Assert.Equal(0, await api.ScalarAsync<int>("""SELECT count(*)::int FROM library."PlaylistTrack" """));
    }

    [Theory]
    [InlineData("d0000000-0000-4000-8000-000000000004")]
    [InlineData("d0000000-0000-4000-8000-0000000000ff")]
    public async Task A_hidden_or_unknown_track_cannot_be_added(string trackId)
    {
        await using var api = await PersonalApi.StartAsync(_postgres);
        var playlist = await api.CreatePlaylistAsync();

        await AssertStatusAsync(
            api.Client.PostAsJsonAsync($"{Playlists}/{playlist}/tracks", new { trackId }),
            HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task A_track_that_stops_being_visible_is_omitted_without_breaking_the_pages()
    {
        await using var api = await PersonalApi.StartAsync(_postgres);
        var playlist = await api.CreatePlaylistAsync();
        var first = await api.AddTrackAsync(playlist, First);
        await api.AddTrackAsync(playlist, Second);
        var third = await api.AddTrackAsync(playlist, Third);

        await api.ExecuteAsync(
            """UPDATE catalog."Track" SET "Status" = 'Failed' WHERE "TrackCode" = @Code""", new { Code = Second });

        // Páginas de dos: la pista oculta es la última de la primera página.
        Assert.Equal([(first, First), (third, Third)], await api.EntriesAsync(playlist));
    }

    [Fact]
    public async Task A_full_playlist_rejects_more_tracks()
    {
        await using var api = await PersonalApi.StartAsync(_postgres);
        var playlist = await api.CreatePlaylistAsync();
        await api.ExecuteAsync(
            """
            INSERT INTO library."PlaylistTrack" ("PlaylistId", "TrackId", "Position")
            SELECT p."PlaylistId", t."TrackId", n
            FROM library."Playlist" p, catalog."Track" t, generate_series(0, 998) n
            WHERE t."TrackCode" = @Code
            """,
            new { Code = First });

        await api.AddTrackAsync(playlist, First);

        await AssertStatusAsync(
            api.Client.PostAsJsonAsync($"{Playlists}/{playlist}/tracks", new { trackId = First }),
            HttpStatusCode.Conflict);
    }
}
