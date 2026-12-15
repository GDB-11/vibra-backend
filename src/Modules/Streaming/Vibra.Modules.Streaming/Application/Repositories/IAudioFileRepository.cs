using BindSharp;
using Vibra.Modules.Streaming.Application.Errors;

namespace Vibra.Modules.Streaming.Application.Repositories;

internal interface IAudioFileRepository
{
    /// <summary>Clave del archivo completo de la pista, o <c>null</c> si todavía no hay uno.</summary>
    Task<Result<Guid?, RepositoryError>> FindFullFileKeyAsync(long trackId, CancellationToken cancellationToken);

    /// <summary>Clave de la vista previa de la pista, o <c>null</c> si todavía no hay una.</summary>
    Task<Result<Guid?, RepositoryError>> FindPreviewFileKeyAsync(long trackId, CancellationToken cancellationToken);

    /// <summary>
    /// Registra a la vez el archivo completo y la vista previa de la pista, o ninguno; si un intento
    /// anterior dejó alguno, lo sustituye.
    /// </summary>
    Task<Result<Unit, RepositoryError>> SaveIngestedAsync(
        NewAudioFile full, NewAudioFile preview, CancellationToken cancellationToken);
}

/// <summary>Archivo que se acaba de subir.</summary>
/// <param name="BitDepth"><c>null</c> en la vista previa: AAC no tiene profundidad de bits.</param>
internal sealed record NewAudioFile(
    long TrackId,
    Guid FileKey,
    long SizeBytes,
    int DurationMs,
    int SampleRateHz,
    int? BitDepth,
    int Channels);
