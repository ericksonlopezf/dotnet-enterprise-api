// Copyright © Erickson Lopez. MIT License.
using System;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

namespace EricksonLopez.Hosting.Aspire;

/// <summary>
/// Provides service defaults and hosting extension methods for .NET Aspire and cloud-native applications
/// incorporating EricksonLopez ecosystem components.
/// </summary>
public static class EcosystemServiceDefaultsExtensions
{
    /// <summary>
    /// Registers default cross-cutting services including OpenTelemetry logging, metrics, and tracing
    /// together with baseline health checks.
    /// </summary>
    /// <param name="builder">The <see cref="IHostApplicationBuilder"/> to configure.</param>
    /// <returns>The same <paramref name="builder"/> instance for method chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    public static IHostApplicationBuilder AddEcosystemServiceDefaults(this IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ConfigureOpenTelemetry();
        builder.AddDefaultHealthChecks();

        return builder;
    }

    /// <summary>
    /// Configures OpenTelemetry logging, metrics, and tracing for ASP.NET Core, HTTP clients, and EricksonLopez ecosystem meters and activity sources.
    /// </summary>
    /// <remarks>
    /// Registers meters for <c>EricksonLopez.Outbox</c>, <c>EricksonLopez.Messaging</c>, <c>EricksonLopez.Events</c>,
    /// <c>EricksonLopez.Mediator</c>, and <c>EricksonLopez.Processes</c>, and tracing sources for those components
    /// plus <c>EricksonLopez.SqlBuilder</c>.
    /// </remarks>
    /// <param name="builder">The <see cref="IHostApplicationBuilder"/> to configure.</param>
    /// <returns>The same <paramref name="builder"/> instance for method chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    public static IHostApplicationBuilder ConfigureOpenTelemetry(this IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Logging.AddOpenTelemetry(logging =>
        {
            logging.IncludeFormattedMessage = true;
            logging.IncludeScopes = true;
        });

        builder.Services.AddOpenTelemetry()
            .WithMetrics(metrics =>
            {
                metrics.AddAspNetCoreInstrumentation()
                       .AddHttpClientInstrumentation()
                       .AddMeter(
                           "EricksonLopez.Outbox",
                           "EricksonLopez.Messaging",
                           "EricksonLopez.Events",
                           "EricksonLopez.Mediator",
                           "EricksonLopez.Processes");
            })
            .WithTracing(tracing =>
            {
                tracing.AddAspNetCoreInstrumentation()
                       .AddHttpClientInstrumentation()
                       .AddSource(
                           "EricksonLopez.Outbox",
                           "EricksonLopez.Messaging",
                           "EricksonLopez.Events",
                           "EricksonLopez.Mediator",
                           "EricksonLopez.SqlBuilder",
                           "EricksonLopez.Processes");
            });

        return builder;
    }

    /// <summary>
    /// Registers default health check services with a baseline <c>self</c> liveness check tagged <c>live</c>.
    /// </summary>
    /// <param name="builder">The <see cref="IHostApplicationBuilder"/> to configure.</param>
    /// <returns>The same <paramref name="builder"/> instance for method chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    public static IHostApplicationBuilder AddDefaultHealthChecks(this IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Services.AddHealthChecks()
            .AddCheck("self", () => HealthCheckResult.Healthy(), ["live"]);

        return builder;
    }

    /// <summary>
    /// Maps uncached readiness (<c>/health</c>) and liveness (<c>/alive</c>) health check endpoints to the route builder.
    /// </summary>
    /// <remarks>
    /// <c>/health</c> evaluates all registered health checks, while <c>/alive</c> filters exclusively to checks tagged
    /// with <c>live</c>. Response caching is disabled on both endpoints.
    /// </remarks>
    /// <param name="app">The <see cref="IEndpointRouteBuilder"/> to map health check endpoints onto.</param>
    /// <returns>The same <paramref name="app"/> instance for method chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="app"/> is <see langword="null"/>.</exception>
    public static IEndpointRouteBuilder MapDefaultEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        // Readiness endpoint (all health checks)
        app.MapHealthChecks("/health", new HealthCheckOptions
        {
            AllowCachingResponses = false
        });

        // Liveness endpoint (only checks tagged "live")
        app.MapHealthChecks("/alive", new HealthCheckOptions
        {
            Predicate = r => r.Tags.Contains("live"),
            AllowCachingResponses = false
        });

        return app;
    }
}
