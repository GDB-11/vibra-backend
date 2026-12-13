namespace Vibra.Modules.Library.Infrastructure.Sql;

internal static class PlaylistTrackRepositorySql
{
    public const string FindPlaylist =
        """
        SELECT "PlaylistId" FROM library."Playlist"
        WHERE "PlaylistCode" = @PlaylistCode AND "UserId" = @UserId
        """;

    public const string LockPlaylist = FindPlaylist + " FOR UPDATE";

    public const string CursorExists =
        """
        SELECT EXISTS (SELECT 1 FROM library."PlaylistTrack"
                       WHERE "PlaylistTrackCode" = @After AND "PlaylistId" = @PlaylistId)
        """;

    // La posición no es única: el identificador desempata.
    public const string List =
        """
        SELECT "PlaylistTrackCode", "TrackId"
        FROM library."PlaylistTrack"
        WHERE "PlaylistId" = @PlaylistId
          AND (@After::uuid IS NULL OR ("Position", "PlaylistTrackId") >
               (SELECT c."Position", c."PlaylistTrackId" FROM library."PlaylistTrack" c
                WHERE c."PlaylistTrackCode" = @After))
        ORDER BY "Position", "PlaylistTrackId"
        LIMIT @Take
        """;

    public const string Count =
        """SELECT count(*)::int FROM library."PlaylistTrack" WHERE "PlaylistId" = @PlaylistId""";

    public const string Append =
        """
        INSERT INTO library."PlaylistTrack" ("PlaylistId", "TrackId", "Position")
        SELECT @PlaylistId, @TrackId, COALESCE(MAX("Position"), -1) + 1
        FROM library."PlaylistTrack" WHERE "PlaylistId" = @PlaylistId
        RETURNING "PlaylistTrackCode", "TrackId"
        """;

    public const string OrderedCodes =
        """
        SELECT "PlaylistTrackCode" FROM library."PlaylistTrack"
        WHERE "PlaylistId" = @PlaylistId
        ORDER BY "Position", "PlaylistTrackId"
        """;

    // Solo escribe las entradas que cambian de posición.
    public const string Reorder =
        """
        UPDATE library."PlaylistTrack" t SET "Position" = (v.ordinality - 1)::int
        FROM unnest(@Codes) WITH ORDINALITY AS v(code, ordinality)
        WHERE t."PlaylistTrackCode" = v.code AND t."PlaylistId" = @PlaylistId
          AND t."Position" <> v.ordinality - 1
        """;

    public const string Remove =
        """
        DELETE FROM library."PlaylistTrack"
        WHERE "PlaylistTrackCode" = @EntryCode AND "PlaylistId" = @PlaylistId
        """;
}
