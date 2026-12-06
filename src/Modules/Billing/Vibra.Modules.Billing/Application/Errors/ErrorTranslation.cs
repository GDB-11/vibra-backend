using Vibra.Modules.Catalog.Application.Errors;
using Vibra.Modules.Identity.Application.Errors;
using Vibra.Shared.Domain;

namespace Vibra.Modules.Billing.Application.Errors;

/// <summary>Único punto que traduce los errores de los repositorios, de Identity y de Catalog.</summary>
internal static class ErrorTranslation
{
    public static BillingModuleError ToModuleError(RepositoryError error) =>
        error switch
        {
            IdempotencyKeyReused => new BillingModuleError.IdempotencyKeyReused(),
            PurchaseAlreadyExists => new BillingModuleError.DuplicatePurchase(),
            UnknownPurchaseCursor => new BillingModuleError.Validation([new FieldError("cursor", "El cursor no es válido.")]),
            RepositoryFailure failure => new BillingModuleError.DataAccess(failure.Cause),
        };

    public static BillingModuleError ToModuleError(PaymentGatewayError error) =>
        error switch
        {
            PaymentGatewayError.DemoModeDisabled => new BillingModuleError.DemoModeDisabled(),
        };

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
