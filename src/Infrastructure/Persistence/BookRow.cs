namespace Infrastructure.Persistence;

// Картка книги. Кілька фізичних примірників з одним ISBN посилаються на один такий рядок.
public sealed class BookRow
{
    public string Id { get; set; } = "";

    public string Isbn { get; set; } = "";

    public string Title { get; set; } = "";

    public string? Author { get; set; }

    public int Year { get; set; }

    public List<BookCopyRow> Copies { get; set; } = [];
}
