using BindSharp;
using Vibra.Modules.Streaming.Application.Errors;

namespace Vibra.Modules.Streaming.Application.Repositories;

internal interface IAudioFileRepository
{
    /// <summary>Clave del archivo completo de la pista, o <c>null</c> si todavía no hay uno.</summary>
    Task<Result<Guid?, RepositoryError>> FindFullFileKeyAsync(long trackId, CancellationToken cancellationToken);
}
