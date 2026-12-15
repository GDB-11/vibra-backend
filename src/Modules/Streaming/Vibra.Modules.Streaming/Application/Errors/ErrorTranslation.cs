using Vibra.Modules.Billing.Application.Errors;
using Vibra.Modules.Catalog.Application.Errors;
using Vibra.Modules.Identity.Application.Errors;

namespace Vibra.Modules.Streaming.Application.Errors;

/// <summary>Único punto que traduce los errores de los repositorios, de Identity, de Catalog y de Billing.</summary>
internal static class ErrorTranslation
{
    public static StreamingModuleError ToModuleError(RepositoryError error) =>
        error switch
        {
            ActiveIngestJobExists => new StreamingModuleError.IngestJobActive(),
            _ => new StreamingModuleError.DataAccess(
                error.Cause ?? new InvalidOperationException($"Error inesperado: {error.GetType().Name}.")),
        };

    public static StreamingModuleError ToModuleError(StorageError error) =>
        new StreamingModuleError.DataAccess(error.Cause);

    public static StreamingModuleError ToModuleError(IdentityModuleError error) =>
        error switch
        {
            IdentityModuleError.UserNotFound => new StreamingModuleError.UserNotFound(),
            IdentityModuleError.DataAccess dataAccess => new StreamingModuleError.DataAccess(dataAccess.Exception),
            // La búsqueda de una cuenta no produce estos casos.
            IdentityModuleError.Validation or IdentityModuleError.DuplicateEmail
                or IdentityModuleError.InvalidCredentials or IdentityModuleError.InvalidRefreshToken =>
                Unexpected("Identity", error.GetType()),
        };

    public static StreamingModuleError ToModuleError(BillingModuleError error) =>
        error switch
        {
            BillingModuleError.UserNotFound => new StreamingModuleError.UserNotFound(),
            BillingModuleError.TrackNotFound => new StreamingModuleError.TrackNotFound(),
            BillingModuleError.DataAccess dataAccess => new StreamingModuleError.DataAccess(dataAccess.Exception),
            // Comprobar un derecho no produce estos casos.
            BillingModuleError.Validation or BillingModuleError.DemoModeDisabled or BillingModuleError.ProductNotFound
                or BillingModuleError.DuplicatePurchase or BillingModuleError.IdempotencyKeyReused
                or BillingModuleError.NoActiveSubscription => Unexpected("Billing", error.GetType()),
        };

    public static StreamingModuleError ToModuleError(CatalogModuleError error) =>
        error switch
        {
            CatalogModuleError.TrackNotFound => new StreamingModuleError.TrackNotFound(),
            CatalogModuleError.DataAccess dataAccess => new StreamingModuleError.DataAccess(dataAccess.Exception),
            // La búsqueda de una pista no produce estos casos.
            CatalogModuleError.ArtistNotFound or CatalogModuleError.AlbumNotFound
                or CatalogModuleError.InvalidCursor or CatalogModuleError.UserNotFound =>
                Unexpected("Catalog", error.GetType()),
        };

    private static StreamingModuleError Unexpected(string module, Type error) =>
        new StreamingModuleError.DataAccess(
            new InvalidOperationException($"Error inesperado de {module}: {error.Name}."));
}
