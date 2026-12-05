using Vibra.Modules.Catalog.Application.Errors;
using Vibra.Modules.Identity.Application.Errors;

namespace Vibra.Modules.Billing.Application.Errors;

/// <summary>Único punto que traduce los errores de los repositorios, de Identity y de Catalog.</summary>
internal static class ErrorTranslation
{
    public static BillingModuleError ToModuleError(RepositoryError error) =>
        new BillingModuleError.DataAccess(error.Cause);

    public static BillingModuleError ToModuleError(IdentityModuleError error) =>
        error switch
        {
            IdentityModuleError.UserNotFound => new BillingModuleError.UserNotFound(),
            IdentityModuleError.DataAccess dataAccess => new BillingModuleError.DataAccess(dataAccess.Exception),
            // La búsqueda de una cuenta no produce estos casos.
            IdentityModuleError.Validation or IdentityModuleError.DuplicateEmail
                or IdentityModuleError.InvalidCredentials or IdentityModuleError.InvalidRefreshToken =>
                Unexpected("Identity", error.GetType()),
        };

    public static BillingModuleError ToModuleError(CatalogModuleError error) =>
        error switch
        {
            CatalogModuleError.TrackNotFound => new BillingModuleError.TrackNotFound(),
            CatalogModuleError.DataAccess dataAccess => new BillingModuleError.DataAccess(dataAccess.Exception),
            // Las búsquedas que usa Billing no producen estos casos.
            CatalogModuleError.ArtistNotFound or CatalogModuleError.AlbumNotFound
                or CatalogModuleError.InvalidCursor =>
                Unexpected("Catalog", error.GetType()),
        };

    private static BillingModuleError Unexpected(string module, Type error) =>
        new BillingModuleError.DataAccess(
            new InvalidOperationException($"Error inesperado de {module}: {error.Name}."));
}
