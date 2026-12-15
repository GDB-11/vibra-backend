using BindSharp;
using Vibra.Modules.Streaming.Application.Contracts;
using Vibra.Modules.Streaming.Application.Errors;

namespace Vibra.Modules.Streaming.Application.Services;

/// <summary>Alta y seguimiento de los trabajos de ingesta (lado de la API).</summary>
public interface IIngestService
{
    /// <summary>Crea un trabajo para una pista sin audio y firma la URL de subida.</summary>
    Task<Result<CreateIngestJobResponse, StreamingModuleError>> CreateAsync(
        CreateIngestJobRequest request, CancellationToken cancellationToken);

    /// <summary>
    /// Confirma la subida y deja el trabajo en cola. Repetirlo devuelve el trabajo como esté, salvo
    /// que haya fallado.
    /// </summary>
    Task<Result<IngestJobResponse, StreamingModuleError>> CompleteUploadAsync(
        Guid jobCode, CancellationToken cancellationToken);

    Task<Result<IngestJobResponse, StreamingModuleError>> GetAsync(Guid jobCode, CancellationToken cancellationToken);
}
