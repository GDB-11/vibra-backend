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
                or CatalogModuleError.InvalidCursor or CatalogModuleError.UserNotFound =>
                Unexpected("Catalog", error.GetType()),
        };

    /// <summary>Traduce los errores de Billing para Catalog, que solo distingue la cuenta borrada.</summary>
    public static CatalogModuleError ToCatalogError(BillingModuleError error) =>
        error switch
        {
            BillingModuleError.UserNotFound => new CatalogModuleError.UserNotFound(),
            BillingModuleError.DataAccess dataAccess => new CatalogModuleError.DataAccess(dataAccess.Exception),
            // La lectura de derechos no produce estos casos.
            BillingModuleError.TrackNotFound or BillingModuleError.Validation
                or BillingModuleError.DemoModeDisabled or BillingModuleError.ProductNotFound
                or BillingModuleError.DuplicatePurchase or BillingModuleError.IdempotencyKeyReused
                or BillingModuleError.NoActiveSubscription =>
                new CatalogModuleError.DataAccess(
                    new InvalidOperationException($"Error inesperado de Billing: {error.GetType().Name}.")),
        };

    private static BillingModuleError Unexpected(string module, Type error) =>
        new BillingModuleError.DataAccess(
            new InvalidOperationException($"Error inesperado de {module}: {error.Name}."));
}
