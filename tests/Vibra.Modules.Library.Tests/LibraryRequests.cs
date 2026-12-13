using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Vibra.Migrations.Tests;
using Vibra.Modules.Testing;

namespace Vibra.Modules.Library.Tests;

/// <summary>Atajos para las peticiones que repiten las pruebas.</summary>
internal static class LibraryRequests
{
    public const string Playlists = "/v1/me/playlists";
    public const string Likes = "/v1/me/likes";

    public static async Task<Guid> CreatePlaylistAsync(this PersonalApi api, string name = "Lista")
    {
        using var response = await api.Client.PostAsJsonAsync(Playlists, new { name });
        var json = await PersonalApi.ReadAsync(response, HttpStatusCode.Created);

        return json.GetProperty("id").GetGuid();
    }

    public static async Task<Guid> AddTrackAsync(this PersonalApi api, Guid playlist, Guid trackId)
    {
        using var response = await api.Client.PostAsJsonAsync($"{Playlists}/{playlist}/tracks", new { trackId });
        var json = await PersonalApi.ReadAsync(response, HttpStatusCode.Created);

        return json.GetProperty("id").GetGuid();
    }

    public static async Task<List<(Guid Entry, Guid Track)>> EntriesAsync(this PersonalApi api, Guid playlist)
    {
        var items = await api.WalkAsync($"{Playlists}/{playlist}/tracks", 2);

        return [.. items.Select(item => (item.GetProperty("id").GetGuid(), TrackId(item.GetProperty("track"))))];
    }

    public static Guid TrackId(JsonElement track) => track.GetProperty("id").GetGuid();
}
