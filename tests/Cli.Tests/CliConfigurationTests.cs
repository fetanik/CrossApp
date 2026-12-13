namespace Cli.Tests;

[Collection("cli-env")]
public class CliConfigurationTests
{
    [Fact]
    public void LaterSources_OverrideDataPath_AndCommandLineWins()
    {
        using var temp = new TempDirectory();
        using var env = new CrossAppEnvironmentScope();
        WriteConfigs(temp.Path);

        LoadedAppConfig fromFiles = CliConfiguration.Load([], temp.Path, includeUserSecrets: false);
        Assert.Equal("from-development", fromFiles.Options.Storage.DataPath);
        Assert.Equal("Debug", fromFiles.Options.Logging.MinimumLevel);
        Assert.Equal("ApiKey: не заданий", fromFiles.ApiKeyReport);

        CrossAppEnvironmentScope.Set(CliConfiguration.LegacyDataPathVariable, "from-legacy");
        LoadedAppConfig fromLegacy = CliConfiguration.Load([], temp.Path, includeUserSecrets: false);
        Assert.Equal("from-legacy", fromLegacy.Options.Storage.DataPath);

        CrossAppEnvironmentScope.Set("CROSSAPP_Storage__DataPath", "from-prefix");
        LoadedAppConfig fromPrefix = CliConfiguration.Load([], temp.Path, includeUserSecrets: false);
        Assert.Equal("from-prefix", fromPrefix.Options.Storage.DataPath);

        LoadedAppConfig fromArgs = CliConfiguration.Load(
            ["export", "--data-path=from-arg"],
            temp.Path,
            includeUserSecrets: false);
        Assert.Equal("from-arg", fromArgs.Options.Storage.DataPath);

        LoadedAppConfig spaced = CliConfiguration.Load(
            ["import", "--file", "--cache", "--data-path", "from-space"],
            temp.Path,
            includeUserSecrets: false);
        Assert.Equal("from-space", spaced.Options.Storage.DataPath);
    }

    [Fact]
    public void EnvironmentName_SelectsProductionFile()
    {
        using var temp = new TempDirectory();
        using var env = new CrossAppEnvironmentScope();
        WriteConfigs(temp.Path);

        CrossAppEnvironmentScope.Set("CROSSAPP_EnvironmentName", "Production");

        LoadedAppConfig loaded = CliConfiguration.Load([], temp.Path, includeUserSecrets: false);

        Assert.Equal("Production", loaded.Options.EnvironmentName);
        Assert.Equal("Warning", loaded.Options.Logging.MinimumLevel);
        Assert.Equal("from-json", loaded.Options.Storage.DataPath);
    }

    [Fact]
    public void ApiKeyOverride_ReportsLengthWithoutValue()
    {
        using var temp = new TempDirectory();
        using var env = new CrossAppEnvironmentScope();
        WriteConfigs(temp.Path);
        const string secret = "super-secret-value";
        CrossAppEnvironmentScope.Set("CROSSAPP_Integration__ApiKey", secret);

        LoadedAppConfig loaded = CliConfiguration.Load(
            ["export"],
            temp.Path,
            includeUserSecrets: false);

        Assert.Equal($"ApiKey: присутній, довжина {secret.Length}", loaded.ApiKeyReport);
        Assert.DoesNotContain(secret, loaded.ApiKeyReport, StringComparison.Ordinal);
    }

    [Fact]
    public void PositionalCommandsAndCliFlags_DoNotBreakParser()
    {
        using var temp = new TempDirectory();
        using var env = new CrossAppEnvironmentScope();
        WriteConfigs(temp.Path);

        LoadedAppConfig loaded = CliConfiguration.Load(
            ["--import", "data/demo-import.json", "--timeout-ms", "200", "--cache"],
            temp.Path,
            includeUserSecrets: false);

        Assert.Equal("from-development", loaded.Options.Storage.DataPath);
    }

    private static void WriteConfigs(string root)
    {
        File.WriteAllText(
            Path.Combine(root, "appsettings.json"),
            """
            {
              "EnvironmentName": "Development",
              "Storage": {
                "DataPath": "from-json",
                "FileName": "library.json",
                "Format": "json"
              },
              "Logging": { "MinimumLevel": "Information" },
              "Library": { "LoanDays": 14 }
            }
            """);

        File.WriteAllText(
            Path.Combine(root, "appsettings.Development.json"),
            """
            {
              "Storage": { "DataPath": "from-development" },
              "Logging": { "MinimumLevel": "Debug" }
            }
            """);

        File.WriteAllText(
            Path.Combine(root, "appsettings.Production.json"),
            """
            {
              "Logging": { "MinimumLevel": "Warning" }
            }
            """);
    }
}

[CollectionDefinition("cli-env", DisableParallelization = true)]
public sealed class CliEnvDefinition;

internal sealed class TempDirectory : IDisposable
{
    public TempDirectory()
    {
        Path = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(),
            "crossapp-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path);
    }

    public string Path { get; }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(Path))
            {
                Directory.Delete(Path, recursive: true);
            }
        }
        catch (IOException)
        {
        }
    }
}

internal sealed class CrossAppEnvironmentScope : IDisposable
{
    private readonly Dictionary<string, string?> _previous = new(StringComparer.OrdinalIgnoreCase);

    public CrossAppEnvironmentScope()
    {
        foreach (System.Collections.DictionaryEntry entry in Environment.GetEnvironmentVariables())
        {
            string key = (string)entry.Key;

            if (key.StartsWith("CROSSAPP_", StringComparison.OrdinalIgnoreCase))
            {
                _previous[key] = entry.Value as string;
                Environment.SetEnvironmentVariable(key, null);
            }
        }
    }

    public static void Set(string name, string? value) =>
        Environment.SetEnvironmentVariable(name, value);

    public void Dispose()
    {
        foreach (System.Collections.DictionaryEntry entry in Environment.GetEnvironmentVariables())
        {
            string key = (string)entry.Key;

            if (key.StartsWith("CROSSAPP_", StringComparison.OrdinalIgnoreCase) &&
                !_previous.ContainsKey(key))
            {
                Environment.SetEnvironmentVariable(key, null);
            }
        }

        foreach (KeyValuePair<string, string?> pair in _previous)
        {
            Environment.SetEnvironmentVariable(pair.Key, pair.Value);
        }
    }
}
