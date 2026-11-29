namespace Core.Configuration;

public sealed class AppOptions
{
    public string EnvironmentName { get; set; } = "Development";

    public StorageOptions Storage { get; set; } = new();

    public LoggingOptions Logging { get; set; } = new();

    public LibraryOptions Library { get; set; } = new();
}

public sealed class StorageOptions
{
    public string DataPath { get; set; } = "data";

    public string FileName { get; set; } = "library.json";

    public string Format { get; set; } = "json";

    public string ResolveFullPath(string baseDir)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(baseDir);
        ArgumentException.ThrowIfNullOrWhiteSpace(DataPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(FileName);

        string directory = Path.IsPathRooted(DataPath)
            ? Path.GetFullPath(DataPath)
            : Path.GetFullPath(Path.Combine(baseDir, DataPath));

        Directory.CreateDirectory(directory);

        return Path.GetFullPath(Path.Combine(directory, FileName));
    }
}

public sealed class LoggingOptions
{
    public string MinimumLevel { get; set; } = "Information";
}

public sealed class LibraryOptions
{
    public int LoanDays { get; set; } = 14;
}
