using BindSharp;
using BindSharp.Extensions;
using Vibra.Modules.Catalog.Application.Contracts;
using Vibra.Modules.Catalog.Application.Services;
using Vibra.Modules.History.Application.Contracts;
using Vibra.Modules.History.Application.Errors;
using Vibra.Modules.History.Application.Repositories;
using Vibra.Modules.History.Domain;
using Vibra.Modules.Identity.Application.Services;
using Vibra.Shared.Domain;
using static Vibra.Modules.History.Application.Errors.ErrorTranslation;

namespace Vibra.Modules.History.Application.Services;

internal sealed class HistoryService : IHistoryService
{
    private readonly IPlayEventRepository _plays;
    private readonly IUserLookup _users;
    private readonly ITrackLookup _tracks;
    private readonly ITrackDirectory _directory;
    private readonly TimeProvider _time;

    public HistoryService(
        IPlayEventRepository plays,
        IUserLookup users,
        ITrackLookup tracks,
        ITrackDirectory directory,
        TimeProvider time)
    {
        _plays = plays;
        _users = users;
        _tracks = tracks;
        _directory = directory;
        _time = time;
    }

    public Task<Result<Unit, HistoryModuleError>> RecordAsync(
        Guid userCode, RecordPlayRequest request, CancellationToken cancellationToken) =>
        FindUserIdAsync(userCode, cancellationToken)
            .BindAsync(userId => _tracks.FindReadyTrackIdAsync(request.TrackId!.Value, cancellationToken)
                .MapErrorAsync(ToModuleError)
                .BindAsync(trackId => _plays
                    .RecordAsync(
                        userId, trackId, _time.GetUtcNow(), request.PlayedMs!.Value, cancellationToken)
                    .MapErrorAsync(ToModuleError)));

    public Task<Result<Page<PlayEventResponse>, HistoryModuleError>> ListAsync(
        Guid userCode, PageRequest page, CancellationToken cancellationToken) =>
        FindUserIdAsync(userCode, cancellationToken)
            .BindAsync(userId => _plays.ListAsync(userId, page, cancellationToken)
                .MapErrorAsync(ToModuleError))
            .MapAsync(plays => Page.From(plays, page.Limit, CursorKind.PlayEvent, play => play.PlayEventCode))
            .BindAsync(plays => _directory
                .MapTracksAsync(
                    userCode, [.. plays.Items.Select(play => play.TrackId).Distinct()], cancellationToken)
                .MapErrorAsync(ToModuleError)
                .MapAsync(tracks => ToPage(plays, tracks)));

    private Task<Result<long, HistoryModuleError>> FindUserIdAsync(
        Guid userCode, CancellationToken cancellationToken) =>
        _users.FindUserIdAsync(userCode, cancellationToken)
            .MapErrorAsync(ToModuleError);

    private static Page<PlayEventResponse> ToPage(
        Page<PlayEvent> plays, IReadOnlyDictionary<long, TrackResponse> tracks) =>
        new(
            [
                .. plays.Items.Where(play => tracks.ContainsKey(play.TrackId))
                    .Select(play => new PlayEventResponse(
                        play.PlayEventCode, tracks[play.TrackId], play.PlayedAt, play.PlayedMs)),
            ],
            plays.NextCursor);
}
