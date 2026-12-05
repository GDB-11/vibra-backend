namespace Vibra.Modules.Streaming.Infrastructure.Sql;

internal static class AudioFileRepositorySql
{
    public const string FindFullFileKey =
        """SELECT "FileKey" FROM streaming."AudioFile" WHERE "TrackId" = @TrackId AND "Kind" = 'Full'""";

    public const string FindPreviewFileKey =
        """SELECT "FileKey" FROM streaming."AudioFile" WHERE "TrackId" = @TrackId AND "Kind" = 'Preview'""";
}
