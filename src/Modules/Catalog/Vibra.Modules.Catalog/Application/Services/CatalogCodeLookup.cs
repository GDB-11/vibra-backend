using BindSharp;
using Vibra.Modules.Catalog.Application.Errors;
using Vibra.Modules.Catalog.Application.Repositories;
using static Vibra.Modules.Catalog.Application.Errors.RepositoryErrorTranslation;

namespace Vibra.Modules.Catalog.Application.Services;

internal sealed class CatalogCodeLookup : ICatalogCodeLookup
{
    private readonly ICatalogCodeRepository _codes;

    public CatalogCodeLookup(ICatalogCodeRepository codes)
    {
        _codes = codes;
    }

    public Task<Result<IReadOnlyList<Guid>, CatalogModuleError>> FindTrackCodesAsync(
        IReadOnlyCollection<long> trackIds, CancellationToken cancellationToken) =>
        _codes.FindTrackCodesAsync(trackIds, cancellationToken)
            .MapErrorAsync(ToModuleError);

    public Task<Result<IReadOnlyList<Guid>, CatalogModuleError>> FindAlbumCodesAsync(
        IReadOnlyCollection<long> albumIds, CancellationToken cancellationToken) =>
        _codes.FindAlbumCodesAsync(albumIds, cancellationToken)
            .MapErrorAsync(ToModuleError);

    public Task<Result<IReadOnlyDictionary<long, Guid>, CatalogModuleError>> MapTrackCodesAsync(
        IReadOnlyCollection<long> trackIds, CancellationToken cancellationToken) =>
        _codes.MapTrackCodesAsync(trackIds, cancellationToken)
            .MapErrorAsync(ToModuleError);

    public Task<Result<IReadOnlyDictionary<long, Guid>, CatalogModuleError>> MapAlbumCodesAsync(
        IReadOnlyCollection<long> albumIds, CancellationToken cancellationToken) =>
        _codes.MapAlbumCodesAsync(albumIds, cancellationToken)
            .MapErrorAsync(ToModuleError);
}
