using BindSharp;
using Vibra.Modules.Billing.Application.Contracts;
using Vibra.Modules.Billing.Application.Services;
using Vibra.Modules.Catalog.Application.Services;
using Vibra.Modules.Identity.Application.Services;
using Vibra.Modules.Streaming.Application.Contracts;
using Vibra.Modules.Streaming.Application.Errors;
using Vibra.Modules.Streaming.Application.Repositories;
using Vibra.Modules.Streaming.Application.Storage;
using static Vibra.Modules.Streaming.Application.Errors.ErrorTranslation;

namespace Vibra.Modules.Streaming.Application.Services;

internal sealed class StreamService : IStreamService
{
    private readonly ITrackLookup _tracks;
    private readonly IUserLookup _users;
    private readonly IEntitlementService _entitlements;
    private readonly IAudioFileRepository _audioFiles;
    private readonly IStreamUrlSigner _signer;

    public StreamService(
        ITrackLookup tracks,
        IUserLookup users,
        IEntitlementService entitlements,
        IAudioFileRepository audioFiles,
        IStreamUrlSigner signer)
    {
        _tracks = tracks;
        _users = users;
        _entitlements = entitlements;
        _audioFiles = audioFiles;
        _signer = signer;
    }

    public Task<Result<StreamResponse, StreamingModuleError>> GetStreamAsync(
        Guid userCode, Guid trackCode, CancellationToken cancellationToken) =>
        _tracks.FindReadyTrackIdAsync(trackCode, cancellationToken)
            .MapErrorAsync(ToModuleError)
            .BindAsync(trackId => _users.FindUserIdAsync(userCode, cancellationToken)
                .MapErrorAsync(ToModuleError)
                .BindAsync(userId => _entitlements.CanPlayAsync(userId, trackId, cancellationToken)
                    .MapErrorAsync(ToModuleError))
                .BindAsync(canPlay => canPlay
                    ? SignFullTrackAsync(trackId, cancellationToken)
                    : LockAsync(trackId, cancellationToken)));

    public Task<Result<DownloadResponse, StreamingModuleError>> GetDownloadAsync(
        Guid userCode, Guid trackCode, CancellationToken cancellationToken) =>
        _tracks.FindReadyTrackIdAsync(trackCode, cancellationToken)
            .MapErrorAsync(ToModuleError)
            .BindAsync(trackId => _users.FindUserIdAsync(userCode, cancellationToken)
                .MapErrorAsync(ToModuleError)
                .BindAsync(userId => _entitlements.GetDownloadRightAsync(userId, trackId, cancellationToken)
                    .MapErrorAsync(ToModuleError))
                .BindAsync(right => right switch
                {
                    DownloadRight.Denied => Task.FromResult(Result<DownloadResponse, StreamingModuleError>.Failure(
                        new StreamingModuleError.DownloadLocked())),
                    DownloadRight.Permanent => SignDownloadAsync(trackId, null, cancellationToken),
                    DownloadRight.Until until => SignDownloadAsync(trackId, until.End, cancellationToken),
                }));

    private Task<Result<StreamResponse, StreamingModuleError>> SignFullTrackAsync(
        long trackId, CancellationToken cancellationToken) =>
        SignFullFileAsync(trackId, cancellationToken)
            .MapAsync(signed => new StreamResponse(signed.Url, signed.ExpiresAt));

    private Task<Result<DownloadResponse, StreamingModuleError>> SignDownloadAsync(
        long trackId, DateTimeOffset? availableUntil, CancellationToken cancellationToken) =>
        SignFullFileAsync(trackId, cancellationToken)
            .MapAsync(signed => new DownloadResponse(signed.Url, signed.ExpiresAt, availableUntil));

    private Task<Result<SignedUrl, StreamingModuleError>> SignFullFileAsync(
        long trackId, CancellationToken cancellationToken) =>
        _audioFiles.FindFullFileKeyAsync(trackId, cancellationToken)
            .MapErrorAsync(ToModuleError)
            .BindAsync(fileKey => fileKey is { } key
                ? Result<Guid, StreamingModuleError>.Success(key)
                : new StreamingModuleError.AudioNotAvailable())
            .MapAsync(key => _signer.SignFullTrack(key));

    // Sin derecho nunca hay éxito, tenga o no vista previa la pista.
    private Task<Result<StreamResponse, StreamingModuleError>> LockAsync(
        long trackId, CancellationToken cancellationToken) =>
        _audioFiles.FindPreviewFileKeyAsync(trackId, cancellationToken)
            .MapErrorAsync(ToModuleError)
            .BindAsync(fileKey => Result<StreamResponse, StreamingModuleError>.Failure(
                new StreamingModuleError.PlaybackLocked(fileKey is { } key ? _signer.SignPreview(key).Url : null)));
}
