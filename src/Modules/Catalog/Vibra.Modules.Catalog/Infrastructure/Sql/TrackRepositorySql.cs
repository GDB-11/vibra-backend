namespace Vibra.Modules.Catalog.Infrastructure.Sql;

internal static class TrackRepositorySql
{
    private const string Select =
        """
        SELECT t."TrackCode", t."Title", al."AlbumCode", al."Title" AS "AlbumTitle", al."CoverKey",
               t."DiscNumber", t."TrackNumber", t."DurationMs", t."PriceCents", t."Currency", t."StoreProductId"
        FROM catalog."Track" t
        JOIN catalog."Album" al ON al."AlbumId" = t."AlbumId"
        WHERE t."Status" = 'Ready'

        """;

    public const string CursorExists =
        """SELECT EXISTS (SELECT 1 FROM catalog."Track" WHERE "TrackCode" = @After)""";

    public const string AlbumCursorExists =
        """
        SELECT EXISTS (SELECT 1 FROM catalog."Track" t
                       JOIN catalog."Album" al ON al."AlbumId" = t."AlbumId"
                       WHERE t."TrackCode" = @After AND al."AlbumCode" = @AlbumCode)
        """;

    public const string List = Select +
        """
          AND (@After::uuid IS NULL OR (t."Title", t."TrackCode") >
               (SELECT c."Title", c."TrackCode" FROM catalog."Track" c WHERE c."TrackCode" = @After))
        ORDER BY t."Title", t."TrackCode"
        LIMIT @Take
        """;

    // (disco, número) es único dentro de un álbum.
    public const string ListByAlbum = Select +
        """
          AND al."AlbumCode" = @AlbumCode
          AND (@After::uuid IS NULL OR (t."DiscNumber", t."TrackNumber") >
               (SELECT c."DiscNumber", c."TrackNumber" FROM catalog."Track" c WHERE c."TrackCode" = @After))
        ORDER BY t."DiscNumber", t."TrackNumber"
        LIMIT @Take
        """;

    public const string Find = Select + """  AND t."TrackCode" = @TrackCode""";

    public const string ListByCodes = Select + """  AND t."TrackCode" = ANY(@TrackCodes)""";

    public const string FindReadyTrackId =
        """SELECT "TrackId" FROM catalog."Track" WHERE "TrackCode" = @TrackCode AND "Status" = 'Ready'""";

    public const string FindTrackId =
        """SELECT "TrackId" FROM catalog."Track" WHERE "TrackCode" = @TrackCode""";

    public const string FindAlbumId =
        """SELECT "AlbumId" FROM catalog."Track" WHERE "TrackId" = @TrackId""";

    public const string Publish =
        """
        UPDATE catalog."Track" SET "Status" = 'Ready', "DurationMs" = @DurationMs WHERE "TrackId" = @TrackId
        """;

    public const string Credits =
        """
        SELECT t."TrackCode", ar."ArtistCode", ar."Name", ar."ImageKey"
        FROM catalog."TrackArtist" ta
        JOIN catalog."Track" t ON t."TrackId" = ta."TrackId"
        JOIN catalog."Artist" ar ON ar."ArtistId" = ta."ArtistId"
        WHERE t."TrackCode" = ANY(@TrackCodes)
        ORDER BY ta."Position", ta."TrackArtistId"
        """;

    public static readonly string SearchCursorExists =
        $"""
         SELECT EXISTS (SELECT 1 FROM catalog."Track" c
                        WHERE c."TrackCode" = @After AND {SearchSql.Matches("c.\"Title\"")})
         """;

    public static readonly string Search = Select +
        $"""
           AND {SearchSql.Matches("t.\"Title\"")}
           AND (@After::uuid IS NULL OR ({SearchSql.Rank("t.\"Title\"")}, t."Title", t."TrackCode") >
                (SELECT {SearchSql.Rank("c.\"Title\"")}, c."Title", c."TrackCode"
                 FROM catalog."Track" c WHERE c."TrackCode" = @After))
         ORDER BY {SearchSql.Rank("t.\"Title\"")}, t."Title", t."TrackCode"
         LIMIT @Take
         """;
}
