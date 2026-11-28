namespace ClinicFlow.Domain.Exceptions;

public class DomainException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

public sealed class EntityNotFoundException(string entityName, object key)
    : DomainException("ENTITY_NOT_FOUND", $"{entityName} '{key}' was not found.");

public sealed class ConflictException(string code, string message)
    : DomainException(code, message);

public sealed class ForbiddenAccessException(string message = "You do not have permission to access this resource.")
    : DomainException("FORBIDDEN", message);
