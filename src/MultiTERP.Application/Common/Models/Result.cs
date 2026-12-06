namespace MultiTERP.Application.Common.Models;

public class Result
{
    public bool Succeeded { get; protected init; }
    public string? Error { get; protected init; }
    public IReadOnlyList<string> Errors { get; protected init; } = [];

    public static Result Ok() => new() { Succeeded = true };
    public static Result Fail(string error, params string[] errors) =>
        new() { Succeeded = false, Error = error, Errors = errors.Length > 0 ? errors : [error] };
}

public sealed class Result<T> : Result
{
    public T? Value { get; private init; }

    public static Result<T> Ok(T value) => new() { Succeeded = true, Value = value };
    public static new Result<T> Fail(string error, params string[] errors) =>
        new() { Succeeded = false, Error = error, Errors = errors.Length > 0 ? errors : [error] };
}

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
}
