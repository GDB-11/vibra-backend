namespace Vibra.Modules.History.Application.Errors;

/// <summary>Errores de los repositorios; cada operación tiene el suyo.</summary>
internal closed record RepositoryError;

/// <summary>El cursor no corresponde a ninguna reproducción del usuario.</summary>
internal sealed record UnknownCursor() : RepositoryError;

/// <summary>Fallo inesperado de la base de datos.</summary>
internal closed record RepositoryFailure(Exception Cause) : RepositoryError;

internal sealed record RecordPlayFailed(Exception Exception) : RepositoryFailure(Exception);

internal sealed record ListPlaysFailed(Exception Exception) : RepositoryFailure(Exception);
