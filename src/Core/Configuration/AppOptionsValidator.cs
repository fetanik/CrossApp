namespace Core.Configuration;

public static class AppOptionsValidator
{
    public static IReadOnlyList<string> Validate(AppOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.Storage ??= new StorageOptions();

        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(options.Storage.DataPath))
        {
            errors.Add("Storage:DataPath не може бути порожнім.");
        }

        if (string.IsNullOrWhiteSpace(options.Storage.FileName))
        {
            errors.Add("Storage:FileName не може бути порожнім.");
        }
        else if (!string.Equals(
            Path.GetFileName(options.Storage.FileName),
            options.Storage.FileName,
            StringComparison.Ordinal))
        {
            errors.Add(
                "Storage:FileName має бути іменем файлу без каталогу.");
        }

        string format = options.Storage.Format?.Trim().ToLowerInvariant() ?? "";

        if (format is not ("json" or "csv"))
        {
            errors.Add("Storage:Format має бути json або csv.");
        }
        else if (!string.IsNullOrWhiteSpace(options.Storage.FileName))
        {
            string extension = Path.GetExtension(options.Storage.FileName);

            if (format == "json" &&
                !extension.Equals(".json", StringComparison.OrdinalIgnoreCase))
            {
                errors.Add(
                    "Для JSON-сховища Storage:FileName має мати розширення .json.");
            }

            if (format == "csv" &&
                !extension.Equals(".csv", StringComparison.OrdinalIgnoreCase))
            {
                errors.Add(
                    "Для CSV-сховища Storage:FileName має мати розширення .csv.");
            }
        }

        if (options.Library is not null && options.Library.LoanDays <= 0)
        {
            errors.Add("Library:LoanDays має бути додатним числом.");
        }

        return errors;
    }
}
