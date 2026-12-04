using Vibra.Shared.Domain;

namespace Vibra.Modules.Billing.Application.Errors;

/// <summary>
/// Errores del módulo Billing. La jerarquía es cerrada: cada mapeador enumera todos los casos y
/// uno nuevo sin tratar no compila.
/// </summary>
public closed record BillingModuleError : IModuleError
{
    private BillingModuleError(string message, Exception? cause = null)
    {
        Message = message;
        Cause = cause;
    }

    /// <inheritdoc />
    public string Message { get; }

    /// <inheritdoc />
    public Exception? Cause { get; }

    /// <summary>Fallo de acceso a datos. La excepción solo se registra.</summary>
    public sealed record DataAccess(Exception Exception)
        : BillingModuleError("No se pudo completar la operación.", Exception);
}
