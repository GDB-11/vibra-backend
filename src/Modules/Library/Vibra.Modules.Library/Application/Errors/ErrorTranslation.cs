using Vibra.Modules.Catalog.Application.Errors;
using Vibra.Modules.Identity.Application.Errors;
using Vibra.Shared.Domain;

namespace Vibra.Modules.Library.Application.Errors;

/// <summary>Único punto que traduce los errores de los repositorios, de Identity y de Catalog.</summary>
internal static class ErrorTranslation
{
    public static LibraryModuleError ToModuleError(RepositoryError error) =>
        error switch
        {
            UnknownCursor => InvalidCursor(),
            PlaylistMissing => new LibraryModuleError.PlaylistNotFound(),
            EntryMissing => new LibraryModuleError.EntryNotFound(),
            PlaylistIsFull => new LibraryModuleError.PlaylistFull(),
            RepositoryFailure failure => new LibraryModuleError.DataAccess(failure.Cause),
        };

    public static LibraryModuleError ToModuleError(IdentityModuleError error) =>
        error switch
        {
            IdentityModuleError.UserNotFound => new LibraryModuleError.UserNotFound(),
            IdentityModuleError.DataAccess dataAccess => new LibraryModuleError.DataAccess(dataAccess.Exception),
            // La búsqueda de una cuenta no produce estos casos.
            IdentityModuleError.Validation or IdentityModuleError.DuplicateEmail
                or IdentityModuleError.InvalidCredentials or IdentityModuleError.InvalidRefreshToken =>
                Unexpected("Identity", error.GetType()),
        };

    public static LibraryModuleError ToModuleError(CatalogModuleError error) =>
        error switch
        {
            CatalogModuleError.TrackNotFound => new LibraryModuleError.TrackNotFound(),
            // La cuenta se borró mientras se leían sus derechos.
            CatalogModuleError.UserNotFound => new LibraryModuleError.UserNotFound(),
            CatalogModuleError.DataAccess dataAccess => new LibraryModuleError.DataAccess(dataAccess.Exception),
            // Las búsquedas que usa Library no producen estos casos.
            CatalogModuleError.ArtistNotFound or CatalogModuleError.AlbumNotFound
                or CatalogModuleError.InvalidCursor => Unexpected("Catalog", error.GetType()),
        };

    public static LibraryModuleError InvalidCursor() =>
        new LibraryModuleError.Validation([new FieldError("cursor", "El cursor no es válido.")]);

    private static LibraryModuleError Unexpected(string module, Type error) =>
        new LibraryModuleError.DataAccess(
            new InvalidOperationException($"Error inesperado de {module}: {error.Name}."));
}
