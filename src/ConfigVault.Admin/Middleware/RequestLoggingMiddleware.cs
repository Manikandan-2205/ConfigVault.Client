using System.Diagnostics;

namespace ConfigVault.Admin.Middleware;

/// <summary>
/// Logs Admin UI HTTP requests with TraceId and User without ever logging form payloads, passwords, or secrets.
/// </summary>
public sealed class RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var traceId = Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier;
        context.Response.Headers["X-Correlation-Id"] = traceId;

        var sw = Stopwatch.StartNew();
        await next(context);
        sw.Stop();

        // Skip noisy static asset logs unless failed
        if (context.Request.Path.StartsWithSegments("/css", StringComparison.OrdinalIgnoreCase)
            || context.Request.Path.StartsWithSegments("/js", StringComparison.OrdinalIgnoreCase))
        {
            if (context.Response.StatusCode >= 400)
            {
                logger.LogWarning("Static asset {Method} {Path} -> {StatusCode} [TraceId={TraceId}]",
                    context.Request.Method, context.Request.Path.Value, context.Response.StatusCode, traceId);
            }
            return;
        }

        var user = context.User.Identity?.Name ?? "anonymous";
        logger.LogInformation("MVC {Method} {Path} -> {StatusCode} in {ElapsedMs}ms [TraceId={TraceId}, User={User}]",
            context.Request.Method, context.Request.Path.Value, context.Response.StatusCode, sw.ElapsedMilliseconds, traceId, user);
    }
}
