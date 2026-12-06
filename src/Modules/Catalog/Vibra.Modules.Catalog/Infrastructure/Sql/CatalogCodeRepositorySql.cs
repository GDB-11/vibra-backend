namespace Vibra.Modules.Catalog.Infrastructure.Sql;

internal static class CatalogCodeRepositorySql
{
    public const string Tracks =
        """SELECT "TrackCode" FROM catalog."Track" WHERE "TrackId" = ANY(@Ids) ORDER BY "TrackId" """;

    public const string Albums =
        """SELECT "AlbumCode" FROM catalog."Album" WHERE "AlbumId" = ANY(@Ids) ORDER BY "AlbumId" """;

    public const string TrackPairs =
        """SELECT "TrackId" AS "Id", "TrackCode" AS "Code" FROM catalog."Track" WHERE "TrackId" = ANY(@Ids)""";

    public const string AlbumPairs =
        """SELECT "AlbumId" AS "Id", "AlbumCode" AS "Code" FROM catalog."Album" WHERE "AlbumId" = ANY(@Ids)""";
}
