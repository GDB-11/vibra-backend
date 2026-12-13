namespace Vibra.Modules.History.Infrastructure.Sql;

internal static class PlayEventRepositorySql
{
    public const string Record =
        """
        INSERT INTO history."PlayEvent" ("UserId", "TrackId", "PlayedAt", "PlayedMs")
        VALUES (@UserId, @TrackId, @PlayedAt, @PlayedMs)
        """;

    public const string CursorExists =
        """
        SELECT EXISTS (SELECT 1 FROM history."PlayEvent"
                       WHERE "PlayEventCode" = @After AND "UserId" = @UserId)
        """;

    public const string List =
        """
        SELECT "PlayEventCode", "TrackId", "PlayedAt", "PlayedMs"
        FROM history."PlayEvent"
        WHERE "UserId" = @UserId
          AND (@After::uuid IS NULL OR ("PlayedAt", "PlayEventId") <
               (SELECT c."PlayedAt", c."PlayEventId" FROM history."PlayEvent" c WHERE c."PlayEventCode" = @After))
        ORDER BY "PlayedAt" DESC, "PlayEventId" DESC
        LIMIT @Take
        """;
}
