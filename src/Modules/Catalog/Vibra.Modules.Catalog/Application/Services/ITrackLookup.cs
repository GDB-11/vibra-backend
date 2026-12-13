using BindSharp;
using Vibra.Modules.Catalog.Application.Errors;

namespace Vibra.Modules.Catalog.Application.Services;

/// <summary>
/// Resuelve identificadores de pistas para otros módulos. El identificador interno solo
/// circula dentro del backend y nunca sale por la API.
/// </summary>
public interface ITrackLookup
{
    /// <summary>Devuelve el identificador interno de una pista visible (estado <c>Ready</c>).</summary>
    Task<Result<long, CatalogModuleError>> FindReadyTrackIdAsync(Guid trackCode, CancellationToken cancellationToken);

    /// <summary>
    /// Devuelve el identificador interno de una pista en cualquier estado: para lo que el usuario ya guardó.
    /// </summary>
    Task<Result<long, CatalogModuleError>> FindTrackIdAsync(Guid trackCode, CancellationToken cancellationToken);

    /// <summary>Devuelve el identificador interno del álbum de una pista, en cualquier estado.</summary>
    Task<Result<long, CatalogModuleError>> FindAlbumIdAsync(long trackId, CancellationToken cancellationToken);
}
