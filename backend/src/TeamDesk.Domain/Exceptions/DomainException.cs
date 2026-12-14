namespace TeamDesk.Domain.Exceptions;

/// <summary>A business rule was broken, e.g. moving a closed ticket back to "In progress".</summary>
public class DomainException(string message) : Exception(message);
