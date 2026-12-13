namespace Web.Contracts;

public sealed record ProblemResponse(
    string? Title,
    string? Detail,
    Dictionary<string, string[]>? Errors);
