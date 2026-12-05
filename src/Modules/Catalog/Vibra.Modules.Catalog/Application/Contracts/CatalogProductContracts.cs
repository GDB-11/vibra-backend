namespace Vibra.Modules.Catalog.Application.Contracts;

/// <summary>Qué se compra: una pista o un álbum.</summary>
public enum CatalogProductType
{
    /// <summary>Una pista.</summary>
    Track,

    /// <summary>Un álbum.</summary>
    Album,
}

/// <summary>
/// Producto del catálogo que se vende en la tienda. Es para otros módulos: <paramref name="ItemId"/>
/// es el identificador interno y nunca sale por la API.
/// </summary>
public sealed record CatalogProduct(CatalogProductType Type, long ItemId, int PriceCents, string Currency);
