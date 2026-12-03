using BindSharp;
using Vibra.Modules.Streaming.Application.Contracts;
using Vibra.Modules.Streaming.Application.Errors;

namespace Vibra.Modules.Streaming.Application.Services;

/// <summary>Acceso a la reproducción de pistas.</summary>
public interface IStreamService
{
    /// <summary>Devuelve la URL firmada de la pista completa.</summary>
    Task<Result<StreamResponse, StreamingModuleError>> GetStreamAsync(
        Guid userCode, Guid trackCode, CancellationToken cancellationToken);
}
