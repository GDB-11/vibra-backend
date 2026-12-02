namespace Vibra.Modules.Streaming.Application.Errors;

/// <summary>Errores de los repositorios; cada operación tiene el suyo.</summary>
internal closed record RepositoryError(Exception? Cause);

internal sealed record FindFullAudioFileFailed(Exception Exception) : RepositoryError(Exception);
