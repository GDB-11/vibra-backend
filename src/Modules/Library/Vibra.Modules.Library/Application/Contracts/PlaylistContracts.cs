using Vibra.Modules.Catalog.Application.Contracts;

namespace Vibra.Modules.Library.Application.Contracts;

/// <summary>Lista de reproducción del usuario.</summary>
/// <param name="Id">Código público de la lista.</param>
/// <param name="Name">Nombre que le puso el usuario.</param>
/// <param name="TrackCount">Número de entradas; una pista repetida cuenta cada vez.</param>
public sealed record PlaylistResponse(Guid Id, string Name, int TrackCount);

/// <summary>Entrada de una lista.</summary>
/// <param name="Id">Código público de la entrada; distinto en cada repetición de una pista.</param>
/// <param name="Track">La pista.</param>
public sealed record PlaylistEntryResponse(Guid Id, TrackResponse Track);

/// <summary>Datos de una lista nueva.</summary>
public sealed record CreatePlaylistRequest(string Name);

/// <summary>Nombre nuevo de una lista.</summary>
public sealed record RenamePlaylistRequest(string Name);

/// <summary>Pista que se añade al final de una lista.</summary>
public sealed record AddPlaylistTrackRequest(Guid? TrackId);

/// <summary>Destino de una entrada.</summary>
/// <param name="Position">Posición desde 0. Más allá del final deja la entrada la última.</param>
public sealed record MovePlaylistTrackRequest(int? Position);
