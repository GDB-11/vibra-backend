using BindSharp;
using Vibra.Modules.Catalog.Application.Contracts;
using Vibra.Modules.Catalog.Application.Errors;
using Vibra.Shared.Domain;

namespace Vibra.Modules.Catalog.Application.Services;

/// <summary>Lectura de álbumes.</summary>
public interface IAlbumService
{
    /// <summary>Lista los álbumes, con <c>IsLocked</c> calculado para el usuario con ese código público.</summary>
    Task<Result<Page<AlbumResponse>, CatalogModuleError>> ListAsync(
        Guid userCode, PageRequest page, CancellationToken cancellationToken);

    /// <summary>Lista los álbumes del más reciente al más antiguo.</summary>
    Task<Result<Page<AlbumResponse>, CatalogModuleError>> ListNewReleasesAsync(
        Guid userCode, PageRequest page, CancellationToken cancellationToken);

    /// <summary>Lista los álbumes de un artista principal.</summary>
    Task<Result<Page<AlbumResponse>, CatalogModuleError>> ListByArtistAsync(
        Guid userCode, Guid artistCode, PageRequest page, CancellationToken cancellationToken);

    /// <summary>Devuelve un álbum.</summary>
    Task<Result<AlbumResponse, CatalogModuleError>> GetAsync(
        Guid userCode, Guid albumCode, CancellationToken cancellationToken);
}
