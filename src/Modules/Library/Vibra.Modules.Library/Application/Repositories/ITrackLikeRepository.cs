using BindSharp;
using Vibra.Modules.Library.Application.Errors;

namespace Vibra.Modules.Library.Application.Repositories;

internal interface ITrackLikeRepository
{
    /// <summary>
    /// Pistas con me gusta, de la más reciente a la más antigua. Falla con <see cref="UnknownCursor"/>
    /// si <paramref name="afterTrackId"/> no tiene me gusta del usuario.
    /// </summary>
    Task<Result<IReadOnlyList<long>, RepositoryError>> ListAsync(
        long userId, long? afterTrackId, int take, CancellationToken cancellationToken);

    /// <summary>Marca la pista. Repetirlo no cambia nada.</summary>
    Task<Result<Unit, RepositoryError>> AddAsync(long userId, long trackId, CancellationToken cancellationToken);

    /// <summary>Quita la marca. Si no la había, no cambia nada.</summary>
    Task<Result<Unit, RepositoryError>> RemoveAsync(long userId, long trackId, CancellationToken cancellationToken);
}
