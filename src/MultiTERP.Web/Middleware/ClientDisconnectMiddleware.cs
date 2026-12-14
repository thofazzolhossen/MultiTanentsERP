using Microsoft.Data.SqlClient;

namespace MultiTERP.Web.Middleware;

/// <summary>
/// Turns exceptions that only happen because the browser closed the request
/// (page navigation, a grid reloading its rows, an aborted AJAX call) into
/// normal, quiet cancellations. When a SQL command is cancelled mid-stream,
/// SQL Server can surface a broken physical connection (error 19,
/// "Physical connection is not usable") instead of an OperationCanceledException;
/// once the client is gone there is nobody to read that response, so it is
/// logged at debug level instead of bubbling up as an error.
/// </summary>
public sealed class ClientDisconnectMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ClientDisconnectMiddleware> _logger;

    public ClientDisconnectMiddleware(
        RequestDelegate next,
        ILogger<ClientDisconnectMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            LogCancelled(context);
        }
        catch (SqlException exception) when (
            context.RequestAborted.IsCancellationRequested && IsConnectionFailure(exception))
        {
            LogCancelled(context);
        }
    }

    private void LogCancelled(HttpContext context) =>
        _logger.LogDebug(
            "Request {Method} {Path} was aborted by the client.",
            context.Request.Method,
            context.Request.Path);

    private static bool IsConnectionFailure(SqlException exception) =>
        exception.Number == 19
        || exception.Errors.Cast<SqlError>().Any(error =>
            error.Message.Contains("Physical connection is not usable", StringComparison.OrdinalIgnoreCase)
            || error.Message.Contains("transport-level error", StringComparison.OrdinalIgnoreCase));
}
