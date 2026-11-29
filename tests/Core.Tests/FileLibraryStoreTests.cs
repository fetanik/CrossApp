using System.Text.Json;
using Core.Domain;
using Core.Storage;

namespace Core.Tests;

public class FileLibraryStoreTests
{
    [Fact]
    public void Roundtrip_PreservesCopyLoanAndCyrillic()
    {
        using var temp = new TempDirectory();
        string path = Path.Combine(temp.Path, "nested", "library.json");

        var store = new FileLibraryStore(path);
        BookCopy issued = BookCopy.Create(
            "C-1",
            "9786170000888",
            "Кобзар",
            1840,
            "Тарас Шевченко");
        issued.Issue();
        store.AddCopy(issued);

        BookCopy plain = BookCopy.Create(
            "C-2",
            "9786170000999",
            "Назва, з \"лапками\"",
            2020,
            "Автор");
        store.AddCopy(plain);

        Loan open = Loan.Open("L-1", issued.Id, "R-9", new DateTime(2024, 1, 2));
        store.AddLoan(open);

        Loan closed = Loan.Open("L-2", plain.Id, "R-1", new DateTime(2024, 2, 1));
        closed.Close(new DateTime(2024, 2, 10));
        store.AddLoan(closed);

        Assert.True(File.Exists(path));
        Assert.False(File.Exists(path + ".tmp"));

        string json = File.ReadAllText(path);
        Assert.Contains("\"isbn\"", json, StringComparison.Ordinal);
        Assert.Contains("Кобзар", json, StringComparison.Ordinal);
        Assert.DoesNotContain("\\u041a", json, StringComparison.OrdinalIgnoreCase);

        var restored = new FileLibraryStore(path);
        BookCopy? loadedIssued = restored.GetCopyById("C-1");
        BookCopy? loadedPlain = restored.GetCopyById("C-2");
        Loan? loadedOpen = restored.GetLoanById("L-1");
        Loan? loadedClosed = restored.GetLoanById("L-2");

        Assert.NotNull(loadedIssued);
        Assert.Equal("Кобзар", loadedIssued.Title);
        Assert.Equal("Тарас Шевченко", loadedIssued.Author);
        Assert.True(loadedIssued.IsIssued);
        Assert.NotNull(loadedPlain);
        Assert.Equal("Назва, з \"лапками\"", loadedPlain.Title);
        Assert.False(loadedPlain.IsIssued);
        Assert.NotNull(loadedOpen);
        Assert.Equal(LoanStatus.Open, loadedOpen.Status);
        Assert.Equal(new DateTime(2024, 1, 2), loadedOpen.IssuedOn);
        Assert.Equal("R-9", loadedOpen.ReaderId);
        Assert.NotNull(loadedClosed);
        Assert.Equal(LoanStatus.Closed, loadedClosed.Status);
        Assert.Equal(new DateTime(2024, 2, 10), loadedClosed.ReturnedOn);
    }

    [Fact]
    public void CsvRoundtrip_PreservesCommaQuotesNewlinesAndCyrillic()
    {
        using var temp = new TempDirectory();
        string path = Path.Combine(temp.Path, "library.csv");
        var store = new FileLibraryStore(path, "csv");

        BookCopy copy = BookCopy.Create(
            "C-CSV",
            "9786170000777",
            "Назва, з \"лапками\"",
            1999,
            "Рядок 1\nРядок 2");
        store.AddCopy(copy);

        string csv = File.ReadAllText(path);
        Assert.Contains("Назва, з \"\"лапками\"\"", csv, StringComparison.Ordinal);
        Assert.Contains("Рядок 1\nРядок 2", csv, StringComparison.Ordinal);
        Assert.False(File.Exists(path + ".tmp"));

        var restored = new FileLibraryStore(path, "csv");
        BookCopy? loaded = restored.GetCopyById("C-CSV");

        Assert.NotNull(loaded);
        Assert.Equal(copy.Title, loaded.Title);
        Assert.Equal(copy.Author, loaded.Author);
        Assert.Equal(copy.Year, loaded.Year);
        Assert.Equal(copy.Isbn, loaded.Isbn);
    }

    [Fact]
    public void Save_EmptyCollection_ReloadsAsEmpty()
    {
        using var temp = new TempDirectory();
        string path = Path.Combine(temp.Path, "library.json");

        var store = new FileLibraryStore(path);
        store.Save();

        var restored = new FileLibraryStore(path);

        Assert.Empty(restored.ListCopies());
        Assert.Empty(restored.ListLoans());
    }

