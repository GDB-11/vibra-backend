namespace Vibra.Modules.Streaming.Infrastructure.Sql;

internal static class AudioFileRepositorySql
{
    public const string FindFullFileKey =
        """SELECT "FileKey" FROM streaming."AudioFile" WHERE "TrackId" = @TrackId AND "Kind" = 'Full'""";

    public const string FindPreviewFileKey =
        """SELECT "FileKey" FROM streaming."AudioFile" WHERE "TrackId" = @TrackId AND "Kind" = 'Preview'""";

    public const string SaveFull =
        """
        INSERT INTO streaming."AudioFile"
            ("TrackId", "Kind", "FileKey", "SizeBytes", "DurationMs", "SampleRateHz", "BitDepth", "Channels")
        VALUES (@TrackId, 'Full', @FileKey, @SizeBytes, @DurationMs, @SampleRateHz, @BitDepth, @Channels)
        ON CONFLICT ("TrackId", "Kind") DO UPDATE
        SET "FileKey" = EXCLUDED."FileKey", "SizeBytes" = EXCLUDED."SizeBytes",
            "DurationMs" = EXCLUDED."DurationMs", "SampleRateHz" = EXCLUDED."SampleRateHz",
            "BitDepth" = EXCLUDED."BitDepth", "Channels" = EXCLUDED."Channels"
        """;
}
