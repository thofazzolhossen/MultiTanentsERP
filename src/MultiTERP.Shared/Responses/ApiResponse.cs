namespace MultiTERP.Shared.Responses;

public sealed record ApiResponse(bool Succeeded, string? Message = null, IReadOnlyList<string>? Errors = null)
{
    public static ApiResponse Ok(string? message = null) => new(true, message);
    public static ApiResponse Fail(string message, params string[] errors) => new(false, message, errors);
}

public sealed record ApiResponse<T>(bool Succeeded, T? Data, string? Message = null, IReadOnlyList<string>? Errors = null)
{
    public static ApiResponse<T> Ok(T data, string? message = null) => new(true, data, message);
    public static ApiResponse<T> Fail(string message, params string[] errors) => new(false, default, message, errors);
}
