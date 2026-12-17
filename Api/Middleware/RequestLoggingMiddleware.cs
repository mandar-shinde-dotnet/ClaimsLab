using System.Diagnostics;

namespace Api.Middleware;

public sealed class RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();

        context.Response.OnCompleted(() =>
        {
            stopwatch.Stop();

            logger.LogInformation(
                "HTTP {Method} {Path} returned {StatusCode} in {ElapsedMs} ms. TraceId: {TraceId}",
                context.Request.Method,
                context.Request.Path,
                context.Response.StatusCode,
                stopwatch.ElapsedMilliseconds,
                context.TraceIdentifier
            );

            return Task.CompletedTask;
        });

        await next(context);
    }
}