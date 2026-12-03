using BindSharp;
using Vibra.Modules.Catalog.Application.Services;
using Vibra.Modules.Streaming.Application.Contracts;
using Vibra.Modules.Streaming.Application.Errors;
using Vibra.Modules.Streaming.Application.Repositories;
using Vibra.Modules.Streaming.Application.Storage;
using static Vibra.Modules.Streaming.Application.Errors.ErrorTranslation;

namespace Vibra.Modules.Streaming.Application.Services;

internal sealed class StreamService : IStreamService
{
    private readonly ITrackLookup _tracks;
    private readonly IAudioFileRepository _audioFiles;
    private readonly IStreamUrlSigner _signer;

    public StreamService(ITrackLookup tracks, IAudioFileRepository audioFiles, IStreamUrlSigner signer)
    {
        _tracks = tracks;
        _audioFiles = audioFiles;
        _signer = signer;
    }

    // Sprint 2: aquí entra IEntitlementService.CanPlay(userId, trackId). Si no hay derecho, la
    // respuesta será 403 con previewUrl. Hasta entonces, cualquier usuario autenticado reproduce.
    public Task<Result<StreamResponse, StreamingModuleError>> GetStreamAsync(
        Guid userCode, Guid trackCode, CancellationToken cancellationToken) =>
        _tracks.FindReadyTrackIdAsync(trackCode, cancellationToken)
            .MapErrorAsync(ToModuleError)
            .BindAsync(trackId => _audioFiles.FindFullFileKeyAsync(trackId, cancellationToken)
                .MapErrorAsync(ToModuleError))
            .BindAsync(fileKey => fileKey is { } key
                ? Result<Guid, StreamingModuleError>.Success(key)
                : new StreamingModuleError.AudioNotAvailable())
            .MapAsync(key => _signer.SignFullTrack(key))
            .MapAsync(signed => new StreamResponse(signed.Url, signed.ExpiresAt));
}
