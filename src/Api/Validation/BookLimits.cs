namespace Api.Validation;

public static class BookLimits
{
    public const int IdMaxLength = 64;
    public const int IsbnMaxLength = 32;
    public const int TitleMaxLength = 300;
    public const int AuthorMaxLength = 200;
    public const int MinYear = 1;
    public const int MaxYear = 9999;
    public const int CopiesPerRequest = 1;
    public const int DefaultPage = 1;
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
}
