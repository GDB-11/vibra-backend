using Vibra.Modules.Catalog.Application.Errors;

namespace Vibra.Modules.Streaming.Application.Errors;

/// <summary>Único punto que traduce los errores de los repositorios y de Catalog.</summary>
internal static class ErrorTranslation
{
    public static StreamingModuleError ToModuleError(RepositoryError error) =>
        new StreamingModuleError.DataAccess(
            error.Cause ?? new InvalidOperationException($"Error inesperado: {error.GetType().Name}."));

    public static StreamingModuleError ToModuleError(CatalogModuleError error) =>
        error switch
        {
            CatalogModuleError.TrackNotFound => new StreamingModuleError.TrackNotFound(),
            CatalogModuleError.DataAccess dataAccess => new StreamingModuleError.DataAccess(dataAccess.Exception),
            // La búsqueda de una pista no produce estos casos.
            CatalogModuleError.ArtistNotFound or CatalogModuleError.AlbumNotFound
                or CatalogModuleError.InvalidCursor =>
                new StreamingModuleError.DataAccess(
                    new InvalidOperationException($"Error inesperado de Catalog: {error.GetType().Name}.")),
        };
}
