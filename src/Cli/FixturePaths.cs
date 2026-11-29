namespace Cli;

public static class FixturePaths
{
    public static string Resolve(params string[] parts)
    {
        string relative = Path.Combine(parts);
        string fromWorkingDirectory = Path.GetFullPath(relative);

        if (File.Exists(fromWorkingDirectory))
        {
            return fromWorkingDirectory;
        }

        DirectoryInfo? directory = new(AppContext.BaseDirectory);

        while (directory is not null)
        {
            string candidate = Path.GetFullPath(Path.Combine(directory.FullName, relative));

            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        return fromWorkingDirectory;
    }
}
