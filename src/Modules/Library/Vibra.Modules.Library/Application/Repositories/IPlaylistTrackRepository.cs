using BindSharp;
using Vibra.Modules.Library.Application.Errors;
using Vibra.Modules.Library.Domain;
using Vibra.Shared.Domain;

namespace Vibra.Modules.Library.Application.Repositories;

/// <summary>
/// Entradas de las listas. Todas las operaciones fallan con <see cref="PlaylistMissing"/> si la lista
/// no es del usuario. Las escrituras bloquean la lista para que dos cambios no desordenen las entradas.
/// </summary>
internal interface IPlaylistTrackRepository
{
    /// <summary>Entradas en el orden de la lista. Devuelve hasta <c>Limit + 1</c>.</summary>
    Task<Result<IReadOnlyList<PlaylistEntry>, RepositoryError>> ListAsync(
        long userId, Guid playlistCode, PageRequest page, CancellationToken cancellationToken);

    /// <summary>Añade la pista al final. Falla con <see cref="PlaylistIsFull"/> al llegar al máximo.</summary>
    Task<Result<PlaylistEntry, RepositoryError>> AddAsync(
        long userId, Guid playlistCode, long trackId, int maxEntries, CancellationToken cancellationToken);

    /// <summary>Lleva la entrada a la posición indicada, desde 0, y renumera las demás.</summary>
    Task<Result<Unit, RepositoryError>> MoveAsync(
        long userId, Guid playlistCode, Guid entryCode, int position, CancellationToken cancellationToken);

    Task<Result<Unit, RepositoryError>> RemoveAsync(
        long userId, Guid playlistCode, Guid entryCode, CancellationToken cancellationToken);
}
