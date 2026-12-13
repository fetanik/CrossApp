namespace Web.Contracts;

public sealed record BookModel(
    string Id,
    string Isbn,
    string Title,
    string? Author,
    int Year,
    int Copies,
    bool IsIssued);
