using BindSharp;
using Vibra.Modules.Catalog.Application.Errors;
using Vibra.Modules.Catalog.Application.Repositories;
using static Vibra.Modules.Catalog.Application.Errors.RepositoryErrorTranslation;

namespace Vibra.Modules.Catalog.Application.Services;

internal sealed class TrackLookup : ITrackLookup
{
    private readonly ITrackRepository _tracks;

    public TrackLookup(ITrackRepository tracks)
    {
        _tracks = tracks;
    }

    public Task<Result<long, CatalogModuleError>> FindReadyTrackIdAsync(
        Guid trackCode, CancellationToken cancellationToken) =>
        _tracks.FindReadyTrackIdAsync(trackCode, cancellationToken)
            .MapErrorAsync(ToModuleError)
            .BindAsync(trackId => trackId is { } id
                ? Result<long, CatalogModuleError>.Success(id)
                : new CatalogModuleError.TrackNotFound());

    public Task<Result<long, CatalogModuleError>> FindTrackIdAsync(
        Guid trackCode, CancellationToken cancellationToken) =>
        _tracks.FindTrackIdAsync(trackCode, cancellationToken)
            .MapErrorAsync(ToModuleError)
            .BindAsync(trackId => trackId is { } id
                ? Result<long, CatalogModuleError>.Success(id)
                : new CatalogModuleError.TrackNotFound());

    public Task<Result<long, CatalogModuleError>> FindAlbumIdAsync(
        long trackId, CancellationToken cancellationToken) =>
        _tracks.FindAlbumIdAsync(trackId, cancellationToken)
            .MapErrorAsync(ToModuleError)
            .BindAsync(albumId => albumId is { } id
                ? Result<long, CatalogModuleError>.Success(id)
                : new CatalogModuleError.TrackNotFound());
}
