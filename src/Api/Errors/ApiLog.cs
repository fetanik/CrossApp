namespace Api.Errors;

internal static partial class ApiLog
{
    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "Файл бази SQLite: {Path}")]
    public static partial void SqliteDatabase(ILogger logger, string path);
}
