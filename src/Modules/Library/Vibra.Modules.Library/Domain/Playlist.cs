namespace Vibra.Modules.Library.Domain;

/// <summary>Lista de reproducción de un usuario.</summary>
/// <param name="TrackCount">Entradas de la lista; una pista repetida cuenta cada vez.</param>
internal sealed record Playlist(Guid PlaylistCode, string Name, int TrackCount);
