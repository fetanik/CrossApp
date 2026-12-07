namespace Infrastructure.Persistence;

// Фізичний примірник. Id — це інвентарний номер (BookCopy.Id у домені).
// IsIssued — стан примірника: true, якщо його видано читачеві.
public sealed class BookCopyRow
{
    public string Id { get; set; } = "";

    public string BookId { get; set; } = "";

    public bool IsIssued { get; set; }

    public BookRow? Book { get; set; }
}
