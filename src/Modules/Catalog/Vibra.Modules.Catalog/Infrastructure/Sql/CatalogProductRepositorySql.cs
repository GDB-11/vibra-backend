namespace Vibra.Modules.Catalog.Infrastructure.Sql;

internal static class CatalogProductRepositorySql
{
    // Solo lo visible: pistas Ready y álbumes con al menos una.
    public const string FindByStoreProductId =
        """
        SELECT 'Track' AS "Type", t."TrackId" AS "ItemId", t."PriceCents", t."Currency"
        FROM catalog."Track" t
        WHERE t."StoreProductId" = @StoreProductId AND t."Status" = 'Ready'
        UNION ALL
        SELECT 'Album', al."AlbumId", al."PriceCents", al."Currency"
        FROM catalog."Album" al
        WHERE al."StoreProductId" = @StoreProductId
          AND EXISTS (SELECT 1 FROM catalog."Track" t
                      WHERE t."AlbumId" = al."AlbumId" AND t."Status" = 'Ready')
        LIMIT 1
        """;
}
