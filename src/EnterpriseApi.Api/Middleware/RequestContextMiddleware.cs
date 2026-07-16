using System.Diagnostics;

namespace EnterpriseApi.Api.Middleware;

/// <summary>
/// Adds a correlation ID header (X-Correlation-Id) to every request and response.
/// Useful for distributed tracing, log correlation, and support debugging.
/// </summary>
public sealed class RequestContextMiddleware(RequestDelegate next)
{
    private const string CorrelationIdHeader = "X-Correlation-Id";

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = context.Request.Headers[CorrelationIdHeader].FirstOrDefault()
            ?? Activity.Current?.Id
            ?? Guid.NewGuid().ToString();

        context.Response.Headers[CorrelationIdHeader] = correlationId;

        // Make correlation ID available via TraceIdentifier (used by Serilog)
        context.TraceIdentifier = correlationId;

        await next(context);
    }
}
