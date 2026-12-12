using Vibra.Modules.Catalog.Application.Contracts;

namespace Vibra.Modules.Catalog.Application.Storage;

internal interface IImageUrlBuilder
{
    /// <summary>URL de la portada en cada ancho; <c>null</c> sin portada o sin CDN configurado.</summary>
    IReadOnlyList<CoverImage>? Cover(Guid? coverKey);

    /// <summary>URL de la imagen del artista en cada ancho; <c>null</c> sin imagen o sin CDN configurado.</summary>
    IReadOnlyList<CoverImage>? Artist(Guid? imageKey);
}
