using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Core.Dto;

namespace Core.Storage;

public interface ILibraryStateFormat
{
    string Name { get; }

    string Write(LibraryStateDto state);

    LibraryStateDto Read(string content);
}

public static class LibraryStateFormats
{
    public static ILibraryStateFormat For(string format)
    {
        string normalized = format.Trim().ToLowerInvariant();

        return normalized switch
        {
            "json" => new JsonLibraryStateFormat(),
            "csv" => new CsvLibraryStateFormat(),
            _ => throw new ArgumentException(
                $"Невідомий формат сховища '{format}'. Очікую json або csv.",
                nameof(format))
        };
    }
}

public sealed class JsonLibraryStateFormat : ILibraryStateFormat
{
    public const string FormatName = "json";

    internal static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public string Name => FormatName;

    public string Write(LibraryStateDto state)
    {
        ArgumentNullException.ThrowIfNull(state);

        var normalized = new LibraryStateDto(
            state.Copies ?? [],
            state.Loans ?? []);

        return JsonSerializer.Serialize(normalized, Options);
    }

    public LibraryStateDto Read(string content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return new LibraryStateDto([], []);
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(content);

            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                throw new JsonException(
                    "Очікую JSON-об'єкт зі списками copies і loans.");
            }

            LibraryStateDto? state = document.RootElement.Deserialize<LibraryStateDto>(Options);

            return new LibraryStateDto(
                state?.Copies ?? [],
                state?.Loans ?? []);
        }
        catch (JsonException ex)
        {
            throw new JsonException($"Некоректний JSON каталогу: {ex.Message}", ex);
        }
    }
}

public sealed class CsvLibraryStateFormat : ILibraryStateFormat
{
    public const string FormatName = "csv";

    private static readonly string[] Header =
    [
        "kind",
        "id",
        "isbn",
        "title",
        "year",
        "author",
        "isIssued",
        "bookCopyId",
        "readerId",
        "issuedOn",
        "returnedOn",
        "status"
    ];

    public string Name => FormatName;

    public string Write(LibraryStateDto state)
    {
        ArgumentNullException.ThrowIfNull(state);

        var builder = new StringBuilder();
        builder.Append(string.Join(',', Header));
        builder.Append('\n');

        foreach (BookCopyStateDto copy in state.Copies ?? [])
        {
            AppendRow(
                builder,
                "copy",
                copy.Id,
                copy.Isbn,
                copy.Title,
                copy.Year.ToString(CultureInfo.InvariantCulture),
                copy.Author,
                copy.IsIssued ? "true" : "false",
                "",
                "",
                "",
                "",
                "");
        }

        foreach (LoanStateDto loan in state.Loans ?? [])
        {
            AppendRow(
                builder,
                "loan",
                loan.Id,
                "",
                "",
                "",
                "",
                "",
                loan.BookCopyId,
                loan.ReaderId,
                loan.IssuedOn.ToString("O", CultureInfo.InvariantCulture),
                loan.ReturnedOn?.ToString("O", CultureInfo.InvariantCulture),
                loan.Status);
        }

        return builder.ToString();
    }

    public LibraryStateDto Read(string content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return new LibraryStateDto([], []);
        }

        List<string[]> rows = ParseRows(content.TrimStart('\uFEFF'));

        if (rows.Count == 0)
        {
            return new LibraryStateDto([], []);
        }

        if (!HeaderMatches(rows[0]))
        {
            throw new FormatException(
                "Некоректний CSV каталогу: очікую заголовок " +
                string.Join(',', Header) + ".");
        }

        var copies = new List<BookCopyStateDto>();
        var loans = new List<LoanStateDto>();

