// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics;
using System.Threading.Tasks;
using EnterpriseApi.Domain.Products;
using EricksonLopez.Result;

namespace EricksonLopez.EnterpriseApi.Showcase.Levels;

/// <summary>
/// Level 0 — Conceptual Foundations &amp; Clean Architecture Invariants.
/// Demonstrates architectural boundaries, the Result pattern eliminating exception-based control flow,
/// domain invariant encapsulation, and trade-off comparisons.
/// </summary>
public sealed class Level00_Conceptual : ILevel
{
    /// <inheritdoc/>
    public int LevelNumber => 0;

    /// <inheritdoc/>
    public string Title => "Conceptual Foundations & Architectural Invariants";

    /// <inheritdoc/>
    public Task RunAsync()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n════════════════════════════════════════════════════════════════════════════════");
        Console.WriteLine(" LEVEL 00: CONCEPTUAL FOUNDATIONS & ARCHITECTURAL INVARIANTS");
        Console.WriteLine("════════════════════════════════════════════════════════════════════════════════");
        Console.ResetColor();

        Console.WriteLine("1. Problem Statement:");
        Console.WriteLine("   Traditional enterprise APIs suffer from three critical architectural defects:");
        Console.WriteLine("   - Anemic Domain Models: Business logic scattered across controllers and services.");
        Console.WriteLine("   - Exception-Driven Control Flow: Throwing exceptions for predictable business validation,");
        Console.WriteLine("     imposing stack-unwinding latency and heap allocations per failure.");
        Console.WriteLine("   - Hidden Coupling: Reflection-based endpoint discovery and implicit global state.\n");

        Console.WriteLine("2. Clean Architecture Layer Directionality:");
        Console.WriteLine("   Domain  <───  Application  <───  Infrastructure  <───  Api (Presentation)");
        Console.WriteLine("   - Domain: Invariants, AggregateRoot<Guid>, ProductCreatedEvent (Zero infrastructure dependencies).");
        Console.WriteLine("   - Application: Commands, Queries, Handlers, FluentValidation, Port Interfaces.");
        Console.WriteLine("   - Infrastructure: Dapper + Parameterized SQL, Npgsql, JwtTokenService, ProductRepository.");
        Console.WriteLine("   - Api: Minimal API routes, RequestContextMiddleware, OpenTelemetry, Serilog, Hosting.Aspire.\n");

        Console.WriteLine("3. Comparative Profile (Result<T> vs Exceptions):");
        Console.WriteLine("   ┌───────────────────────────┬──────────────┬───────────────┬────────────────┐");
        Console.WriteLine("   │ Approach                  │ Control Flow │ Heap Overhead │ Predictability │");
        Console.WriteLine("   ├───────────────────────────┼──────────────┼───────────────┼────────────────┤");
        Console.WriteLine("   │ Result<Product> Validation│ Explicit     │ Stack struct  │ Deterministic  │");
        Console.WriteLine("   │ Exception Throw / Catch   │ Unwinding    │ Exception obj │ Disruptive     │");
        Console.WriteLine("   └───────────────────────────┴──────────────┴───────────────┴────────────────┘\n");

        Console.WriteLine("4. Compilable Demonstration of Invariant Protection:");

        // Success scenario
        var validResult = Product.Create("Industrial Sensor v1", "Precision IoT telemetry node", 149.99m, 100);
        if (validResult.IsFailure)
        {
            throw new InvalidOperationException($"Expected valid product creation, got {validResult.Error.Code}");
        }
        Console.WriteLine($"   Creating valid product: IsSuccess={validResult.IsSuccess}, Id={validResult.Value.Id}");

        // Invariant failure scenario: negative price
        var invalidPriceResult = Product.Create("Invalid Item", "Negative price item", -10.00m, 5);
        if (invalidPriceResult.IsSuccess)
        {
            throw new InvalidOperationException("Expected negative price to fail validation.");
        }
        Console.WriteLine($"   Creating invalid price: IsFailure={invalidPriceResult.IsFailure}, ErrorCode={invalidPriceResult.Error.Code}, Description={invalidPriceResult.Error.Description}");

        // Invariant failure scenario: empty name
        var invalidNameResult = Product.Create("", "Missing name item", 25.00m, 5);
        if (invalidNameResult.IsSuccess)
        {
            throw new InvalidOperationException("Expected empty name to fail validation.");
        }
        Console.WriteLine($"   Creating empty name: IsFailure={invalidNameResult.IsFailure}, ErrorCode={invalidNameResult.Error.Code}, Description={invalidNameResult.Error.Description}");

        // Invariant failure scenario: name > 200 chars & negative initial stock
        var longNameResult = Product.Create(new string('A', 201), "Too long", 10.00m, 1);
        var negativeStockResult = Product.Create("Valid Name", "Negative stock", 10.00m, -1);
        if (longNameResult.IsSuccess || negativeStockResult.IsSuccess)
        {
            throw new InvalidOperationException("Expected length and stock bounds to fail validation.");
        }
        Console.WriteLine($"   Length & Stock guards: NameTooLong={longNameResult.Error.Code}, InvalidStock={negativeStockResult.Error.Code}");

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("\n [✓] Level 00 Conceptual Walkthrough completed successfully.");
        Console.ResetColor();
        return Task.CompletedTask;
    }
}
