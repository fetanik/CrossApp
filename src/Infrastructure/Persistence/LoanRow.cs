namespace Infrastructure.Persistence;

// Видача примірника читачеві. Потрібна, бо ILibraryStore зберігає не лише примірники.
// Окремого зовнішнього ключа на Copies немає: видалення одного примірника не чіпає історію видач.
public sealed class LoanRow
{
    public string Id { get; set; } = "";

    public string BookCopyId { get; set; } = "";

    public string ReaderId { get; set; } = "";

    public DateTime IssuedOn { get; set; }

    public DateTime? ReturnedOn { get; set; }

    public string Status { get; set; } = "";
}