        for (int i = 1; i < rows.Count; i++)
        {
            string[] row = rows[i];
            int number = i + 1;

            if (row.Length == 1 && string.IsNullOrWhiteSpace(row[0]))
            {
                continue;
            }

            if (row.Length != Header.Length)
            {
                throw new FormatException(
                    $"Некоректний CSV каталогу: рядок {number} має {row.Length} колонок, очікую {Header.Length}.");
            }

            string kind = row[0].Trim();

            if (kind.Equals("copy", StringComparison.OrdinalIgnoreCase))
            {
                if (!int.TryParse(row[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out int year))
                {
                    throw new FormatException(
                        $"Некоректний CSV каталогу: рядок {number} має неприпустимий рік.");
                }

                bool isIssued = row[6].Trim().Equals("true", StringComparison.OrdinalIgnoreCase);

                copies.Add(new BookCopyStateDto(
                    row[1],
                    row[2],
                    row[3],
                    year,
                    string.IsNullOrWhiteSpace(row[5]) ? null : row[5],
                    isIssued));
            }
            else if (kind.Equals("loan", StringComparison.OrdinalIgnoreCase))
            {
                if (!DateTime.TryParse(row[9], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime issuedOn))
                {
                    throw new FormatException(
                        $"Некоректний CSV каталогу: рядок {number} має неприпустиму дату видачі.");
                }

                DateTime? returnedOn = null;

                if (!string.IsNullOrWhiteSpace(row[10]))
                {
                    if (!DateTime.TryParse(
                        row[10],
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.RoundtripKind,
                        out DateTime parsedReturn))
                    {
                        throw new FormatException(
                            $"Некоректний CSV каталогу: рядок {number} має неприпустиму дату повернення.");
                    }

                    returnedOn = parsedReturn;
                }

                loans.Add(new LoanStateDto(
                    row[1],
                    row[7],
                    row[8],
                    issuedOn,
                    returnedOn,
                    row[11].Trim()));
            }
            else
            {
                throw new FormatException(
                    $"Некоректний CSV каталогу: рядок {number} має невідомий kind '{kind}'.");
            }
        }

        return new LibraryStateDto(copies, loans);
    }

    private static bool HeaderMatches(string[] header)
    {
        if (header.Length != Header.Length)
        {
            return false;
        }

        for (int i = 0; i < Header.Length; i++)
        {
            if (!header[i].Trim().Equals(Header[i], StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        return true;
    }

    private static void AppendRow(StringBuilder builder, params string?[] fields)
    {
        for (int i = 0; i < fields.Length; i++)
        {
            if (i > 0)
            {
                builder.Append(',');
            }

            builder.Append(Escape(fields[i]));
        }

        builder.Append('\n');
    }

    internal static string Escape(string? value)
    {
        string text = value ?? "";

        if (text.Contains('"') ||
            text.Contains(',') ||
            text.Contains('\n') ||
            text.Contains('\r'))
        {
            return "\"" + text.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
        }

        return text;
    }

    internal static List<string[]> ParseRows(string content)
    {
        var rows = new List<string[]>();
        var row = new List<string>();
        var field = new StringBuilder();
        bool inQuotes = false;

        for (int i = 0; i < content.Length; i++)
        {
            char current = content[i];

            if (inQuotes)
            {
                if (current == '"')
                {
                    if (i + 1 < content.Length && content[i + 1] == '"')
                    {
                        field.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    field.Append(current);
                }

                continue;
            }

            if (current == '"')
            {
                inQuotes = true;
            }
            else if (current == ',')
            {
                row.Add(field.ToString());
                field.Clear();
            }
            else if (current is '\n' or '\r')
            {
                if (current == '\r' && i + 1 < content.Length && content[i + 1] == '\n')
                {
                    i++;
                }

                row.Add(field.ToString());
                field.Clear();
                rows.Add(row.ToArray());
                row.Clear();
            }
            else
            {
                field.Append(current);
            }
        }

        if (inQuotes)
        {
            throw new FormatException("Некоректний CSV каталогу: незакриті лапки.");
        }

        if (field.Length > 0 || row.Count > 0)
        {
            row.Add(field.ToString());
            rows.Add(row.ToArray());
        }

        return rows;
    }
}