    [Fact]
    public void InvalidJson_ThrowsClearMessage()
    {
        using var temp = new TempDirectory();
        string path = Path.Combine(temp.Path, "library.json");
        File.WriteAllText(path, "{");

        var store = new FileLibraryStore(path);
        JsonException ex = Assert.Throws<JsonException>(() => store.ListCopies());

        Assert.Contains("Некоректний JSON", ex.Message, StringComparison.Ordinal);
        Assert.Contains(path, ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void PascalCaseFile_StillLoads()
    {
        using var temp = new TempDirectory();
        string path = Path.Combine(temp.Path, "library.json");
        File.WriteAllText(path, """
            {
              "Copies": [
                {
                  "Id": "OLD-1",
                  "Isbn": "9786170000666",
                  "Title": "Старе сховище",
                  "Year": 2001,
                  "Author": "Автор",
                  "IsIssued": true
                }
              ],
              "Loans": []
            }
            """);

        var store = new FileLibraryStore(path);
        BookCopy? copy = store.GetCopyById("OLD-1");

        Assert.NotNull(copy);
        Assert.Equal("Старе сховище", copy.Title);
        Assert.True(copy.IsIssued);
    }

    [Fact]
    public void FailedWrite_RemovesTemporaryFile()
    {
        using var temp = new TempDirectory();
        string blocked = Path.Combine(temp.Path, "library.json");
        Directory.CreateDirectory(blocked);

        Exception ex = Record.Exception(() => AtomicFileWriter.WriteAllText(blocked, "{}"));

        Assert.NotNull(ex);
        Assert.True(ex is IOException or UnauthorizedAccessException);
        Assert.False(File.Exists(blocked + ".tmp"));
    }
}

[Collection("crossapp-env")]
public class StorageOptionsTests
{
    [Fact]
    public void ResolveFullPath_RelativePath_UsesBaseDirectoryAndCreatesIt()
    {
        using var temp = new TempDirectory();
        string baseDir = Path.Combine(temp.Path, "app");
        Directory.CreateDirectory(baseDir);
        string original = Directory.GetCurrentDirectory();

        try
        {
            Directory.SetCurrentDirectory(temp.Path);

            string full = new Core.Configuration.StorageOptions
            {
                DataPath = "catalog",
                FileName = "library.json"
            }.ResolveFullPath(baseDir);

            Assert.Equal(
                Path.GetFullPath(Path.Combine(baseDir, "catalog", "library.json")),
                full);
            Assert.True(Directory.Exists(Path.Combine(baseDir, "catalog")));
        }
        finally
        {
            Directory.SetCurrentDirectory(original);
        }
    }

    [Fact]
    public void ResolveFullPath_AbsolutePath_IgnoresBaseDirectory()
    {
        using var temp = new TempDirectory();
        string absolute = Path.Combine(temp.Path, "absolute");
        string otherBase = Path.Combine(temp.Path, "base");
        Directory.CreateDirectory(otherBase);

        string full = new Core.Configuration.StorageOptions
        {
            DataPath = absolute,
            FileName = "library.json"
        }.ResolveFullPath(otherBase);

        Assert.Equal(Path.GetFullPath(Path.Combine(absolute, "library.json")), full);
        Assert.True(Directory.Exists(absolute));
        Assert.False(Directory.Exists(Path.Combine(otherBase, "absolute")));
    }
}

public class AppOptionsValidatorTests
{
    [Fact]
    public void Validate_RejectsEmptyPathFileNameAndWrongExtension()
    {
        var options = new Core.Configuration.AppOptions();
        options.Storage.DataPath = " ";
        options.Storage.FileName = " ";
        options.Storage.Format = "json";

        IReadOnlyList<string> errors = Core.Configuration.AppOptionsValidator.Validate(options);

        Assert.Contains(errors, error => error.Contains("DataPath", StringComparison.Ordinal));
        Assert.Contains(errors, error => error.Contains("FileName", StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_JsonRequiresJsonExtension_CsvRequiresCsvExtension()
    {
        var json = new Core.Configuration.AppOptions();
        json.Storage.FileName = "library.txt";
        json.Storage.Format = "json";

        var csv = new Core.Configuration.AppOptions();
        csv.Storage.FileName = "library.csv";
        csv.Storage.Format = "csv";

        Assert.Contains(
            Core.Configuration.AppOptionsValidator.Validate(json),
            error => error.Contains(".json", StringComparison.Ordinal));
        Assert.Empty(Core.Configuration.AppOptionsValidator.Validate(csv));
    }
}
