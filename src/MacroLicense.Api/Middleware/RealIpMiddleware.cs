using System.Net;

namespace MacroLicense.Api.Middleware;

public sealed class RealIpMiddleware
{
    public const string ItemKey = "RealIp";
    private readonly RequestDelegate _next;

    public RealIpMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var remote = context.Connection.RemoteIpAddress;
        var realIp = remote?.ToString() ?? "127.0.0.1";

        if (remote is not null
            && IPAddress.IsLoopback(remote)
            && context.Request.Headers.TryGetValue("X-Forwarded-For", out var forwarded))
        {
            var first = forwarded.ToString().Split(',')[0].Trim();
            if (IPAddress.TryParse(first, out var parsed))
            {
                realIp = parsed.ToString();
            }
        }

        context.Items[ItemKey] = realIp;
        await _next(context).ConfigureAwait(false);
    }
}
