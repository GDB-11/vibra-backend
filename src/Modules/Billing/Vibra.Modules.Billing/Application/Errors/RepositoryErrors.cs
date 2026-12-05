namespace Vibra.Modules.Billing.Application.Errors;

/// <summary>Errores de los repositorios; cada operación tiene el suyo.</summary>
internal closed record RepositoryError(Exception Cause);

internal sealed record ListPlansFailed(Exception Exception) : RepositoryError(Exception);

internal sealed record FindSubscriptionFailed(Exception Exception) : RepositoryError(Exception);

internal sealed record ListPurchasedItemsFailed(Exception Exception) : RepositoryError(Exception);

internal sealed record CheckPurchaseFailed(Exception Exception) : RepositoryError(Exception);
