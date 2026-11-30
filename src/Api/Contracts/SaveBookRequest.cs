namespace Api.Contracts;

public sealed class SaveBookRequest
{
    public string? Id { get; set; }

    public string? Isbn { get; set; }

    public string? Title { get; set; }

    public string? Author { get; set; }

    public int Year { get; set; }

    public int? Copies { get; set; }
}
