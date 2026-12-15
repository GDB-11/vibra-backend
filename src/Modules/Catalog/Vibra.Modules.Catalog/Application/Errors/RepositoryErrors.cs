namespace Vibra.Modules.Catalog.Application.Errors;

/// <summary>Errores de los repositorios; cada operación tiene el suyo.</summary>
internal closed record RepositoryError(Exception? Cause);

/// <summary>El elemento del cursor no existe en la lista pedida.</summary>
internal sealed record UnknownCursor() : RepositoryError((Exception?)null);

internal sealed record ListArtistsFailed(Exception Exception) : RepositoryError(Exception);

internal sealed record ListFeaturedArtistsFailed(Exception Exception) : RepositoryError(Exception);

internal sealed record FindArtistFailed(Exception Exception) : RepositoryError(Exception);

internal sealed record ListAlbumsFailed(Exception Exception) : RepositoryError(Exception);

internal sealed record ListNewReleasesFailed(Exception Exception) : RepositoryError(Exception);

internal sealed record ListArtistAlbumsFailed(Exception Exception) : RepositoryError(Exception);

internal sealed record FindAlbumFailed(Exception Exception) : RepositoryError(Exception);

internal sealed record ListTracksFailed(Exception Exception) : RepositoryError(Exception);

internal sealed record ListAlbumTracksFailed(Exception Exception) : RepositoryError(Exception);

internal sealed record FindTrackFailed(Exception Exception) : RepositoryError(Exception);

internal sealed record ListTracksByCodeFailed(Exception Exception) : RepositoryError(Exception);

internal sealed record FindReadyTrackIdFailed(Exception Exception) : RepositoryError(Exception);

internal sealed record FindTrackIdFailed(Exception Exception) : RepositoryError(Exception);

internal sealed record FindTrackAlbumIdFailed(Exception Exception) : RepositoryError(Exception);

internal sealed record PublishTrackFailed(Exception Exception) : RepositoryError(Exception);

internal sealed record FindTrackCodesFailed(Exception Exception) : RepositoryError(Exception);

internal sealed record FindAlbumCodesFailed(Exception Exception) : RepositoryError(Exception);

internal sealed record MapTrackCodesFailed(Exception Exception) : RepositoryError(Exception);

internal sealed record MapAlbumCodesFailed(Exception Exception) : RepositoryError(Exception);

internal sealed record FindProductFailed(Exception Exception) : RepositoryError(Exception);

internal sealed record SearchArtistsFailed(Exception Exception) : RepositoryError(Exception);

internal sealed record SearchAlbumsFailed(Exception Exception) : RepositoryError(Exception);

internal sealed record SearchTracksFailed(Exception Exception) : RepositoryError(Exception);
