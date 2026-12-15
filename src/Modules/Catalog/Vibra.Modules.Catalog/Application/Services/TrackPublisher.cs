using BindSharp;
using Vibra.Modules.Catalog.Application.Errors;
using Vibra.Modules.Catalog.Application.Repositories;
using static Vibra.Modules.Catalog.Application.Errors.RepositoryErrorTranslation;

namespace Vibra.Modules.Catalog.Application.Services;

internal sealed class TrackPublisher : ITrackPublisher
{
    private readonly ITrackRepository _tracks;

    public TrackPublisher(ITrackRepository tracks)
    {
        _tracks = tracks;
    }

    public Task<Result<Unit, CatalogModuleError>> PublishAsync(
        long trackId, int durationMs, CancellationToken cancellationToken) =>
        _tracks.PublishAsync(trackId, durationMs, cancellationToken)
            .MapErrorAsync(ToModuleError)
            .BindAsync(published => published
                ? Result<Unit, CatalogModuleError>.Success(Unit.Value)
                : new CatalogModuleError.TrackNotFound());
}
