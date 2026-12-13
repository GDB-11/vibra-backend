using BindSharp;
using BindSharp.Extensions;
using Vibra.Modules.Catalog.Application.Contracts;
using Vibra.Modules.Catalog.Application.Services;
using Vibra.Modules.Identity.Application.Services;
using Vibra.Modules.Library.Application.Contracts;
using Vibra.Modules.Library.Application.Errors;
using Vibra.Modules.Library.Application.Repositories;
using Vibra.Modules.Library.Domain;
using Vibra.Shared.Domain;
using static Vibra.Modules.Library.Application.Errors.ErrorTranslation;

namespace Vibra.Modules.Library.Application.Services;

internal sealed class PlaylistTrackService : IPlaylistTrackService
{
    // Acota el coste de reordenar una lista.
    internal const int MaxEntries = 1000;

    private readonly IPlaylistTrackRepository _entries;
    private readonly IUserLookup _users;
    private readonly ITrackLookup _tracks;
    private readonly ITrackDirectory _directory;

    public PlaylistTrackService(
        IPlaylistTrackRepository entries, IUserLookup users, ITrackLookup tracks, ITrackDirectory directory)
    {
        _entries = entries;
        _users = users;
        _tracks = tracks;
        _directory = directory;
    }

    public Task<Result<Page<PlaylistEntryResponse>, LibraryModuleError>> ListAsync(
        Guid userCode, Guid playlistCode, PageRequest page, CancellationToken cancellationToken) =>
        FindUserIdAsync(userCode, cancellationToken)
            .BindAsync(userId => _entries.ListAsync(userId, playlistCode, page, cancellationToken)
                .MapErrorAsync(ToModuleError))
            .MapAsync(entries => Page.From(entries, page.Limit, CursorKind.PlaylistTrack, entry => entry.EntryCode))
            .BindAsync(entries => MapTracksAsync(userCode, entries.Items, cancellationToken)
                .MapAsync(tracks => ToPage(entries, tracks)));

    public Task<Result<PlaylistEntryResponse, LibraryModuleError>> AddAsync(
        Guid userCode, Guid playlistCode, AddPlaylistTrackRequest request, CancellationToken cancellationToken) =>
        FindUserIdAsync(userCode, cancellationToken)
            .BindAsync(userId => _tracks
                .FindReadyTrackIdAsync(request.TrackId!.Value, cancellationToken)
                .MapErrorAsync(ToModuleError)
                .BindAsync(trackId => _entries
                    .AddAsync(userId, playlistCode, trackId, MaxEntries, cancellationToken)
                    .MapErrorAsync(ToModuleError)))
            .BindAsync(entry => MapTracksAsync(userCode, [entry], cancellationToken)
                .BindAsync(tracks => tracks.TryGetValue(entry.TrackId, out var track)
                    ? Result<PlaylistEntryResponse, LibraryModuleError>.Success(
                        new PlaylistEntryResponse(entry.EntryCode, track))
                    : new LibraryModuleError.TrackNotFound()));

    public Task<Result<Unit, LibraryModuleError>> MoveAsync(
        Guid userCode,
        Guid playlistCode,
        Guid entryCode,
        MovePlaylistTrackRequest request,
        CancellationToken cancellationToken) =>
        FindUserIdAsync(userCode, cancellationToken)
            .BindAsync(userId => _entries
                .MoveAsync(userId, playlistCode, entryCode, request.Position!.Value, cancellationToken)
                .MapErrorAsync(ToModuleError));

    public Task<Result<Unit, LibraryModuleError>> RemoveAsync(
        Guid userCode, Guid playlistCode, Guid entryCode, CancellationToken cancellationToken) =>
        FindUserIdAsync(userCode, cancellationToken)
            .BindAsync(userId => _entries.RemoveAsync(userId, playlistCode, entryCode, cancellationToken)
                .MapErrorAsync(ToModuleError));

    private Task<Result<long, LibraryModuleError>> FindUserIdAsync(
        Guid userCode, CancellationToken cancellationToken) =>
        _users.FindUserIdAsync(userCode, cancellationToken)
            .MapErrorAsync(ToModuleError);

    private Task<Result<IReadOnlyDictionary<long, TrackResponse>, LibraryModuleError>> MapTracksAsync(
        Guid userCode, IReadOnlyList<PlaylistEntry> entries, CancellationToken cancellationToken) =>
        _directory
            .MapTracksAsync(userCode, [.. entries.Select(entry => entry.TrackId).Distinct()], cancellationToken)
            .MapErrorAsync(ToModuleError);

    private static Page<PlaylistEntryResponse> ToPage(
        Page<PlaylistEntry> entries, IReadOnlyDictionary<long, TrackResponse> tracks) =>
        new(
            [
                .. entries.Items.Where(entry => tracks.ContainsKey(entry.TrackId))
                    .Select(entry => new PlaylistEntryResponse(entry.EntryCode, tracks[entry.TrackId])),
            ],
            entries.NextCursor);
}
