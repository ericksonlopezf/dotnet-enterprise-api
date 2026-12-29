// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading.Tasks;
using EnterpriseApi.Api.Extensions;
using EnterpriseApi.Application.Common.Interfaces;
using EnterpriseApi.Application.Products.Commands;
using EnterpriseApi.Domain.Products;
using EricksonLopez.Mediator;
using EricksonLopez.Result;
using EricksonLopez.Transaction;
using Microsoft.Extensions.DependencyInjection;

namespace EricksonLopez.EnterpriseApi.Showcase.Levels;

/// <summary>
/// Level 6 — Invariant Enforcement, Mediator FluentValidation &amp; ProblemDetails.
/// Demonstrates the Result pattern eliminating exceptions for control flow,
/// zero-reflection pipeline validation interception, and RFC 7807/9457 error representation.
/// </summary>
public sealed class Level06_ErrorHandling : ILevel
{
    /// <inheritdoc/>
    public int LevelNumber => 6;

    /// <inheritdoc/>
    public string Title => "Error Handling & ProblemDetails via Result Pattern";

    /// <inheritdoc/>
    public async Task RunAsync()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n════════════════════════════════════════════════════════════════════════════════");
        Console.WriteLine(" LEVEL 06: ERROR HANDLING & PROBLEM DETAILS VIA RESULT PATTERN");
        Console.WriteLine("════════════════════════════════════════════════════════════════════════════════");
        Console.ResetColor();

        var services = new ServiceCollection();
        services.AddApplication();
        var repo = new InMemoryProductRepository();
        services.AddSingleton<IProductRepository>(repo);
        services.AddSingleton<ITransactionManager, InMemoryTransactionManager>();
        services.AddSingleton<ICurrentUser, MockCurrentUser>();

        using var sp = services.BuildServiceProvider();
        var sender = sp.GetRequiredService<ISender>();

        Console.WriteLine("1. Mediator FluentValidation Pipeline Interception (Zero-Reflection Result):");
        var invalidCommand = new CreateProductCommand(
            Name: "",
            Description: "Some description",
            Price: -50.0m,
            InitialStock: -10);

        var validationResult = await sender.Send(invalidCommand);
        if (validationResult.IsSuccess || validationResult.Error.Type != ErrorType.Validation)
        {
            throw new InvalidOperationException("Expected Validation error from CreateProductValidator pipeline.");
        }
        Console.WriteLine($"   [MediatorValidation] IsFailure={validationResult.IsFailure}, Type={validationResult.Error.Type}");
        Console.WriteLine($"   Error Code: {validationResult.Error.Code}");
        Console.WriteLine($"   Error Description: {validationResult.Error.Description}");
        foreach (var inner in validationResult.Error.InnerErrors)
        {
            Console.WriteLine($"   - {inner.Code}: {inner.Description}");
        }

        Console.WriteLine("\n2. Domain Invariant Violation (Insufficient Stock & Invalid Quantity):");
        var product = Product.Create("Limited Edition Sensor", "Only 5 available", 100.00m, 5).Value;
        await repo.AddAsync(product);

        var adjustCommand = new AdjustStockCommand(product.Id, -10);
        var adjustResult = await sender.Send(adjustCommand);
        if (adjustResult.IsSuccess)
        {
            throw new InvalidOperationException("Expected insufficient stock failure.");
        }
        Console.WriteLine($"   AdjustResult: IsFailure={adjustResult.IsFailure}");
        Console.WriteLine($"   Error Code: {adjustResult.Error.Code}");
        Console.WriteLine($"   Error Description: {adjustResult.Error.Description}");

        var invalidAddResult = product.AddStock(0);
        var invalidRemoveResult = product.RemoveStock(0);
        if (invalidAddResult.IsSuccess || invalidRemoveResult.IsSuccess)
        {
            throw new InvalidOperationException("Expected non-positive quantity checks to fail.");
        }
        Console.WriteLine($"   Zero-quantity guards: Add={invalidAddResult.Error.Code}, Remove={invalidRemoveResult.Error.Code}");

        Console.WriteLine("\n3. Not Found Error Representation:");
        var nonExistentId = Guid.NewGuid();
        var updateCommand = new UpdateProductCommand(nonExistentId, "Ghost Item", "Does not exist", 99.0m);
        var updateResult = await sender.Send(updateCommand);
        if (updateResult.IsSuccess || updateResult.Error.Type != ErrorType.NotFound)
        {
            throw new InvalidOperationException("Expected NotFound error for missing product.");
        }
        Console.WriteLine($"   UpdateResult: IsFailure={updateResult.IsFailure}, Type={updateResult.Error.Type}");
        Console.WriteLine($"   Error Code: {updateResult.Error.Code}");
        Console.WriteLine($"   Error Description: {updateResult.Error.Description}");

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("\n [✓] Level 06 Error Handling completed successfully without throwing exceptions.");
        Console.ResetColor();
    }
}
