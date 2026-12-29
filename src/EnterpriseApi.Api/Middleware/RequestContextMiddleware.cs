// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace EnterpriseApi.Api.Middleware;

/// <summary>
/// Resolves a correlation identifier for each HTTP request and propagates it to the response header and trace identifier.
/// </summary>
/// <remarks>
/// Reads the incoming <c>X-Correlation-Id</c> request header when present, falling back to <see cref="Activity.Current"/>
/// or a newly generated <see cref="Guid"/>, then writes the value to the <c>X-Correlation-Id</c> response header
/// and <see cref="HttpContext.TraceIdentifier"/> before invoking the next middleware.
/// </remarks>
/// <param name="next">The next middleware delegate in the HTTP request processing pipeline.</param>
public sealed class RequestContextMiddleware(RequestDelegate next)
{
    private const string CorrelationIdHeader = "X-Correlation-Id";

    /// <summary>
    /// Resolves the request correlation identifier, writes it to the response header and <see cref="HttpContext.TraceIdentifier"/>,
    /// and invokes the next middleware in the pipeline.
    /// </summary>
    /// <param name="context">The <see cref="HttpContext"/> for the current request.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous middleware execution.</returns>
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




