namespace Vibra.Modules.Streaming.Infrastructure.Sql;

internal static class IngestJobRepositorySql
{
    private const string Columns =
        """
        "IngestJobId", "IngestJobCode", "TrackId", "UploadKey", "Status", "ErrorMessage", "AttemptCount"
        """;

    public const string Create =
        $"""
         INSERT INTO streaming."IngestJob" ("TrackId", "UploadKey", "Status")
         VALUES (@TrackId, @UploadKey, 'AwaitingUpload')
         RETURNING {Columns}
         """;

    public const string Find =
        $"""SELECT {Columns} FROM streaming."IngestJob" WHERE "IngestJobCode" = @JobCode""";

    public const string Queue =
        """
        UPDATE streaming."IngestJob" j SET "Status" = 'Queued'
        WHERE j."IngestJobId" = @JobId AND j."Status" = 'AwaitingUpload'
          AND NOT EXISTS (SELECT 1 FROM streaming."AudioFile" a
                          WHERE a."TrackId" = j."TrackId" AND a."Kind" = 'Full')
        """;

    public const string ClaimNext =
        $"""
         UPDATE streaming."IngestJob"
         SET "Status" = 'Processing', "StartedAt" = @Now, "AttemptCount" = "AttemptCount" + 1
         WHERE "IngestJobId" = (
             SELECT "IngestJobId" FROM streaming."IngestJob"
             WHERE ("Status" = 'Queued' AND ("StartedAt" IS NULL OR "StartedAt" <= @RetryBefore))
                OR ("Status" = 'Processing' AND "StartedAt" <= @StaleBefore)
             ORDER BY "IngestJobId"
             FOR UPDATE SKIP LOCKED
             LIMIT 1)
         RETURNING {Columns}
         """;

    private const string CurrentAttempt =
        """
         WHERE "IngestJobId" = @IngestJobId AND "Status" = 'Processing' AND "AttemptCount" = @AttemptCount
        """;

    public const string Succeed =
        """UPDATE streaming."IngestJob" SET "Status" = 'Succeeded'""" + CurrentAttempt;

    public const string Requeue =
        """UPDATE streaming."IngestJob" SET "Status" = 'Queued'""" + CurrentAttempt;

    public const string Fail =
        """UPDATE streaming."IngestJob" SET "Status" = 'Failed', "ErrorMessage" = @ErrorMessage""" + CurrentAttempt;
}
