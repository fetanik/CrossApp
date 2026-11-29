using Core.Domain;
using Core.Dto;

namespace Core.Storage;

public static class LibraryStateMapping
{
    public static LibraryStateDto Capture(IEnumerable<BookCopy> copies, IEnumerable<Loan> loans)
    {
        ArgumentNullException.ThrowIfNull(copies);
        ArgumentNullException.ThrowIfNull(loans);

        return new LibraryStateDto(
            copies.Select(copy => new BookCopyStateDto(
                copy.Id,
                copy.Isbn,
                copy.Title,
                copy.Year,
                copy.Author,
                copy.IsIssued)).ToList(),
            loans.Select(loan => new LoanStateDto(
                loan.Id,
                loan.BookCopyId,
                loan.ReaderId,
                loan.IssuedOn,
                loan.ReturnedOn,
                loan.Status.ToString())).ToList());
    }

    public static (IReadOnlyList<BookCopy> Copies, IReadOnlyList<Loan> Loans) Materialize(
        LibraryStateDto? state)
    {
        var copies = new List<BookCopy>();
        var loans = new List<Loan>();

        foreach (BookCopyStateDto dto in state?.Copies ?? [])
        {
            BookCopy copy = BookCopy.Create(
                dto.Id,
                dto.Isbn,
                dto.Title,
                dto.Year,
                dto.Author);

            if (dto.IsIssued)
            {
                copy.Issue();
            }

            copies.Add(copy);
        }

        foreach (LoanStateDto dto in state?.Loans ?? [])
        {
            Loan loan = Loan.Open(
                dto.Id,
                dto.BookCopyId,
                dto.ReaderId,
                dto.IssuedOn);

            if (dto.Status == nameof(LoanStatus.Closed))
            {
                if (dto.ReturnedOn is null)
                {
                    throw new InvalidOperationException(
                        $"Видача {dto.Id} має статус Closed, але не має дати повернення.");
                }

                loan.Close(dto.ReturnedOn.Value);
            }
            else if (dto.Status == nameof(LoanStatus.Cancelled))
            {
                loan.Cancel();
            }
            else if (dto.Status != nameof(LoanStatus.Open))
            {
                throw new InvalidOperationException(
                    $"Видача {dto.Id} має невідомий статус '{dto.Status}'.");
            }

            loans.Add(loan);
        }

        return (copies, loans);
    }
}
