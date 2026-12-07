using Core.Abstractions;
using Core.Domain;
using Core.Exceptions;
using Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

public sealed class EfLibraryStore : ILibraryStore
{
    private readonly AppDbContext _db;

    public EfLibraryStore(AppDbContext db)
    {
        _db = db;
    }

    public IReadOnlyList<BookCopy> ListCopies()
    {
        return _db.Copies
            .AsNoTracking()
            .Include(row => row.Book)
            .AsEnumerable()
            .Select(ToCopy)
            .ToList();
    }

    public BookCopy? GetCopyById(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);

        return ListCopies().FirstOrDefault(copy =>
            string.Equals(copy.Id, id.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    public IReadOnlyList<BookCopy> FindCopies(Func<BookCopy, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);

        return ListCopies().Where(predicate).ToList();
    }

    public void AddCopy(BookCopy copy)
    {
        ArgumentNullException.ThrowIfNull(copy);

        if (FindTrackedCopy(copy.Id) is not null)
        {
            throw new DomainException(
                $"Примірник з id={copy.Id} уже існує.");
        }

        BookRow book = FindTrackedBook(copy.Isbn) ?? AddBook(copy);

        _db.Copies.Add(new BookCopyRow
        {
            Id = copy.Id,
            BookId = book.Id,
            Book = book,
            IsIssued = copy.IsIssued
        });

        SaveChanges();
    }

    public void UpdateCopy(BookCopy copy)
    {
        ArgumentNullException.ThrowIfNull(copy);

        BookCopyRow? row = FindTrackedCopy(copy.Id);
        if (row is null)
        {
            AddCopy(copy);
            return;
        }

        row.IsIssued = copy.IsIssued;

        BookRow current = row.Book
            ?? throw new InvalidOperationException(
                $"Примірник {row.Id} не має запису книги.");

        if (string.Equals(current.Isbn, copy.Isbn, StringComparison.OrdinalIgnoreCase))
        {
            current.Isbn = copy.Isbn;
            current.Title = copy.Title;
            current.Author = copy.Author;
            current.Year = copy.Year;
            SaveChanges();
            return;
        }

        string previousBookId = current.Id;
        BookRow target = FindTrackedBook(copy.Isbn) ?? AddBook(copy);
        target.Title = copy.Title;
        target.Author = copy.Author;
        target.Year = copy.Year;
        row.Book = target;
        row.BookId = target.Id;
        SaveChanges();

        if (!string.Equals(previousBookId, target.Id, StringComparison.Ordinal))
        {
            RemoveBookIfEmpty(previousBookId);
        }
    }

    public bool RemoveCopy(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);

        BookCopyRow? row = FindTrackedCopy(id);
        if (row is null)
        {
            return false;
        }

        string bookId = row.BookId;
        _db.Copies.Remove(row);
        SaveChanges();
        RemoveBookIfEmpty(bookId);
        return true;
    }

    public IReadOnlyList<Loan> ListLoans()
    {
        return _db.Loans
            .AsNoTracking()
            .AsEnumerable()
            .Select(ToLoan)
            .ToList();
    }

    public Loan? GetLoanById(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);

        return ListLoans().FirstOrDefault(loan =>
            string.Equals(loan.Id, id.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    public void AddLoan(Loan loan)
    {
        ArgumentNullException.ThrowIfNull(loan);

        if (FindTrackedLoan(loan.Id) is not null)
        {
            throw new DomainException(
                $"Видача з id={loan.Id} уже існує.");
        }

        _db.Loans.Add(ToRow(loan));
        SaveChanges();
    }

    public void UpdateLoan(Loan loan)
    {
        ArgumentNullException.ThrowIfNull(loan);

        LoanRow? row = FindTrackedLoan(loan.Id);
        if (row is null)
        {
            _db.Loans.Add(ToRow(loan));
        }
        else
        {
            row.BookCopyId = loan.BookCopyId;
            row.ReaderId = loan.ReaderId;
            row.IssuedOn = loan.IssuedOn;
            row.ReturnedOn = loan.ReturnedOn;
            row.Status = loan.Status.ToString();
        }

        SaveChanges();
    }

    private BookRow AddBook(BookCopy copy)
    {
        var book = new BookRow
        {
            Id = Guid.NewGuid().ToString("N"),
            Isbn = copy.Isbn,
            Title = copy.Title,
            Author = copy.Author,
            Year = copy.Year
        };

        _db.Books.Add(book);
        return book;
    }

    private void RemoveBookIfEmpty(string bookId)
    {
        bool stillUsed = _db.Copies.Any(copy => copy.BookId == bookId);
        if (stillUsed)
        {
            return;
        }

        BookRow? book = _db.Books.Find(bookId);
        if (book is null)
        {
            return;
        }

        _db.Books.Remove(book);
        SaveChanges();
    }

    private BookCopyRow? FindTrackedCopy(string id)
    {
        string key = id.Trim();

        return _db.Copies
            .Include(row => row.Book)
            .AsEnumerable()
            .FirstOrDefault(row =>
                string.Equals(row.Id, key, StringComparison.OrdinalIgnoreCase));
    }

    private BookRow? FindTrackedBook(string isbn)
    {
        return _db.Books
            .AsEnumerable()
            .FirstOrDefault(book =>
                string.Equals(book.Isbn, isbn, StringComparison.OrdinalIgnoreCase));
    }

    private LoanRow? FindTrackedLoan(string id)
    {
        string key = id.Trim();

        return _db.Loans
            .AsEnumerable()
            .FirstOrDefault(loan =>
                string.Equals(loan.Id, key, StringComparison.OrdinalIgnoreCase));
    }

    private static BookCopy ToCopy(BookCopyRow row)
    {
        BookRow book = row.Book
            ?? throw new InvalidOperationException(
                $"Примірник {row.Id} не має запису книги.");

        BookCopy copy = BookCopy.Create(
            row.Id,
            book.Isbn,
            book.Title,
            book.Year,
            book.Author);

        if (row.IsIssued)
        {
            copy.Issue();
        }

        return copy;
    }

    private static Loan ToLoan(LoanRow row)
    {
        Loan loan = Loan.Open(
            row.Id,
            row.BookCopyId,
            row.ReaderId,
            row.IssuedOn);

        if (row.Status == nameof(LoanStatus.Closed))
        {
            if (row.ReturnedOn is null)
            {
                throw new InvalidOperationException(
                    $"Видача {row.Id} має статус Closed, але не має дати повернення.");
            }

            loan.Close(row.ReturnedOn.Value);
        }
        else if (row.Status == nameof(LoanStatus.Cancelled))
        {
            loan.Cancel();
        }
        else if (row.Status != nameof(LoanStatus.Open))
        {
            throw new InvalidOperationException(
                $"Видача {row.Id} має невідомий статус '{row.Status}'.");
        }

        return loan;
    }

    private static LoanRow ToRow(Loan loan)
    {
        return new LoanRow
        {
            Id = loan.Id,
            BookCopyId = loan.BookCopyId,
            ReaderId = loan.ReaderId,
            IssuedOn = loan.IssuedOn,
            ReturnedOn = loan.ReturnedOn,
            Status = loan.Status.ToString()
        };
    }

    private void SaveChanges()
    {
        try
        {
            _db.SaveChanges();
        }
        catch (DbUpdateException exception) when (IsUniqueConstraint(exception))
        {
            throw new DomainException("Такий запис уже існує.");
        }
    }

    private static bool IsUniqueConstraint(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is SqliteException sqlite &&
                sqlite.SqliteExtendedErrorCode is 1555 or 2067)
            {
                return true;
            }
        }

        return false;
    }
}
