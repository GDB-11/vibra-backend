using BindSharp;
using Vibra.Modules.Catalog.Application.Contracts;
using Vibra.Modules.Catalog.Application.Errors;
using Vibra.Shared.Domain;

namespace Vibra.Modules.Catalog.Application.Services;

/// <summary>Lectura de pistas.</summary>
public interface ITrackService
{
    /// <summary>Lista las pistas, con <c>IsLocked</c> calculado para el usuario con ese código público.</summary>
    Task<Result<Page<TrackResponse>, CatalogModuleError>> ListAsync(
        Guid userCode, PageRequest page, CancellationToken cancellationToken);

    /// <summary>Lista las pistas de un álbum.</summary>
    Task<Result<Page<TrackResponse>, CatalogModuleError>> ListByAlbumAsync(
        Guid userCode, Guid albumCode, PageRequest page, CancellationToken cancellationToken);

    /// <summary>Devuelve una pista.</summary>
    Task<Result<TrackResponse, CatalogModuleError>> GetAsync(
        Guid userCode, Guid trackCode, CancellationToken cancellationToken);
}
