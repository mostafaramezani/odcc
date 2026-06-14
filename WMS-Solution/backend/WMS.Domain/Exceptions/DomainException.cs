namespace WMS.Domain.Exceptions;

/// <summary>Raised when a domain invariant is violated (e.g. negative stock).</summary>
public class DomainException : Exception
{
    public DomainException(string message) : base(message) { }
}

public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message) { }
}
