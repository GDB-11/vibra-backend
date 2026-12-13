using Vibra.Modules.Library.Domain;

namespace Vibra.Modules.Library.Infrastructure.Repositories;

internal sealed record PlaylistRow(Guid PlaylistCode, string Name, int TrackCount)
{
    public Playlist ToPlaylist() => new(PlaylistCode, Name, TrackCount);
}

internal sealed record PlaylistEntryRow(Guid PlaylistTrackCode, long TrackId)
{
    public PlaylistEntry ToEntry() => new(PlaylistTrackCode, TrackId);
}
