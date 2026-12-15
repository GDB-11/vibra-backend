namespace Vibra.Modules.Streaming.Application.Errors;

/// <summary>Errores del almacenamiento; cada operación tiene el suyo.</summary>
internal closed record StorageError(Exception Cause);

internal sealed record CreateUploadUrlFailed(Exception Exception) : StorageError(Exception);

internal sealed record FindUploadFailed(Exception Exception) : StorageError(Exception);

internal sealed record DownloadUploadFailed(Exception Exception) : StorageError(Exception);

internal sealed record UploadTrackFailed(Exception Exception) : StorageError(Exception);

internal sealed record UploadPreviewFailed(Exception Exception) : StorageError(Exception);

/// <summary>
/// No se pudo generar la vista previa. El FLAC ya se validó, así que se puede reintentar.
/// </summary>
internal sealed record PreviewEncodingFailed(Exception Exception);

/// <summary>Resultado negativo de inspeccionar un archivo.</summary>
internal closed record InspectionError;

/// <summary>El archivo no es un FLAC válido. El motivo se muestra al administrador.</summary>
internal sealed record InvalidFlac(string Reason) : InspectionError;

/// <summary>No se pudo inspeccionar (FFmpeg no disponible, tiempo agotado...). Se puede reintentar.</summary>
internal sealed record InspectionFailed(Exception Exception) : InspectionError;

/// <summary>Por qué un intento del worker no terminó.</summary>
internal closed record IngestFailure;

/// <summary>El archivo se rechaza: reintentar no cambia nada.</summary>
internal sealed record Rejected(string Reason) : IngestFailure;

/// <summary>Fallo de infraestructura: el trabajo se reintenta.</summary>
internal sealed record Interrupted(StreamingModuleError Error) : IngestFailure;
