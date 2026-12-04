namespace Vibra.Modules.Billing.Application.Errors;

/// <summary>Único punto que traduce los errores de los repositorios.</summary>
internal static class RepositoryErrorTranslation
{
    public static BillingModuleError ToModuleError(RepositoryError error) =>
        new BillingModuleError.DataAccess(error.Cause);
}
