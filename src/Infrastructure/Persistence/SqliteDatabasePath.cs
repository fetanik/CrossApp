using Microsoft.Data.Sqlite;

namespace Infrastructure.Persistence;

public static class SqliteDatabasePath
{
    public static string Resolve(string? connectionString, string contentRootPath)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Не задано рядок підключення ConnectionStrings:AppDb.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(contentRootPath);

        var builder = new SqliteConnectionStringBuilder(connectionString);
        string dataSource = builder.DataSource;

        if (!Path.IsPathRooted(dataSource))
        {
            dataSource = Path.Combine(contentRootPath, dataSource);
        }

        dataSource = Path.GetFullPath(dataSource);

        string? directory = Path.GetDirectoryName(dataSource);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        builder.DataSource = dataSource;
        return builder.ConnectionString;
    }
}
