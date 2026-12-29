// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading.Tasks;
using EnterpriseApi.Api.Extensions;
using EnterpriseApi.Application.Common.Interfaces;
using EnterpriseApi.Application.Products.Commands;
using EnterpriseApi.Application.Products.Queries;
using EricksonLopez.Mediator;
using EricksonLopez.Transaction;
using Microsoft.Extensions.DependencyInjection;

namespace EricksonLopez.EnterpriseApi.Showcase.Levels;

/// <summary>
/// Level 3 — Real-World Use Cases &amp; CQRS Flow.
/// Demonstrates the full product lifecycle: Creation, Querying, Updating, Paging, and Stock Adjustment
/// via Mediator Command and Query handlers.
/// </summary>
public sealed class Level03_RealWorldUseCases : ILevel
{
    /// <inheritdoc/>
    public int LevelNumber => 3;

    /// <inheritdoc/>
    public string Title => "Real-World Use Cases & CQRS Lifecycle";

    /// <inheritdoc/>
    public async Task RunAsync()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n════════════════════════════════════════════════════════════════════════════════");
        Console.WriteLine(" LEVEL 03: REAL-WORLD USE CASES & CQRS LIFECYCLE");
        Console.WriteLine("════════════════════════════════════════════════════════════════════════════════");
        Console.ResetColor();

        // Setup container
        var services = new ServiceCollection();
        services.AddApplication();
        services.AddSingleton<IProductRepository, InMemoryProductRepository>();
        services.AddSingleton<ITransactionManager, InMemoryTransactionManager>();
        services.AddSingleton<ICurrentUser, MockCurrentUser>();

        using var serviceProvider = services.BuildServiceProvider();
        var sender = serviceProvider.GetRequiredService<ISender>();

        Console.WriteLine("1. Dispatching CreateProductCommand:");
        var createCmd = new CreateProductCommand(
            Name: "Edge Gateway Pro",
            Description: "Ruggedized industrial IoT gateway with dual 5G uplink",
            Price: 499.00m,
            InitialStock: 25);

        var createResult = await sender.Send(createCmd);
        if (createResult.IsFailure)
        {
            throw new InvalidOperationException($"CreateProductCommand failed: {createResult.Error.Code}");
        }
        Console.WriteLine($"   Result: IsSuccess={createResult.IsSuccess}, ProductId={createResult.Value}");
        var productId = createResult.Value;

        Console.WriteLine("\n2. Dispatching GetProductByIdQuery:");
        var getQuery = new GetProductByIdQuery(productId);
        var getResult = await sender.Send(getQuery);
        if (getResult.IsFailure)
        {
            throw new InvalidOperationException($"GetProductByIdQuery failed: {getResult.Error.Code}");
        }
        Console.WriteLine($"   Result: IsSuccess={getResult.IsSuccess}");
        Console.WriteLine($"   Found: Name='{getResult.Value.Name}', Price={getResult.Value.Price:C}, Stock={getResult.Value.StockQuantity}");

        Console.WriteLine("\n3. Dispatching UpdateProductCommand:");
        var updateCmd = new UpdateProductCommand(
            Id: productId,
            Name: "Edge Gateway Pro v2",
            Description: "Ruggedized industrial IoT gateway with satellite fallback",
            Price: 549.00m);

        var updateResult = await sender.Send(updateCmd);
        if (updateResult.IsFailure)
        {
            throw new InvalidOperationException($"UpdateProductCommand failed: {updateResult.Error.Code}");
        }
        Console.WriteLine($"   Result: IsSuccess={updateResult.IsSuccess}");

        Console.WriteLine("\n4. Dispatching AdjustStockCommand (+15 units):");
        var adjustCmd = new AdjustStockCommand(productId, 15);
        var adjustResult = await sender.Send(adjustCmd);
        if (adjustResult.IsFailure)
        {
            throw new InvalidOperationException($"AdjustStockCommand failed: {adjustResult.Error.Code}");
        }
        Console.WriteLine($"   Result: IsSuccess={adjustResult.IsSuccess}");

        Console.WriteLine("\n5. Dispatching GetProductsPagedQuery:");
        var pagedQuery = new GetProductsPagedQuery(Page: 1, PageSize: 10, Search: "Gateway");
        var pagedResult = await sender.Send(pagedQuery);
        if (pagedResult.IsFailure)
        {
            throw new InvalidOperationException($"GetProductsPagedQuery failed: {pagedResult.Error.Code}");
        }
        Console.WriteLine($"   Result: IsSuccess={pagedResult.IsSuccess}, TotalCount={pagedResult.Value.TotalCount}, ItemsCount={pagedResult.Value.Count}");
        foreach (var item in pagedResult.Value)
        {
            Console.WriteLine($"   - [{item.Id}] {item.Name} | {item.Price:C} | Stock: {item.StockQuantity}");
        }

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("\n [✓] Level 03 Real-World Use Cases completed successfully.");
        Console.ResetColor();
    }
}
