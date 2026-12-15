using BindSharp;
using Vibra.Modules.Catalog.Application.Errors;
using Vibra.Modules.Catalog.Domain;
using Vibra.Shared.Domain;

namespace Vibra.Modules.Catalog.Application.Repositories;

internal interface ITrackRepository
{
    /// <summary>Pistas visibles por título. Devuelve hasta <c>Limit + 1</c>.</summary>
    Task<Result<IReadOnlyList<Track>, RepositoryError>> ListAsync(
        PageRequest page, CancellationToken cancellationToken);

    /// <summary>Pistas de un álbum por disco y número. Devuelve hasta <c>Limit + 1</c>.</summary>
    Task<Result<IReadOnlyList<Track>, RepositoryError>> ListByAlbumAsync(
        Guid albumCode, PageRequest page, CancellationToken cancellationToken);

    /// <summary>Pistas que coinciden con el texto, por relevancia. Devuelve hasta <c>Limit + 1</c>.</summary>
    Task<Result<IReadOnlyList<Track>, RepositoryError>> SearchAsync(
        string query, PageRequest page, CancellationToken cancellationToken);

    /// <summary>Las pistas visibles con esos códigos, en cualquier orden. Omite las demás.</summary>
    Task<Result<IReadOnlyList<Track>, RepositoryError>> ListByCodesAsync(
        IReadOnlyCollection<Guid> trackCodes, CancellationToken cancellationToken);

    Task<Result<Track?, RepositoryError>> FindAsync(Guid trackCode, CancellationToken cancellationToken);

    /// <summary>Identificador interno de una pista visible, o <c>null</c> si no existe o no está lista.</summary>
    Task<Result<long?, RepositoryError>> FindReadyTrackIdAsync(Guid trackCode, CancellationToken cancellationToken);

    /// <summary>Identificador interno de una pista en cualquier estado, o <c>null</c> si no existe.</summary>
    Task<Result<long?, RepositoryError>> FindTrackIdAsync(Guid trackCode, CancellationToken cancellationToken);

    /// <summary>Álbum de una pista, en cualquier estado, o <c>null</c> si la pista no existe.</summary>
    Task<Result<long?, RepositoryError>> FindAlbumIdAsync(long trackId, CancellationToken cancellationToken);

    /// <summary>Marca la pista como <c>Ready</c>. Devuelve <c>false</c> si no existe.</summary>
    Task<Result<bool, RepositoryError>> PublishAsync(
        long trackId, int durationMs, CancellationToken cancellationToken);
}
