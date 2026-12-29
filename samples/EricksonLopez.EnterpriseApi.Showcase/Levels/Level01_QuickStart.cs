// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using EnterpriseApi.Api.Endpoints.Products;
using EnterpriseApi.Api.Extensions;
using EnterpriseApi.Application.Common.Interfaces;
using EricksonLopez.Hosting.Aspire;
using EricksonLopez.Transaction;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace EricksonLopez.EnterpriseApi.Showcase.Levels;

/// <summary>
/// Level 1 — Quick Start &amp; Host Bootstrapping.
/// Demonstrates minimal WebApplication setup, Aspire service defaults, Application layer wiring,
/// and endpoint route registration.
/// </summary>
public sealed class Level01_QuickStart : ILevel
{
    /// <inheritdoc/>
    public int LevelNumber => 1;

    /// <inheritdoc/>
    public string Title => "Quick Start & Minimal Host Bootstrapping";

    /// <inheritdoc/>
    public Task RunAsync()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n════════════════════════════════════════════════════════════════════════════════");
        Console.WriteLine(" LEVEL 01: QUICK START & MINIMAL HOST BOOTSTRAPPING");
        Console.WriteLine("════════════════════════════════════════════════════════════════════════════════");
        Console.ResetColor();

        Console.WriteLine("1. Bootstrapping WebApplication with Ecosystem Defaults:");
        var builder = WebApplication.CreateBuilder();

        // Add Aspire service defaults (telemetry, health checks)
        builder.AddEcosystemServiceDefaults();
        Console.WriteLine("   [+] Added Aspire Ecosystem Service Defaults");

        // Add Application layer (mediator, validators, pipeline behaviors)
        builder.Services.AddApplication();
        Console.WriteLine("   [+] Added Application Services (EricksonLopez.Mediator + FluentValidation)");

        // Add minimal required infrastructure dependencies for route inspection
        builder.Services.AddSingleton<IProductRepository, InMemoryProductRepository>();
        builder.Services.AddSingleton<ITransactionManager, InMemoryTransactionManager>();
        builder.Services.AddRouting();
        builder.Services.AddAuthorization();

        var app = builder.Build();

        // Map endpoints
        app.MapDefaultEndpoints();
        app.MapProductEndpoints();
        Console.WriteLine("   [+] Mapped Default Endpoints (/health, /alive)");
        Console.WriteLine("   [+] Mapped Product Endpoints (/api/products)");

        // Inspect registered route endpoints directly from the WebApplication route data sources
        var registeredEndpoints = new List<RouteEndpoint>();
        foreach (var dataSource in ((IEndpointRouteBuilder)app).DataSources)
        {
            registeredEndpoints.AddRange(dataSource.Endpoints.OfType<RouteEndpoint>());
        }

        if (registeredEndpoints.Count == 0)
        {
            throw new InvalidOperationException("Expected registered route endpoints after MapDefaultEndpoints and MapProductEndpoints.");
        }

        Console.WriteLine($"\n2. Verifying Registered Routes ({registeredEndpoints.Count} endpoints):");
        foreach (var route in registeredEndpoints)
        {
            Console.WriteLine($"   - {route.RoutePattern.RawText} (Display: {route.DisplayName})");
        }

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("\n [✓] Level 01 Quick Start completed successfully.");
        Console.ResetColor();
        return Task.CompletedTask;
    }
}
