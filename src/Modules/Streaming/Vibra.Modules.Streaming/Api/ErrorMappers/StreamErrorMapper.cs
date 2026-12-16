using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Vibra.Modules.Streaming.Application.Errors;
using Vibra.Shared.Api;

namespace Vibra.Modules.Streaming.Api.ErrorMappers;

internal sealed class StreamErrorMapper : IStreamErrorMapper
{
    public ProblemDetails Map(StreamingModuleError error) =>
        error switch
        {
            // El token es válido pero su cuenta ya no existe: la sesión no sirve.
            StreamingModuleError.UserNotFound => Problems.Unauthorized(),
            StreamingModuleError.PlaybackLocked locked => Locked(locked),
            StreamingModuleError.DownloadLocked => Problems.Create(
                StatusCodes.Status403Forbidden, "download-locked", "Descarga bloqueada", error.Message),
            StreamingModuleError.TrackNotFound => Problems.Create(
                StatusCodes.Status404NotFound, "track-not-found", "Pista no encontrada", error.Message),
            StreamingModuleError.AudioNotAvailable => Problems.Create(
                StatusCodes.Status404NotFound, "audio-not-available", "Audio no disponible", error.Message),
            StreamingModuleError.DataAccess => Problems.Unexpected(),
            // La reproducción no produce los casos de la ingesta.
            StreamingModuleError.IngestJobNotFound or StreamingModuleError.TrackAlreadyHasAudio
                or StreamingModuleError.IngestJobActive or StreamingModuleError.UploadMissing
                or StreamingModuleError.UploadTooLarge or StreamingModuleError.IngestJobFailed =>
                Problems.Unexpected(),
        };

    private static PlaybackLockedProblemDetails Locked(StreamingModuleError.PlaybackLocked error)
    {
        var problem = Problems.Create<PlaybackLockedProblemDetails>(
            StatusCodes.Status403Forbidden, "playback-locked", "Pista bloqueada", error.Message);
        problem.PreviewUrl = error.PreviewUrl;

        return problem;
    }
}
