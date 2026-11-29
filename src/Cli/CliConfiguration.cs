using Core.Configuration;
using Microsoft.Extensions.Configuration;

namespace Cli;

public sealed record LoadedAppConfig(
    AppOptions Options,
    string ApiKeyReport);

public static class CliConfiguration
{
    public const string LegacyDataPathVariable = "CROSSAPP_DATA_PATH";

    public static LoadedAppConfig Load(
        string[] args,
        string? contentRoot = null,
        bool includeUserSecrets = true)
    {
        ArgumentNullException.ThrowIfNull(args);

        string root = string.IsNullOrWhiteSpace(contentRoot)
            ? AppContext.BaseDirectory
            : Path.GetFullPath(contentRoot);

        string environmentName = ReadEnvironmentName(root);

        var builder = new ConfigurationBuilder()
            .SetBasePath(root)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
            .AddJsonFile(
                $"appsettings.{environmentName}.json",
                optional: true,
                reloadOnChange: false);

        if (includeUserSecrets)
        {
            builder.AddUserSecrets(typeof(CliConfiguration).Assembly, optional: true);
        }

        string? legacyDataPath = Environment.GetEnvironmentVariable(LegacyDataPathVariable);

        if (!string.IsNullOrWhiteSpace(legacyDataPath))
        {
            builder.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Storage:DataPath"] = legacyDataPath
            });
        }

        builder.AddEnvironmentVariables(prefix: "CROSSAPP_");

        builder.AddCommandLine(
            ExtractDataPathArgs(args),
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["--data-path"] = "Storage:DataPath"
            });

        IConfigurationRoot config = builder.Build();
        AppOptions options = config.Get<AppOptions>() ?? new AppOptions();
        Normalize(options);

        return new LoadedAppConfig(options, DescribeApiKey(config["Integration:ApiKey"]));
    }

    public static string DescribeApiKey(string? apiKey)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return "ApiKey: не заданий";
        }

        return $"ApiKey: присутній, довжина {apiKey.Length}";
    }

    private static void Normalize(AppOptions options)
    {
        options.Storage ??= new StorageOptions();
        options.Logging ??= new LoggingOptions();
        options.Library ??= new LibraryOptions();

        options.EnvironmentName = string.IsNullOrWhiteSpace(options.EnvironmentName)
            ? "Development"
            : options.EnvironmentName.Trim();

        options.Storage.DataPath = options.Storage.DataPath?.Trim() ?? "";
        options.Storage.FileName = options.Storage.FileName?.Trim() ?? "";
        options.Storage.Format = (options.Storage.Format ?? "").Trim().ToLowerInvariant();

        options.Logging.MinimumLevel = string.IsNullOrWhiteSpace(options.Logging.MinimumLevel)
            ? "Information"
            : options.Logging.MinimumLevel.Trim();
    }

    private static string ReadEnvironmentName(string root)
    {
        IConfiguration bootstrap = new ConfigurationBuilder()
            .SetBasePath(root)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
            .AddEnvironmentVariables(prefix: "CROSSAPP_")
            .Build();

        string? name = bootstrap["EnvironmentName"];

        return string.IsNullOrWhiteSpace(name)
            ? "Development"
            : name.Trim();
    }

    internal static string[] ExtractDataPathArgs(string[] args)
    {
        var result = new List<string>();

        for (int i = 0; i < args.Length; i++)
        {
            string arg = args[i];

            if (arg.StartsWith("--data-path=", StringComparison.OrdinalIgnoreCase))
            {
                result.Add("--data-path=" + arg["--data-path=".Length..]);
                continue;
            }

            if (arg.Equals("--data-path", StringComparison.OrdinalIgnoreCase))
            {
                result.Add("--data-path");

                if (i + 1 < args.Length)
                {
                    result.Add(args[++i]);
                }
            }
        }

        return result.ToArray();
    }
}
