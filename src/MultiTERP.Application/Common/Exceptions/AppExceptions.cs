namespace MultiTERP.Application.Common.Exceptions;

public abstract class AppException : Exception
{
    protected AppException(string message) : base(message) { }
}

public sealed class NotFoundException : AppException
{
    public NotFoundException(string message) : base(message) { }
    public NotFoundException(string entity, object key) : base($"{entity} '{key}' was not found.") { }
}

public sealed class ForbiddenException : AppException
{
    public ForbiddenException(string message = "You do not have permission to perform this action.") : base(message) { }
}

public sealed class TenantNotResolvedException : AppException
{
    public TenantNotResolvedException(string message = "No active tenant is available for this request.") : base(message) { }
}

public sealed class ValidationAppException : AppException
{
    public ValidationAppException(string message) : base(message) => Errors = [message];

    public ValidationAppException(IEnumerable<string> errors)
        : base(string.Join(" ", errors)) => Errors = errors.ToList();

    public IReadOnlyList<string> Errors { get; }
}
