using Vibra.Modules.Catalog.Application.Errors;
using Vibra.Modules.Identity.Application.Errors;
using Vibra.Shared.Domain;

namespace Vibra.Modules.History.Application.Errors;

/// <summary>Único punto que traduce los errores de los repositorios, de Identity y de Catalog.</summary>
internal static class ErrorTranslation
{
    public static HistoryModuleError ToModuleError(RepositoryError error) =>
        error switch
        {
            UnknownCursor => new HistoryModuleError.Validation([new FieldError("cursor", "El cursor no es válido.")]),
            RepositoryFailure failure => new HistoryModuleError.DataAccess(failure.Cause),
        };

    public static HistoryModuleError ToModuleError(IdentityModuleError error) =>
        error switch
        {
            IdentityModuleError.UserNotFound => new HistoryModuleError.UserNotFound(),
            IdentityModuleError.DataAccess dataAccess => new HistoryModuleError.DataAccess(dataAccess.Exception),
            // La búsqueda de una cuenta no produce estos casos.
            IdentityModuleError.Validation or IdentityModuleError.DuplicateEmail
                or IdentityModuleError.InvalidCredentials or IdentityModuleError.InvalidRefreshToken =>
                Unexpected("Identity", error.GetType()),
        };

    public static HistoryModuleError ToModuleError(CatalogModuleError error) =>
        error switch
        {
            CatalogModuleError.TrackNotFound => new HistoryModuleError.TrackNotFound(),
            // La cuenta se borró mientras se leían sus derechos.
            CatalogModuleError.UserNotFound => new HistoryModuleError.UserNotFound(),
            CatalogModuleError.DataAccess dataAccess => new HistoryModuleError.DataAccess(dataAccess.Exception),
            // Las búsquedas que usa History no producen estos casos.
            CatalogModuleError.ArtistNotFound or CatalogModuleError.AlbumNotFound
                or CatalogModuleError.InvalidCursor => Unexpected("Catalog", error.GetType()),
        };

    private static HistoryModuleError Unexpected(string module, Type error) =>
        new HistoryModuleError.DataAccess(
            new InvalidOperationException($"Error inesperado de {module}: {error.Name}."));
}
