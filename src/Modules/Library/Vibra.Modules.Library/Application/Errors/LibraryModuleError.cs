using Vibra.Shared.Domain;

namespace Vibra.Modules.Library.Application.Errors;

/// <summary>
/// Errores del módulo Library. La jerarquía es cerrada: cada mapeador enumera todos los casos y
/// uno nuevo sin tratar no compila.
/// </summary>
public closed record LibraryModuleError : IModuleError
{
    private LibraryModuleError(string message, Exception? cause = null)
    {
        Message = message;
        Cause = cause;
    }

    /// <inheritdoc />
    public string Message { get; }

    /// <inheritdoc />
    public Exception? Cause { get; }

    /// <summary>La cuenta de la sesión ya no existe.</summary>
    public sealed record UserNotFound() : LibraryModuleError("La cuenta ya no existe.");

    /// <summary>El usuario no tiene una lista con ese código, aunque pueda ser de otro.</summary>
    public sealed record PlaylistNotFound() : LibraryModuleError("No se encontró la lista.");

    /// <summary>La lista no tiene una entrada con ese código.</summary>
    public sealed record EntryNotFound() : LibraryModuleError("La pista no está en la lista.");

    /// <summary>No hay una pista con ese código.</summary>
    public sealed record TrackNotFound() : LibraryModuleError("No se encontró la pista.");

    /// <summary>La lista ya tiene el máximo de entradas.</summary>
    public sealed record PlaylistFull() : LibraryModuleError("La lista ya no admite más pistas.");

    /// <summary>La solicitud no cumple una regla que depende de los datos guardados.</summary>
    public sealed record Validation(IReadOnlyList<FieldError> Errors)
        : LibraryModuleError("Revisa los campos indicados.");

    /// <summary>Fallo de acceso a datos. La excepción solo se registra.</summary>
    public sealed record DataAccess(Exception Exception)
        : LibraryModuleError("No se pudo completar la operación.", Exception);
}
