namespace MacroLicense.Api.Middleware;

public sealed class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var started = DateTimeOffset.UtcNow;
        await _next(context).ConfigureAwait(false);
        var elapsedMs = (DateTimeOffset.UtcNow - started).TotalMilliseconds;
        _logger.LogInformation("HTTP {Method} {Path} -> {StatusCode} in {ElapsedMs}ms",
            context.Request.Method,
            context.Request.Path.Value,
            context.Response.StatusCode,
            Math.Round(elapsedMs, 2));
    }
}
