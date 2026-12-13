using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Vibra.Modules.Library.Application.Errors;
using Vibra.Shared.Api;

namespace Vibra.Modules.Library.Api.ErrorMappers;

internal sealed class PlaylistErrorMapper : IPlaylistErrorMapper
{
    public ProblemDetails Map(LibraryModuleError error) =>
        error switch
        {
            // El token es válido pero su cuenta ya no existe: la sesión no sirve.
            LibraryModuleError.UserNotFound => Problems.Unauthorized(),
            LibraryModuleError.DataAccess => Problems.Unexpected(),
            LibraryModuleError.Validation validation => Problems.Validation(validation.Errors),
            LibraryModuleError.PlaylistNotFound => Problems.Create(
                    StatusCodes.Status404NotFound, "playlist-not-found", "Lista no encontrada", error.Message),
            // Este controlador no los produce.
            LibraryModuleError.EntryNotFound
                or LibraryModuleError.TrackNotFound
                or LibraryModuleError.PlaylistFull =>
                Problems.Unexpected(),
        };
}
