namespace Vibra.Modules.Billing.Application.Errors;

/// <summary>Errores de los repositorios; cada operación tiene el suyo.</summary>
internal closed record RepositoryError(Exception Cause);

internal sealed record ListPlansFailed(Exception Exception) : RepositoryError(Exception);
