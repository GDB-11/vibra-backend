using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Vibra.Modules.Library.Application.Errors;
using Vibra.Shared.Api;

namespace Vibra.Modules.Library.Api.ErrorMappers;

internal sealed class PlaylistTrackErrorMapper : IPlaylistTrackErrorMapper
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
            LibraryModuleError.EntryNotFound => Problems.Create(
                    StatusCodes.Status404NotFound, "playlist-entry-not-found", "Entrada no encontrada", error.Message),
            LibraryModuleError.TrackNotFound => Problems.Create(
                    StatusCodes.Status404NotFound, "track-not-found", "Pista no encontrada", error.Message),
            LibraryModuleError.PlaylistFull => Problems.Create(
                    StatusCodes.Status409Conflict, "playlist-full", "Lista completa", error.Message),
        };
}
