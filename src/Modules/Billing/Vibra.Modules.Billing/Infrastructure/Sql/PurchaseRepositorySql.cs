namespace Vibra.Modules.Billing.Infrastructure.Sql;

internal static class PurchaseRepositorySql
{
    public const string ListItems =
        """SELECT "TrackId", "AlbumId" FROM billing."Purchase" WHERE "UserId" = @UserId""";

    public const string CoversTrack =
        """
        SELECT EXISTS (SELECT 1 FROM billing."Purchase"
                       WHERE "UserId" = @UserId AND ("TrackId" = @TrackId OR "AlbumId" = @AlbumId))
        """;
}
