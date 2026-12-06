namespace Vibra.Modules.Billing.Application.Errors;

/// <summary>Errores de los repositorios; cada operación tiene el suyo.</summary>
internal closed record RepositoryError;

/// <summary>La clave de idempotencia pertenece a otra solicitud.</summary>
internal sealed record IdempotencyKeyReused() : RepositoryError;

/// <summary>El usuario ya compró ese elemento.</summary>
internal sealed record PurchaseAlreadyExists() : RepositoryError;

/// <summary>El cursor no corresponde a ninguna compra del usuario.</summary>
internal sealed record UnknownPurchaseCursor() : RepositoryError;

/// <summary>Fallo inesperado de la base de datos.</summary>
internal closed record RepositoryFailure(Exception Cause) : RepositoryError;

internal sealed record ListPlansFailed(Exception Exception) : RepositoryFailure(Exception);

internal sealed record FindSubscriptionFailed(Exception Exception) : RepositoryFailure(Exception);

internal sealed record ListPurchasedItemsFailed(Exception Exception) : RepositoryFailure(Exception);

internal sealed record ListPurchasesFailed(Exception Exception) : RepositoryFailure(Exception);

internal sealed record CheckPurchaseFailed(Exception Exception) : RepositoryFailure(Exception);

internal sealed record RegisterPurchaseFailed(Exception Exception) : RepositoryFailure(Exception);

internal sealed record RegisterSubscriptionFailed(Exception Exception) : RepositoryFailure(Exception);

internal sealed record CancelSubscriptionFailed(Exception Exception) : RepositoryFailure(Exception);
