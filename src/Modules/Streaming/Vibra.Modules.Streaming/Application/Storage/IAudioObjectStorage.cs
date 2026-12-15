using BindSharp;
using Vibra.Modules.Streaming.Application.Errors;

namespace Vibra.Modules.Streaming.Application.Storage;

/// <summary>Objetos de <c>vibra-music</c> que usa la ingesta.</summary>
internal interface IAudioObjectStorage
{
    /// <summary>URL firmada para subir <c>uploads/{uploadKey}.flac</c> con <c>PUT</c>.</summary>
    Task<Result<UploadUrl, StorageError>> CreateUploadUrlAsync(Guid uploadKey, CancellationToken cancellationToken);

    /// <summary>Tamaño del archivo subido, o <c>null</c> si no existe.</summary>
    Task<Result<long?, StorageError>> FindUploadSizeAsync(Guid uploadKey, CancellationToken cancellationToken);

    /// <summary>Descarga el archivo subido, salvo que no exista o supere <paramref name="maxBytes"/>.</summary>
    Task<Result<DownloadOutcome, StorageError>> DownloadUploadAsync(
        Guid uploadKey, string destinationPath, long maxBytes, CancellationToken cancellationToken);

    /// <summary>Sube un FLAC validado a <c>tracks/{fileKey}.flac</c>.</summary>
    Task<Result<Unit, StorageError>> UploadTrackAsync(
        Guid fileKey, string sourcePath, CancellationToken cancellationToken);

    /// <summary>Sube una vista previa a <c>previews/{fileKey}.m4a</c>.</summary>
    Task<Result<Unit, StorageError>> UploadPreviewAsync(
        Guid fileKey, string sourcePath, CancellationToken cancellationToken);
}

/// <summary>URL de subida. Es un secreto temporal: no se registra.</summary>
internal sealed record UploadUrl(Uri Url, DateTimeOffset ExpiresAt);

internal enum DownloadOutcome
{
    Downloaded,
    Missing,
    TooLarge,
}
