// Copyright © Erickson Lopez. MIT License.
using System;
using System.IO;
using System.Threading.Tasks;
using EnterpriseApi.Api.Endpoints.Products;
using EnterpriseApi.Api.Middleware;
using EnterpriseApi.Application.Common.Interfaces;
using Microsoft.AspNetCore.Http;

namespace EricksonLopez.EnterpriseApi.Showcase.Levels;

/// <summary>
/// Level 4 — Advanced Integration &amp; Modular Minimal APIs.
/// Demonstrates native route group modularization, <see cref="RequestContextMiddleware"/> correlation propagation
/// (generated and preserved incoming headers), request DTO payloads, and <see cref="ICurrentUser"/> context.
/// </summary>
public sealed class Level04_AdvancedIntegration : ILevel
{
    /// <inheritdoc/>
    public int LevelNumber => 4;

    /// <inheritdoc/>
    public string Title => "Advanced Integration & Modular Minimal APIs";

    /// <inheritdoc/>
    public async Task RunAsync()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n════════════════════════════════════════════════════════════════════════════════");
        Console.WriteLine(" LEVEL 04: ADVANCED INTEGRATION & MODULAR MINIMAL APIS");
        Console.WriteLine("════════════════════════════════════════════════════════════════════════════════");
        Console.ResetColor();

        Console.WriteLine("1. Architectural Comparison: Native Route Groups vs. Reflection Module Scanning:");
        Console.WriteLine("   ┌────────────────────────┬─────────────────────────────┬─────────────────────────────┐");
        Console.WriteLine("   │ Architectural Aspect   │ Native Route Groups         │ Dynamic Module Scanning     │");
        Console.WriteLine("   ├────────────────────────┼─────────────────────────────┼─────────────────────────────┤");
        Console.WriteLine("   │ Trimming & Native AOT  │ 100% Trim-Safe (Static AST) │ Requires dynamic reflection │");
        Console.WriteLine("   │ Assembly Scanning      │ Zero assembly scanning      │ Scans assemblies at boot    │");
        Console.WriteLine("   │ Cold Start Overhead    │ Direct delegate wiring      │ Runtime discovery sweep     │");
        Console.WriteLine("   │ External Dependencies  │ 0 external NuGet packages   │ Third-party coupling        │");
        Console.WriteLine("   └────────────────────────┴─────────────────────────────┴─────────────────────────────┘\n");

        Console.WriteLine("2. Request DTO Contract Instantiation:");
        var updateRequest = new UpdateProductRequest("Smart Hub Pro", "Central edge controller", 299.99m);
        var adjustRequest = new AdjustStockRequest(50);
        Console.WriteLine($"   UpdateProductRequest: Name='{updateRequest.Name}', Price={updateRequest.Price:C}");
        Console.WriteLine($"   AdjustStockRequest: Quantity={adjustRequest.Quantity}\n");

        Console.WriteLine("3. RequestContextMiddleware Correlation ID Generation & Propagation:");
        var middleware = new RequestContextMiddleware(innerContext =>
        {
            Console.WriteLine($"   [Middleware Pipeline] TraceIdentifier: {innerContext.TraceIdentifier}");
            return Task.CompletedTask;
        });

        // Case A: No incoming X-Correlation-Id header -> generates new correlation ID
        var generatedContext = new DefaultHttpContext();
        generatedContext.Response.Body = new MemoryStream();
        await middleware.InvokeAsync(generatedContext);
        var generatedHeader = generatedContext.Response.Headers["X-Correlation-Id"].ToString();
        if (string.IsNullOrWhiteSpace(generatedHeader))
        {
            throw new InvalidOperationException("Expected RequestContextMiddleware to generate X-Correlation-Id.");
        }
        Console.WriteLine($"   Generated X-Correlation-Id Header: {generatedHeader}");

        // Case B: Existing incoming X-Correlation-Id header -> preserves caller ID
        const string callerCorrelationId = "corr-enterprise-api-0042";
        var propagatedContext = new DefaultHttpContext();
        propagatedContext.Request.Headers["X-Correlation-Id"] = callerCorrelationId;
        propagatedContext.Response.Body = new MemoryStream();
        await middleware.InvokeAsync(propagatedContext);
        var propagatedHeader = propagatedContext.Response.Headers["X-Correlation-Id"].ToString();
        if (propagatedHeader != callerCorrelationId)
        {
            throw new InvalidOperationException("Expected RequestContextMiddleware to preserve incoming X-Correlation-Id.");
        }
        Console.WriteLine($"   Preserved X-Correlation-Id Header: {propagatedHeader}");

        // 4. ICurrentUser authenticated vs anonymous state
        ICurrentUser authenticatedUser = new MockCurrentUser();
        ICurrentUser anonymousUser = new MockCurrentUser { UserId = null, Email = null, IsAuthenticated = false };
        Console.WriteLine($"\n4. ICurrentUser Context:");
        Console.WriteLine($"   Authenticated: {authenticatedUser.IsAuthenticated}, Email={authenticatedUser.Email}");
        Console.WriteLine($"   Anonymous:     {anonymousUser.IsAuthenticated}, UserId={anonymousUser.UserId}");

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("\n [✓] Level 04 Advanced Integration completed successfully.");
        Console.ResetColor();
    }
}
