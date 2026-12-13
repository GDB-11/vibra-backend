using BindSharp;
using Vibra.Modules.History.Application.Errors;
using Vibra.Modules.History.Domain;
using Vibra.Shared.Domain;

namespace Vibra.Modules.History.Application.Repositories;

internal interface IPlayEventRepository
{
    Task<Result<Unit, RepositoryError>> RecordAsync(
        long userId, long trackId, DateTimeOffset playedAt, int playedMs, CancellationToken cancellationToken);

    /// <summary>
    /// Reproducciones del usuario, de la más reciente a la más antigua. Devuelve hasta <c>Limit + 1</c>;
    /// falla con <see cref="UnknownCursor"/> si el cursor no es una reproducción suya.
    /// </summary>
    Task<Result<IReadOnlyList<PlayEvent>, RepositoryError>> ListAsync(
        long userId, PageRequest page, CancellationToken cancellationToken);
}
