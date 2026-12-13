namespace Vibra.Modules.Library.Application.Errors;

/// <summary>Errores de los repositorios; cada operación tiene el suyo.</summary>
internal closed record RepositoryError;

/// <summary>El cursor no corresponde a ningún elemento de la lista del usuario.</summary>
internal sealed record UnknownCursor() : RepositoryError;

/// <summary>El usuario no tiene esa lista.</summary>
internal sealed record PlaylistMissing() : RepositoryError;

/// <summary>La lista no tiene esa entrada.</summary>
internal sealed record EntryMissing() : RepositoryError;

/// <summary>La lista ya tiene el máximo de entradas.</summary>
internal sealed record PlaylistIsFull() : RepositoryError;

/// <summary>Fallo inesperado de la base de datos.</summary>
internal closed record RepositoryFailure(Exception Cause) : RepositoryError;

internal sealed record ListPlaylistsFailed(Exception Exception) : RepositoryFailure(Exception);

internal sealed record FindPlaylistFailed(Exception Exception) : RepositoryFailure(Exception);

internal sealed record CreatePlaylistFailed(Exception Exception) : RepositoryFailure(Exception);

internal sealed record RenamePlaylistFailed(Exception Exception) : RepositoryFailure(Exception);

internal sealed record DeletePlaylistFailed(Exception Exception) : RepositoryFailure(Exception);

internal sealed record ListPlaylistTracksFailed(Exception Exception) : RepositoryFailure(Exception);

internal sealed record AddPlaylistTrackFailed(Exception Exception) : RepositoryFailure(Exception);

internal sealed record MovePlaylistTrackFailed(Exception Exception) : RepositoryFailure(Exception);

internal sealed record RemovePlaylistTrackFailed(Exception Exception) : RepositoryFailure(Exception);

internal sealed record ListLikesFailed(Exception Exception) : RepositoryFailure(Exception);

internal sealed record AddLikeFailed(Exception Exception) : RepositoryFailure(Exception);

internal sealed record RemoveLikeFailed(Exception Exception) : RepositoryFailure(Exception);
