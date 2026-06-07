using MacroLicense.Contracts.RequestResponseContracts;

namespace MacroLicense.Api.Middleware;

public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled API error");
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/json";
            var correlationId = context.Items.TryGetValue(CorrelationIdMiddleware.ItemKey, out var id) ? id?.ToString() : null;
            await context.Response.WriteAsJsonAsync(new ApiErrorResponse("ServerError", "Request failed.", correlationId)).ConfigureAwait(false);
        }
    }
}
