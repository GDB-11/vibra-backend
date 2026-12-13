using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Vibra.Modules.Library.Application.Errors;
using Vibra.Shared.Api;

namespace Vibra.Modules.Library.Api.ErrorMappers;

internal sealed class LikeErrorMapper : ILikeErrorMapper
{
    public ProblemDetails Map(LibraryModuleError error) =>
        error switch
        {
            // El token es válido pero su cuenta ya no existe: la sesión no sirve.
            LibraryModuleError.UserNotFound => Problems.Unauthorized(),
            LibraryModuleError.DataAccess => Problems.Unexpected(),
            LibraryModuleError.Validation validation => Problems.Validation(validation.Errors),
            LibraryModuleError.TrackNotFound => Problems.Create(
                    StatusCodes.Status404NotFound, "track-not-found", "Pista no encontrada", error.Message),
            // Este controlador no los produce.
            LibraryModuleError.PlaylistNotFound
                or LibraryModuleError.EntryNotFound
                or LibraryModuleError.PlaylistFull =>
                Problems.Unexpected(),
        };
}
