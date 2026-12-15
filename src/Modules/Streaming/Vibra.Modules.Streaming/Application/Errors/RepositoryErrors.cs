namespace Vibra.Modules.Streaming.Application.Errors;

/// <summary>Errores de los repositorios; cada operación tiene el suyo.</summary>
internal closed record RepositoryError(Exception? Cause);

internal sealed record FindFullAudioFileFailed(Exception Exception) : RepositoryError(Exception);

internal sealed record FindPreviewAudioFileFailed(Exception Exception) : RepositoryError(Exception);

internal sealed record SaveFullAudioFileFailed(Exception Exception) : RepositoryError(Exception);

internal sealed record CreateIngestJobFailed(Exception Exception) : RepositoryError(Exception);

internal sealed record FindIngestJobFailed(Exception Exception) : RepositoryError(Exception);

internal sealed record QueueIngestJobFailed(Exception Exception) : RepositoryError(Exception);

/// <summary>Ya hay un trabajo en cola o en proceso para la pista.</summary>
internal sealed record ActiveIngestJobExists(Exception Exception) : RepositoryError(Exception);

internal sealed record ClaimIngestJobFailed(Exception Exception) : RepositoryError(Exception);

internal sealed record SucceedIngestJobFailed(Exception Exception) : RepositoryError(Exception);

internal sealed record RequeueIngestJobFailed(Exception Exception) : RepositoryError(Exception);

internal sealed record FailIngestJobFailed(Exception Exception) : RepositoryError(Exception);
