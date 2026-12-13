namespace Vibra.Modules.Library.Infrastructure.Sql;

internal static class PlaylistRepositorySql
{
    private const string Columns =
        """
        p."PlaylistCode", p."Name",
        (SELECT count(*) FROM library."PlaylistTrack" pt WHERE pt."PlaylistId" = p."PlaylistId")::int
            AS "TrackCount"

        """;

    public const string CursorExists =
        """
        SELECT EXISTS (SELECT 1 FROM library."Playlist"
                       WHERE "PlaylistCode" = @After AND "UserId" = @UserId)
        """;

    // El identificador crece con cada lista nueva; CreatedAt es solo de auditoría.
    public const string List = "SELECT " + Columns +
        """
        FROM library."Playlist" p
        WHERE p."UserId" = @UserId
          AND (@After::uuid IS NULL OR p."PlaylistId" <
               (SELECT c."PlaylistId" FROM library."Playlist" c WHERE c."PlaylistCode" = @After))
        ORDER BY p."PlaylistId" DESC
        LIMIT @Take
        """;

    public const string Find = "SELECT " + Columns +
        """
        FROM library."Playlist" p
        WHERE p."PlaylistCode" = @PlaylistCode AND p."UserId" = @UserId
        """;

    public const string Create =
        """
        INSERT INTO library."Playlist" ("UserId", "Name") VALUES (@UserId, @Name)
        RETURNING "PlaylistCode", "Name", 0 AS "TrackCount"
        """;

    public const string Rename =
        """
        UPDATE library."Playlist" p SET "Name" = @Name
        WHERE p."PlaylistCode" = @PlaylistCode AND p."UserId" = @UserId
        RETURNING

        """ + Columns;

    public const string Delete =
        """DELETE FROM library."Playlist" WHERE "PlaylistCode" = @PlaylistCode AND "UserId" = @UserId""";
}
