using BindSharp;
using Vibra.Modules.Catalog.Application.Errors;

namespace Vibra.Modules.Catalog.Application.Services;

/// <summary>
/// Traduce identificadores internos a códigos públicos para otros módulos. No filtra por estado:
/// lo comprado se conserva aunque deje de estar visible.
/// </summary>
public interface ICatalogCodeLookup
{
    /// <summary>Códigos públicos de esas pistas. Omite los identificadores que no existen.</summary>
    Task<Result<IReadOnlyList<Guid>, CatalogModuleError>> FindTrackCodesAsync(
        IReadOnlyCollection<long> trackIds, CancellationToken cancellationToken);

    /// <summary>Códigos públicos de esos álbumes. Omite los identificadores que no existen.</summary>
    Task<Result<IReadOnlyList<Guid>, CatalogModuleError>> FindAlbumCodesAsync(
        IReadOnlyCollection<long> albumIds, CancellationToken cancellationToken);

    /// <summary>
    /// Código público de cada pista, por su identificador interno. Omite los identificadores que no existen.
    /// </summary>
    Task<Result<IReadOnlyDictionary<long, Guid>, CatalogModuleError>> MapTrackCodesAsync(
        IReadOnlyCollection<long> trackIds, CancellationToken cancellationToken);

    /// <summary>
    /// Código público de cada álbum, por su identificador interno. Omite los identificadores que no existen.
    /// </summary>
    Task<Result<IReadOnlyDictionary<long, Guid>, CatalogModuleError>> MapAlbumCodesAsync(
        IReadOnlyCollection<long> albumIds, CancellationToken cancellationToken);
}
