using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Vibra.Modules.History.Application.Errors;
using Vibra.Shared.Api;

namespace Vibra.Modules.History.Api.ErrorMappers;

internal sealed class HistoryErrorMapper : IHistoryErrorMapper
{
    public ProblemDetails Map(HistoryModuleError error) =>
        error switch
        {
            // El token es válido pero su cuenta ya no existe: la sesión no sirve.
            HistoryModuleError.UserNotFound => Problems.Unauthorized(),
            HistoryModuleError.DataAccess => Problems.Unexpected(),
            HistoryModuleError.Validation validation => Problems.Validation(validation.Errors),
            HistoryModuleError.TrackNotFound => Problems.Create(
                StatusCodes.Status404NotFound, "track-not-found", "Pista no encontrada", error.Message),
        };
}
