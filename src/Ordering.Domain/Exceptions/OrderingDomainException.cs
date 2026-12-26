namespace Ordering.Domain.Exceptions;

public sealed class OrderingDomainException(string message) : Exception(message);
