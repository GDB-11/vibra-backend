namespace Vibra.Modules.Library.Infrastructure.Sql;

internal static class TrackLikeRepositorySql
{
    public const string CursorExists =
        """
        SELECT EXISTS (SELECT 1 FROM library."TrackLike"
                       WHERE "UserId" = @UserId AND "TrackId" = @AfterTrackId)
        """;

    public const string List =
        """
        SELECT "TrackId" FROM library."TrackLike"
        WHERE "UserId" = @UserId
          AND (@AfterTrackId::bigint IS NULL OR "TrackLikeId" <
               (SELECT c."TrackLikeId" FROM library."TrackLike" c
                WHERE c."UserId" = @UserId AND c."TrackId" = @AfterTrackId))
        ORDER BY "TrackLikeId" DESC
        LIMIT @Take
        """;

    public const string Add =
        """
        INSERT INTO library."TrackLike" ("UserId", "TrackId") VALUES (@UserId, @TrackId)
        ON CONFLICT ("UserId", "TrackId") DO NOTHING
        """;

    public const string Remove =
        """DELETE FROM library."TrackLike" WHERE "UserId" = @UserId AND "TrackId" = @TrackId""";
}
