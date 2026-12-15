using BindSharp;
using Vibra.Modules.Streaming.Application.Errors;

namespace Vibra.Modules.Streaming.Application.Services;

/// <summary>Procesa los trabajos en cola (lado del worker).</summary>
public interface IIngestProcessor
{
    /// <summary>
    /// Procesa como mucho un trabajo. Devuelve <c>false</c> si no había ninguno. Un archivo rechazado
    /// es un resultado correcto; falla solo si la infraestructura impidió terminar.
    /// </summary>
    Task<Result<bool, StreamingModuleError>> ProcessNextAsync(CancellationToken cancellationToken);
}
