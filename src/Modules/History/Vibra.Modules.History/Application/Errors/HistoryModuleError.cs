using Vibra.Shared.Domain;

namespace Vibra.Modules.History.Application.Errors;

/// <summary>
/// Errores del módulo History. La jerarquía es cerrada: cada mapeador enumera todos los casos y
/// uno nuevo sin tratar no compila.
/// </summary>
public closed record HistoryModuleError : IModuleError
{
    private HistoryModuleError(string message, Exception? cause = null)
    {
        Message = message;
        Cause = cause;
    }

    /// <inheritdoc />
    public string Message { get; }

    /// <inheritdoc />
    public Exception? Cause { get; }

    /// <summary>La cuenta de la sesión ya no existe.</summary>
    public sealed record UserNotFound() : HistoryModuleError("La cuenta ya no existe.");

    /// <summary>No hay una pista visible con ese código.</summary>
    public sealed record TrackNotFound() : HistoryModuleError("No se encontró la pista.");

    /// <summary>La solicitud no cumple una regla que depende de los datos guardados.</summary>
    public sealed record Validation(IReadOnlyList<FieldError> Errors)
        : HistoryModuleError("Revisa los campos indicados.");

    /// <summary>Fallo de acceso a datos. La excepción solo se registra.</summary>
    public sealed record DataAccess(Exception Exception)
        : HistoryModuleError("No se pudo completar la operación.", Exception);
}
