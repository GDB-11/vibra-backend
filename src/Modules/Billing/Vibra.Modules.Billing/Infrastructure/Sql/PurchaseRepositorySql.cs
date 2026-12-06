namespace Vibra.Modules.Billing.Infrastructure.Sql;

internal static class PurchaseRepositorySql
{
    public const string ListItems =
        """SELECT "TrackId", "AlbumId" FROM billing."Purchase" WHERE "UserId" = @UserId""";

    public const string CursorExists =
        """
        SELECT EXISTS (SELECT 1 FROM billing."Purchase"
                       WHERE "PurchaseCode" = @After AND "UserId" = @UserId)
        """;

    public const string List =
        """
        SELECT "PurchaseCode", "ItemType", "TrackId", "AlbumId", "PriceCents", "Currency", "PurchasedAt"
        FROM billing."Purchase"
        WHERE "UserId" = @UserId
          AND (@After::uuid IS NULL OR ("PurchasedAt", "PurchaseId") <
               (SELECT c."PurchasedAt", c."PurchaseId" FROM billing."Purchase" c WHERE c."PurchaseCode" = @After))
        ORDER BY "PurchasedAt" DESC, "PurchaseId" DESC
        LIMIT @Take
        """;

    public const string CoversTrack =
        """
        SELECT EXISTS (SELECT 1 FROM billing."Purchase"
                       WHERE "UserId" = @UserId AND ("TrackId" = @TrackId OR "AlbumId" = @AlbumId))
        """;
}
