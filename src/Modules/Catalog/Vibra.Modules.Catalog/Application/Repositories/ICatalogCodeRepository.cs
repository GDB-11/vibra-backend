using BindSharp;
using Vibra.Modules.Catalog.Application.Errors;

namespace Vibra.Modules.Catalog.Application.Repositories;

internal interface ICatalogCodeRepository
{
    Task<Result<IReadOnlyList<Guid>, RepositoryError>> FindTrackCodesAsync(
        IReadOnlyCollection<long> trackIds, CancellationToken cancellationToken);

    Task<Result<IReadOnlyList<Guid>, RepositoryError>> FindAlbumCodesAsync(
        IReadOnlyCollection<long> albumIds, CancellationToken cancellationToken);

    Task<Result<IReadOnlyDictionary<long, Guid>, RepositoryError>> MapTrackCodesAsync(
        IReadOnlyCollection<long> trackIds, CancellationToken cancellationToken);

    Task<Result<IReadOnlyDictionary<long, Guid>, RepositoryError>> MapAlbumCodesAsync(
        IReadOnlyCollection<long> albumIds, CancellationToken cancellationToken);
}
