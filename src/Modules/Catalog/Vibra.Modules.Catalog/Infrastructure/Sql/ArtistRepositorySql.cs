namespace Vibra.Modules.Catalog.Infrastructure.Sql;

internal static class ArtistRepositorySql
{
    // Visible: tiene un álbum con alguna pista Ready, o un crédito en una pista Ready.
    private const string Visible =
        """
        (EXISTS (SELECT 1 FROM catalog."Album" al
                       JOIN catalog."Track" t ON t."AlbumId" = al."AlbumId"
                       WHERE al."ArtistId" = a."ArtistId" AND t."Status" = 'Ready')
               OR EXISTS (SELECT 1 FROM catalog."TrackArtist" ta
                          JOIN catalog."Track" t ON t."TrackId" = ta."TrackId"
                          WHERE ta."ArtistId" = a."ArtistId" AND t."Status" = 'Ready'))

        """;

    private const string Select =
        """
        SELECT a."ArtistCode", a."Name", a."ImageKey"
        FROM catalog."Artist" a
        WHERE
        """ + " " + Visible;

    public const string CursorExists =
        """SELECT EXISTS (SELECT 1 FROM catalog."Artist" WHERE "ArtistCode" = @After)""";

    public const string List = Select +
        """
          AND (@After::uuid IS NULL OR (a."Name", a."ArtistCode") >
               (SELECT c."Name", c."ArtistCode" FROM catalog."Artist" c WHERE c."ArtistCode" = @After))
        ORDER BY a."Name", a."ArtistCode"
        LIMIT @Take
        """;

    public const string FeaturedCursorExists =
        """
        SELECT EXISTS (SELECT 1 FROM catalog."Artist" a WHERE a."ArtistCode" = @After AND
        """ + " " + Visible + ")";

    // Solo cuentan los álbumes visibles. Sin ninguno (solo créditos) la fecha es -infinity: van al final.
    public const string ListFeatured =
        """
        WITH featured AS (
            SELECT a."ArtistCode", a."Name", a."ImageKey",
                   COALESCE((SELECT max(al."ReleaseDate") FROM catalog."Album" al
                             WHERE al."ArtistId" = a."ArtistId"
                               AND EXISTS (SELECT 1 FROM catalog."Track" t
                                           WHERE t."AlbumId" = al."AlbumId" AND t."Status" = 'Ready')),
                            '-infinity'::date) AS "LatestRelease"
            FROM catalog."Artist" a
            WHERE
        """ + " " + Visible +
        """
        )
        SELECT "ArtistCode", "Name", "ImageKey"
        FROM featured
        WHERE @After::uuid IS NULL OR ("LatestRelease", "ArtistCode") <
              (SELECT c."LatestRelease", c."ArtistCode" FROM featured c WHERE c."ArtistCode" = @After)
        ORDER BY "LatestRelease" DESC, "ArtistCode" DESC
        LIMIT @Take
        """;

    public const string Find = Select + """  AND a."ArtistCode" = @ArtistCode""";

    public static readonly string SearchCursorExists =
        $"""
         SELECT EXISTS (SELECT 1 FROM catalog."Artist" c
                        WHERE c."ArtistCode" = @After AND {SearchSql.Matches("c.\"Name\"")})
         """;

    public static readonly string Search = Select +
        $"""
           AND {SearchSql.Matches("a.\"Name\"")}
           AND (@After::uuid IS NULL OR ({SearchSql.Rank("a.\"Name\"")}, a."Name", a."ArtistCode") >
                (SELECT {SearchSql.Rank("c.\"Name\"")}, c."Name", c."ArtistCode"
                 FROM catalog."Artist" c WHERE c."ArtistCode" = @After))
         ORDER BY {SearchSql.Rank("a.\"Name\"")}, a."Name", a."ArtistCode"
         LIMIT @Take
         """;
}
