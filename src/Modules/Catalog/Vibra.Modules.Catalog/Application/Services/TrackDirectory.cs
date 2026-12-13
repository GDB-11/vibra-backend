using BindSharp;
using BindSharp.Extensions;
using Vibra.Modules.Catalog.Application.Contracts;
using Vibra.Modules.Catalog.Application.Errors;
using Vibra.Modules.Catalog.Application.Repositories;
using Vibra.Modules.Catalog.Domain;
using static Vibra.Modules.Catalog.Application.Errors.RepositoryErrorTranslation;

namespace Vibra.Modules.Catalog.Application.Services;

internal sealed class TrackDirectory : ITrackDirectory
{
    private readonly ICatalogCodeRepository _codes;
    private readonly ITrackRepository _tracks;
    private readonly CatalogResponses _responses;
    private readonly ICatalogAccess _access;

    public TrackDirectory(
        ICatalogCodeRepository codes, ITrackRepository tracks, CatalogResponses responses, ICatalogAccess access)
    {
        _codes = codes;
        _tracks = tracks;
        _responses = responses;
        _access = access;
    }

    public Task<Result<IReadOnlyDictionary<long, TrackResponse>, CatalogModuleError>> MapTracksAsync(
        Guid userCode, IReadOnlyCollection<long> trackIds, CancellationToken cancellationToken) =>
        _codes.MapTrackCodesAsync(trackIds, cancellationToken)
            .MapErrorAsync(ToModuleError)
            .BindAsync(codes => _tracks.ListByCodesAsync([.. codes.Values], cancellationToken)
                .MapErrorAsync(ToModuleError)
                .BindAsync(tracks => _access.GetAsync(userCode, cancellationToken)
                    .MapAsync(access => ByTrackId(codes, tracks, access))));

    private IReadOnlyDictionary<long, TrackResponse> ByTrackId(
        IReadOnlyDictionary<long, Guid> codes, IReadOnlyList<Track> tracks, AccessSnapshot access)
    {
        var byCode = tracks.ToDictionary(track => track.TrackCode, track => _responses.Track(track, access));

        return codes.Where(pair => byCode.ContainsKey(pair.Value))
            .ToDictionary(pair => pair.Key, pair => byCode[pair.Value]);
    }
}
