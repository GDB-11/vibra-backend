using Vibra.Shared.Domain;

namespace Vibra.Modules.Streaming.Application.Errors;

/// <summary>
/// Errores del módulo Streaming. La jerarquía es cerrada: cada mapeador enumera todos los casos y
/// uno nuevo sin tratar no compila.
/// </summary>
public closed record StreamingModuleError : IModuleError
{
    private StreamingModuleError(string message, Exception? cause = null)
    {
        Message = message;
        Cause = cause;
    }

    /// <inheritdoc />
    public string Message { get; }

    /// <inheritdoc />
    public Exception? Cause { get; }

    /// <summary>La cuenta de la sesión ya no existe.</summary>
    public sealed record UserNotFound() : StreamingModuleError("La cuenta ya no existe.");

    /// <summary>No hay una pista visible con ese código.</summary>
    public sealed record TrackNotFound() : StreamingModuleError("No se encontró la pista.");

    /// <summary>La pista existe, pero todavía no tiene un archivo de audio completo.</summary>
    public sealed record AudioNotAvailable() : StreamingModuleError("La pista no tiene audio disponible.");

    /// <summary>El usuario no tiene derecho a la pista completa (decisión 009).</summary>
    /// <param name="PreviewUrl">
    /// URL firmada de la vista previa, o <c>null</c> si la pista no tiene una. Es un secreto temporal: no se registra.
    /// </param>
    public sealed record PlaybackLocked(Uri? PreviewUrl)
        : StreamingModuleError("Necesitas una suscripción o comprar la pista o su álbum para escucharla completa.");

    /// <summary>Fallo de acceso a datos. La excepción solo se registra.</summary>
    public sealed record DataAccess(Exception Exception)
        : StreamingModuleError("No se pudo completar la operación.", Exception);
}
