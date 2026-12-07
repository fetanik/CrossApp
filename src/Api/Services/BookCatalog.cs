using Api.Contracts;
using Api.Validation;
using Core.Abstractions;
using Core.Domain;
using Core.Services;

namespace Api.Services;

public sealed class BookCatalog
{
    private readonly ILibraryStore _store;
    private readonly LendingService _lending;
    private readonly object _gate = new();

    public BookCatalog(ILibraryStore store, LendingService lending)
    {
        _store = store;
        _lending = lending;
    }

    public BookQuery Query(string? author, int? page, int? pageSize, string? search)
    {
        lock (_gate)
        {
            bool paged = page.HasValue ||
                pageSize.HasValue ||
                !string.IsNullOrWhiteSpace(search);

            int resolvedPage = page ?? BookLimits.DefaultPage;
            int resolvedSize = pageSize ?? BookLimits.DefaultPageSize;

            if (paged &&
                (resolvedPage < 1 ||
                 resolvedSize < 1 ||
                 resolvedSize > BookLimits.MaxPageSize))
            {
                return BookQuery.Invalid(
                    resolvedPage < 1 ? "page" : "pageSize",
                    resolvedPage < 1
                        ? "Параметр page має бути цілим числом від 1."
                        : $"Параметр pageSize має бути від 1 до {BookLimits.MaxPageSize}.");
            }

            IReadOnlyList<BookCopy> all = _store.ListCopies();
            List<BookCopy> filtered = all
                .Where(copy => Matches(copy, author, search))
                .OrderBy(copy => copy.Title, StringComparer.OrdinalIgnoreCase)
                .ThenBy(copy => copy.Id, StringComparer.Ordinal)
                .ToList();

            IReadOnlyList<BookCopy> pageItems = paged
                ? filtered
                    .Skip((resolvedPage - 1) * resolvedSize)
                    .Take(resolvedSize)
                    .ToList()
                : filtered;

            return new BookQuery(
                false,
                null,
                null,
                paged,
                pageItems.Select(copy => ToDto(copy, all)).ToArray(),
                filtered.Count);
        }
    }

    public BookDto? FindDto(string id)
    {
        lock (_gate)
        {
            BookCopy? copy = _store.GetCopyById(id);

            if (copy is null)
            {
                return null;
            }

            return ToDto(copy, _store.ListCopies());
        }
    }

    public BookCopy? Find(string id)
    {
        lock (_gate)
        {
            return _store.GetCopyById(id);
        }
    }

    public BookCopy Create(SaveBookRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
        {
            BookCopy created = _lending.AddBook(
                request.Isbn!,
                request.Title!,
                request.Year,
                request.Author,
                request.Id);

            // Відповідь береться з бази: другий примірник з тим самим ISBN
            // показує картку Books, а не окрему назву з тіла запиту.
            return _store.GetCopyById(created.Id) ?? created;
        }
    }

    public BookCopy? Replace(string id, SaveBookRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
        {
            BookCopy? existing = _store.GetCopyById(id);

            if (existing is null)
            {
                return null;
            }

            BookCopy updated = BookCopy.Create(
                existing.Id,
                request.Isbn!,
                request.Title!,
                request.Year,
                request.Author);

            if (existing.IsIssued)
            {
                updated.Issue();
            }

            _store.UpdateCopy(updated);
            return updated;
        }
    }

    public bool Delete(string id, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
        {
            return _lending.RemoveBook(id);
        }
    }

    public BookDto ToDto(BookCopy copy)
    {
        lock (_gate)
        {
            return ToDto(copy, _store.ListCopies());
        }
    }

    private static BookDto ToDto(BookCopy copy, IReadOnlyList<BookCopy> all)
    {
        int copies = all.Count(item =>
            string.Equals(item.Isbn, copy.Isbn, StringComparison.OrdinalIgnoreCase));

        return new BookDto(
            copy.Id,
            copy.Isbn,
            copy.Title,
            copy.Author,
            copy.Year,
            copies,
            copy.IsIssued);
    }

    private static bool Matches(BookCopy copy, string? author, string? search)
    {
        if (!string.IsNullOrWhiteSpace(author) &&
            (copy.Author is null ||
             !copy.Author.Contains(author.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(search))
        {
            return true;
        }

        string term = search.Trim();

        return copy.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
            (copy.Author?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
            copy.Isbn.Contains(term, StringComparison.OrdinalIgnoreCase);
    }
}

public sealed record BookQuery(
    bool IsInvalid,
    string? ErrorField,
    string? Error,
    bool IsPaged,
    IReadOnlyList<BookDto> Items,
    int Total)
{
    public static BookQuery Invalid(string field, string error) =>
        new(true, field, error, false, [], 0);
}
