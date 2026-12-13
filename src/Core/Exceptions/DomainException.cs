namespace Core.Exceptions;

public enum DomainErrorKind
{
    InvalidRequest,
    Conflict
}

public class DomainException : Exception
{
    public DomainErrorKind Kind { get; }

    public DomainException(
        string message,
        DomainErrorKind kind = DomainErrorKind.Conflict)
        : base(message)
    {
        Kind = kind;
    }

    public DomainException(
        string message,
        Exception innerException,
        DomainErrorKind kind = DomainErrorKind.Conflict)
        : base(message, innerException)
    {
        Kind = kind;
    }
}
