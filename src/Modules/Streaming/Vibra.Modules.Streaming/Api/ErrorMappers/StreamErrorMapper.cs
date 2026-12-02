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
            StreamingModuleError.TrackNotFound => Problems.Create(
                StatusCodes.Status404NotFound, "track-not-found", "Pista no encontrada", error.Message),
            StreamingModuleError.AudioNotAvailable => Problems.Create(
                StatusCodes.Status404NotFound, "audio-not-available", "Audio no disponible", error.Message),
            StreamingModuleError.DataAccess => Problems.Unexpected(),
        };
}
