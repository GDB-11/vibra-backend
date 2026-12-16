using BindSharp;
using Vibra.Modules.Streaming.Application.Contracts;
using Vibra.Modules.Streaming.Application.Errors;

namespace Vibra.Modules.Streaming.Application.Services;

/// <summary>Acceso a la reproducción de pistas.</summary>
public interface IStreamService
{
    /// <summary>
    /// Devuelve la URL firmada de la pista completa si el usuario tiene derecho a ella; si no, falla con
    /// <see cref="StreamingModuleError.PlaybackLocked"/> y la vista previa.
    /// </summary>
    Task<Result<StreamResponse, StreamingModuleError>> GetStreamAsync(
        Guid userCode, Guid trackCode, CancellationToken cancellationToken);

    /// <summary>
    /// Devuelve la URL firmada de la pista completa junto con la duración del derecho; sin derecho, falla
    /// con <see cref="StreamingModuleError.DownloadLocked"/>.
    /// </summary>
    Task<Result<DownloadResponse, StreamingModuleError>> GetDownloadAsync(
        Guid userCode, Guid trackCode, CancellationToken cancellationToken);
}
