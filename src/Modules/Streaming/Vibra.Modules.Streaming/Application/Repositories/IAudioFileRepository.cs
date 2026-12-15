using BindSharp;
using Vibra.Modules.Streaming.Application.Errors;

namespace Vibra.Modules.Streaming.Application.Repositories;

internal interface IAudioFileRepository
{
    /// <summary>Clave del archivo completo de la pista, o <c>null</c> si todavía no hay uno.</summary>
    Task<Result<Guid?, RepositoryError>> FindFullFileKeyAsync(long trackId, CancellationToken cancellationToken);

    /// <summary>Clave de la vista previa de la pista, o <c>null</c> si todavía no hay una.</summary>
    Task<Result<Guid?, RepositoryError>> FindPreviewFileKeyAsync(long trackId, CancellationToken cancellationToken);

    /// <summary>Registra el archivo completo de la pista; si un intento anterior dejó uno, lo sustituye.</summary>
    Task<Result<Unit, RepositoryError>> SaveFullAsync(NewAudioFile file, CancellationToken cancellationToken);
}

/// <summary>Archivo completo que se acaba de subir.</summary>
internal sealed record NewAudioFile(
    long TrackId,
    Guid FileKey,
    long SizeBytes,
    int DurationMs,
    int SampleRateHz,
    int BitDepth,
    int Channels);
