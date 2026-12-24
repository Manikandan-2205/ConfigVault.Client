using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;

namespace ConfigVault.Admin.Middleware;

/// <summary>
/// Logs unhandled Admin UI exceptions with TraceId and redirects cleanly to /Home/Error without leaking stack traces.
/// </summary>
public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var traceId = Activity.Current?.TraceId.ToString() ?? httpContext.TraceIdentifier;
        var user = httpContext.User.Identity?.Name ?? "anonymous";

        logger.LogError(exception, "Unhandled Admin UI exception on {Method} {Path} [TraceId={TraceId}, User={User}]",
            httpContext.Request.Method, httpContext.Request.Path.Value, traceId, user);

        if (!httpContext.Response.HasStarted)
        {
            httpContext.Response.Redirect($"/Home/Error?traceId={Uri.EscapeDataString(traceId)}");
        }

        return ValueTask.FromResult(true);
    }
}
