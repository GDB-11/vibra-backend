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

    /// <summary>La solicitud no cumple una regla que depende de los datos guardados o de la hora.</summary>
    public sealed record Validation(IReadOnlyList<FieldError> Errors)
        : BillingModuleError("Revisa los campos indicados.");

    /// <summary>El modo demo está desactivado y no se aceptan transacciones.</summary>
    public sealed record DemoModeDisabled()
        : BillingModuleError("El registro de transacciones no está disponible.");

    /// <summary>No se vende nada con ese identificador de la tienda.</summary>
    public sealed record ProductNotFound() : BillingModuleError("No se encontró el producto.");

    /// <summary>El usuario ya tiene esa pista o ese álbum.</summary>
    public sealed record DuplicatePurchase() : BillingModuleError("Ya compraste este contenido.");

    /// <summary>La clave de idempotencia ya se usó para otra solicitud.</summary>
    public sealed record IdempotencyKeyReused()
        : BillingModuleError("La clave de idempotencia ya se usó para otra solicitud.");

    /// <summary>No hay una suscripción vigente que cancelar.</summary>
    public sealed record NoActiveSubscription() : BillingModuleError("No tienes una suscripción vigente.");

    /// <summary>Fallo de acceso a datos. La excepción solo se registra.</summary>
    public sealed record DataAccess(Exception Exception)
        : BillingModuleError("No se pudo completar la operación.", Exception);
}
