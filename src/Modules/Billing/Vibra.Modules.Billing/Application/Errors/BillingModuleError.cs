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

    /// <summary>La cuenta de la sesión ya no existe.</summary>
    public sealed record UserNotFound() : BillingModuleError("La cuenta ya no existe.");

    /// <summary>No hay una pista con ese identificador.</summary>
    public sealed record TrackNotFound() : BillingModuleError("No se encontró la pista.");

    /// <summary>Fallo de acceso a datos. La excepción solo se registra.</summary>
    public sealed record DataAccess(Exception Exception)
        : BillingModuleError("No se pudo completar la operación.", Exception);
}
