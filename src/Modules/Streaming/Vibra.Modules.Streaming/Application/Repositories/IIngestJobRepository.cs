using BindSharp;
using Vibra.Modules.Streaming.Application.Errors;
using Vibra.Modules.Streaming.Domain;

namespace Vibra.Modules.Streaming.Application.Repositories;

internal interface IIngestJobRepository
{
    /// <summary>Crea un trabajo <c>AwaitingUpload</c>.</summary>
    Task<Result<IngestJob, RepositoryError>> CreateAsync(
        long trackId, Guid uploadKey, CancellationToken cancellationToken);

    Task<Result<IngestJob?, RepositoryError>> FindAsync(Guid jobCode, CancellationToken cancellationToken);

    /// <summary>
    /// Pasa a <c>Queued</c> un trabajo <c>AwaitingUpload</c> cuya pista no tiene audio completo.
    /// Devuelve <c>false</c> si no se cumple; falla con <see cref="ActiveIngestJobExists"/> si la pista
    /// ya tiene otro trabajo en curso.
    /// </summary>
    Task<Result<bool, RepositoryError>> QueueAsync(long jobId, CancellationToken cancellationToken);

    /// <summary>
    /// Toma el siguiente trabajo pendiente y lo marca <c>Processing</c>, o devuelve <c>null</c>.
    /// Dos workers nunca toman el mismo.
    /// </summary>
    /// <param name="staleBefore">Un trabajo en proceso desde antes de este instante está abandonado.</param>
    /// <param name="retryBefore">Un reintento espera hasta que su último inicio sea anterior.</param>
    Task<Result<IngestJob?, RepositoryError>> ClaimNextAsync(
        DateTimeOffset now,
        DateTimeOffset staleBefore,
        DateTimeOffset retryBefore,
        CancellationToken cancellationToken);

    // Los tres siguientes solo afectan al intento indicado: si otro worker retomó el trabajo, no hacen nada.

    Task<Result<Unit, RepositoryError>> SucceedAsync(IngestJob job, CancellationToken cancellationToken);

    Task<Result<Unit, RepositoryError>> RequeueAsync(IngestJob job, CancellationToken cancellationToken);

    Task<Result<Unit, RepositoryError>> FailAsync(
        IngestJob job, string errorMessage, CancellationToken cancellationToken);
}
