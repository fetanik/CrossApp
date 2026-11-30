using System.Text.Json;
using Core.Abstractions;
using Core.Domain;
using Core.Dto;
using Core.Exceptions;

namespace Core.Storage;

public sealed class FileLibraryStore : ILibraryStore
{
    private readonly Dictionary<string, BookCopy> _copies =
        new(StringComparer.OrdinalIgnoreCase);

    private readonly Dictionary<string, Loan> _loans =
        new(StringComparer.OrdinalIgnoreCase);

    private readonly string _path;
    private readonly ILibraryStateFormat _format;

    private bool _loaded;

    public FileLibraryStore(string path)
        : this(path, JsonLibraryStateFormat.FormatName)
    {
    }

    public FileLibraryStore(string path, string format)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        _path = Path.GetFullPath(path);
        _format = LibraryStateFormats.For(format);
    }

    public string FilePath => _path;

    public string Format => _format.Name;

    public void Save()
    {
        EnsureLoaded();
        Flush();
    }

    private void EnsureLoaded()
    {
        if (_loaded)
        {
            return;
        }

        if (File.Exists(_path))
        {
            try
            {
                string content = File.ReadAllText(_path);
                LibraryStateDto state = ReadContent(content);
                (IReadOnlyList<BookCopy> copies, IReadOnlyList<Loan> loans) =
                    LibraryStateMapping.Materialize(state);

                foreach (BookCopy copy in copies)
                {
                    _copies.Add(copy.Id, copy);
                }

                foreach (Loan loan in loans)
                {
                    _loans.Add(loan.Id, loan);
                }
            }
            catch
            {
                _copies.Clear();
                _loans.Clear();
                throw;
            }
        }

        _loaded = true;
    }

    private LibraryStateDto ReadContent(string content)
    {
        try
        {
            return _format.Read(content);
        }
        catch (JsonException ex)
        {
            throw new JsonException(
                $"Некоректний JSON у файлі '{_path}': {ex.Message}",
                ex);
        }
        catch (FormatException ex)
        {
            throw new FormatException(
                $"Некоректний CSV у файлі '{_path}': {ex.Message}",
                ex);
        }
    }

    private void Flush()
    {
        LibraryStateDto state = LibraryStateMapping.Capture(
            _copies.Values,
            _loans.Values);

        AtomicFileWriter.WriteAllText(_path, _format.Write(state));
    }

    public IReadOnlyList<BookCopy> ListCopies()
    {
        EnsureLoaded();

        return _copies.Values.ToList();
    }

    public BookCopy? GetCopyById(string id)
    {
        EnsureLoaded();

        return _copies.GetValueOrDefault(id);
    }

    public IReadOnlyList<BookCopy> FindCopies(
        Func<BookCopy, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);

        EnsureLoaded();

        return _copies.Values
            .Where(predicate)
            .ToList();
    }

    public void AddCopy(BookCopy copy)
    {
        ArgumentNullException.ThrowIfNull(copy);

        EnsureLoaded();

        if (_copies.ContainsKey(copy.Id))
        {
            throw new DomainException(
                $"Примірник з id={copy.Id} уже існує.");
        }

        _copies.Add(copy.Id, copy);

        Flush();
    }

    public void UpdateCopy(BookCopy copy)
    {
        ArgumentNullException.ThrowIfNull(copy);

        EnsureLoaded();

        _copies[copy.Id] = copy;

        Flush();
    }

    public bool RemoveCopy(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);

        EnsureLoaded();

        if (!_copies.Remove(id))
        {
            return false;
        }

        Flush();
        return true;
    }

    public IReadOnlyList<Loan> ListLoans()
    {
        EnsureLoaded();

        return _loans.Values.ToList();
    }

    public Loan? GetLoanById(string id)
    {
        EnsureLoaded();

        return _loans.GetValueOrDefault(id);
    }

    public void AddLoan(Loan loan)
    {
        ArgumentNullException.ThrowIfNull(loan);

        EnsureLoaded();

        if (_loans.ContainsKey(loan.Id))
        {
            throw new DomainException(
                $"Видача з id={loan.Id} уже існує.");
        }

        _loans.Add(loan.Id, loan);

        Flush();
    }

    public void UpdateLoan(Loan loan)
    {
        ArgumentNullException.ThrowIfNull(loan);

        EnsureLoaded();

        _loans[loan.Id] = loan;

        Flush();
    }
}
