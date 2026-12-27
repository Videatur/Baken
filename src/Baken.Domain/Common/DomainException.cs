namespace Baken.Domain.Common;

/// <summary>
/// Thrown when an operation would break a business rule. The API turns it into a 400 response with a problem details body.
/// </summary>
public sealed class DomainException(string message) : Exception(message);
