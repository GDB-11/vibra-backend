namespace Vibra.Modules.Identity.Application.Errors;

/// <summary>Único punto que traduce los errores de los repositorios.</summary>
internal static class RepositoryErrorTranslation
{
    public static IdentityModuleError ToModuleError(RepositoryError error) =>
        new IdentityModuleError.DataAccess(
            error.Cause ?? new InvalidOperationException($"Error inesperado: {error.GetType().Name}."));
}
