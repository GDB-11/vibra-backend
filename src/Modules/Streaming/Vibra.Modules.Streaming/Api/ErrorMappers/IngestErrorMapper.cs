using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Vibra.Modules.Streaming.Application.Errors;
using Vibra.Shared.Api;

namespace Vibra.Modules.Streaming.Api.ErrorMappers;

internal sealed class IngestErrorMapper : IIngestErrorMapper
{
    public ProblemDetails Map(StreamingModuleError error) =>
        error switch
        {
            StreamingModuleError.TrackNotFound => NotFound("track-not-found", "Pista no encontrada", error),
            StreamingModuleError.IngestJobNotFound => NotFound(
                "ingest-job-not-found", "Trabajo no encontrado", error),
            StreamingModuleError.TrackAlreadyHasAudio => Conflict(
                "track-already-has-audio", "La pista ya tiene audio", error),
            StreamingModuleError.IngestJobActive => Conflict("ingest-job-active", "Trabajo en curso", error),
            StreamingModuleError.UploadMissing => Conflict("upload-missing", "Archivo sin subir", error),
            StreamingModuleError.UploadTooLarge => Conflict("upload-too-large", "Archivo demasiado grande", error),
            StreamingModuleError.IngestJobFailed => Conflict("ingest-job-failed", "Trabajo fallido", error),
            StreamingModuleError.DataAccess => Problems.Unexpected(),
            // La ingesta no produce los casos de la reproducción.
            StreamingModuleError.UserNotFound or StreamingModuleError.AudioNotAvailable
                or StreamingModuleError.PlaybackLocked or StreamingModuleError.DownloadLocked => Problems.Unexpected(),
        };

    private static ProblemDetails NotFound(string type, string title, StreamingModuleError error) =>
        Problems.Create(StatusCodes.Status404NotFound, type, title, error.Message);

    private static ProblemDetails Conflict(string type, string title, StreamingModuleError error) =>
        Problems.Create(StatusCodes.Status409Conflict, type, title, error.Message);
}
