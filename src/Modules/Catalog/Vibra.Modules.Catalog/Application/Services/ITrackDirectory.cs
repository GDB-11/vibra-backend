using BindSharp;
using Vibra.Modules.Catalog.Application.Contracts;
using Vibra.Modules.Catalog.Application.Errors;

namespace Vibra.Modules.Catalog.Application.Services;

/// <summary>Entrega a otros módulos las pistas tal como las muestra el catálogo.</summary>
public interface ITrackDirectory
{
    /// <summary>
    /// Las pistas visibles (estado <c>Ready</c>) con esos identificadores internos, con el candado del
    /// usuario. Omite las que no existen o no están visibles. No hace una consulta por pista.
    /// </summary>
    Task<Result<IReadOnlyDictionary<long, TrackResponse>, CatalogModuleError>> MapTracksAsync(
        Guid userCode, IReadOnlyCollection<long> trackIds, CancellationToken cancellationToken);
}
