namespace Vibra.Modules.Catalog.Infrastructure.Sql;

internal static class CatalogCodeRepositorySql
{
    public const string Tracks =
        """SELECT "TrackCode" FROM catalog."Track" WHERE "TrackId" = ANY(@Ids) ORDER BY "TrackId" """;

    public const string Albums =
        """SELECT "AlbumCode" FROM catalog."Album" WHERE "AlbumId" = ANY(@Ids) ORDER BY "AlbumId" """;
}
