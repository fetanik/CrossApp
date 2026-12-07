using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Infrastructure.Persistence;

// dotnet ef інакше піднімає весь Api і зупиняється на app.Run().
// Фабрика читає той самий appsettings і той самий каталог src/Api, що й запуск API.
public sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        string apiDirectory = FindApiDirectory();
        string? connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__AppDb");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            connectionString = ReadAppDb(apiDirectory);
        }

        DbContextOptions<AppDbContext> options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(SqliteDatabasePath.Resolve(connectionString, apiDirectory))
            .Options;

        return new AppDbContext(options);
    }

    private static string ReadAppDb(string apiDirectory)
    {
        string? environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
        string? value = null;

        if (!string.IsNullOrWhiteSpace(environment))
        {
            value = ReadFromFile(Path.Combine(apiDirectory, $"appsettings.{environment}.json"));
        }

        value ??= ReadFromFile(Path.Combine(apiDirectory, "appsettings.json"));

        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException(
                "Не задано рядок підключення ConnectionStrings:AppDb.");
        }

        return value;
    }

    private static string? ReadFromFile(string path)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));

        if (!document.RootElement.TryGetProperty("ConnectionStrings", out JsonElement section) ||
            !section.TryGetProperty("AppDb", out JsonElement appDb))
        {
            return null;
        }

        return appDb.GetString();
    }

    private static string FindApiDirectory()
    {
        foreach (string start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
        {
            DirectoryInfo? dir = new DirectoryInfo(start);

            while (dir is not null)
            {
                string api = Path.Combine(dir.FullName, "src", "Api");
                if (File.Exists(Path.Combine(api, "appsettings.json")))
                {
                    return api;
                }

                if (File.Exists(Path.Combine(dir.FullName, "Api.csproj")) &&
                    File.Exists(Path.Combine(dir.FullName, "appsettings.json")))
                {
                    return dir.FullName;
                }

                dir = dir.Parent;
            }
        }

        throw new InvalidOperationException(
            "Не знайдено каталог src/Api з appsettings.json.");
    }
}
