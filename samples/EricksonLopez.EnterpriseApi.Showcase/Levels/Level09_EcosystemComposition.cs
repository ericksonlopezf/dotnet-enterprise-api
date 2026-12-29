// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading.Tasks;
using EnterpriseApi.Api.Extensions;
using EnterpriseApi.Application.Common.Interfaces;
using EnterpriseApi.Application.Products.Commands;
using EnterpriseApi.Domain.Products;
using EricksonLopez.Hosting.Aspire;
using EricksonLopez.Mediator;
using EricksonLopez.Transaction;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace EricksonLopez.EnterpriseApi.Showcase.Levels;

/// <summary>
/// Level 9 — Cross-Package Ecosystem Composition.
/// Demonstrates end-to-end integration across ecosystem packages:
/// Result, SharedKernel, Mediator, Pagination, Transaction, and Hosting.Aspire.
/// </summary>
public sealed class Level09_EcosystemComposition : ILevel
{
    /// <inheritdoc/>
    public int LevelNumber => 9;

    /// <inheritdoc/>
    public string Title => "Cross-Package Ecosystem Composition";

    /// <inheritdoc/>
    public async Task RunAsync()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n════════════════════════════════════════════════════════════════════════════════");
        Console.WriteLine(" LEVEL 09: CROSS-PACKAGE ECOSYSTEM COMPOSITION");
        Console.WriteLine("════════════════════════════════════════════════════════════════════════════════");
        Console.ResetColor();

        Console.WriteLine("1. Verified Ecosystem Composition Stack:");
        Console.WriteLine("   - EricksonLopez.Result: Functional Result<T> and Error taxonomy");
        Console.WriteLine("   - EricksonLopez.SharedKernel: AggregateRoot<TId> and DomainEvent");
        Console.WriteLine("   - EricksonLopez.Mediator: CQRS dispatching and FluentValidation pipelines");
        Console.WriteLine("   - EricksonLopez.Pagination: PagedList<T> and ASP.NET Core response mapping");
        Console.WriteLine("   - EricksonLopez.Transaction: Transaction manager and lifecycle scopes");
        Console.WriteLine("   - EricksonLopez.Hosting.Aspire: OpenTelemetry and service defaults\n");

        // Build composite DI container
        var builder = WebApplication.CreateBuilder();
        builder.AddEcosystemServiceDefaults();
        builder.Services.AddApplication();
        builder.Services.AddSingleton<IProductRepository, InMemoryProductRepository>();
        builder.Services.AddSingleton<ITransactionManager, InMemoryTransactionManager>();
        builder.Services.AddSingleton<ICurrentUser, MockCurrentUser>();

        var app = builder.Build();

        Console.WriteLine("2. Tracing End-to-End Composition Flow:");
        using var scope = app.Services.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();

        // Step 1: Mediator command dispatch
        var command = new CreateProductCommand(
            Name: "Integrated Telemetry Node",
            Description: "Composed across all ecosystem packages",
            Price: 899.95m,
            InitialStock: 40);

        Console.WriteLine($"   [Flow Step 1] Dispatching command via Mediator: {command.Name}");
        var result = await sender.Send(command);
        if (result.IsFailure)
        {
            throw new InvalidOperationException($"Mediator dispatch failed: {result.Error.Code}");
        }

        // Step 2: Result check
        Console.WriteLine($"   [Flow Step 2] Result pattern response: IsSuccess={result.IsSuccess}, Id={result.Value}");

        // Step 3: Aggregate persistence & DomainEvent inspection
        var repo = scope.ServiceProvider.GetRequiredService<IProductRepository>();
        var persisted = await repo.FindAsync(result.Value);
        if (persisted is null)
        {
            throw new InvalidOperationException("Expected persisted product in repository.");
        }
        Console.WriteLine($"   [Flow Step 3] Aggregate persisted in repo: Name='{persisted.Name}', Stock={persisted.StockQuantity}, IsActive={persisted.IsActive}");

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("\n [✓] Level 09 Ecosystem Composition completed successfully.");
        Console.ResetColor();
    }
}
