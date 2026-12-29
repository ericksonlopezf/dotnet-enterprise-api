// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading.Tasks;
using EnterpriseApi.Application.Common.Interfaces;
using EnterpriseApi.Domain.Products;
using EricksonLopez.Transaction;

namespace EricksonLopez.EnterpriseApi.Showcase.Levels;

/// <summary>
/// Level 8 — Customization &amp; Port Substitution.
/// Demonstrates hexagonal architecture extensibility by swapping out infrastructure adapters
/// (<see cref="IProductRepository"/>, <see cref="ICurrentUser"/>, and <see cref="ITransactionManager"/>)
/// without modifying domain or application use cases.
/// </summary>
public sealed class Level08_Customization : ILevel
{
    /// <inheritdoc/>
    public int LevelNumber => 8;

    /// <inheritdoc/>
    public string Title => "Customization & Hexagonal Port Substitution";

    /// <inheritdoc/>
    public async Task RunAsync()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n════════════════════════════════════════════════════════════════════════════════");
        Console.WriteLine(" LEVEL 08: CUSTOMIZATION & HEXAGONAL PORT SUBSTITUTION");
        Console.WriteLine("════════════════════════════════════════════════════════════════════════════════");
        Console.ResetColor();

        Console.WriteLine("1. Hexagonal Port Substitution (Dependency Inversion Principle):");
        Console.WriteLine("   Application contracts are defined as pure interfaces:");
        Console.WriteLine("   - IProductRepository (ProductRepository vs InMemoryProductRepository)");
        Console.WriteLine("   - ICurrentUser (HttpContextCurrentUser vs MockCurrentUser)");
        Console.WriteLine("   - ITransactionManager (TransactionManager vs InMemoryTransactionManager)\n");

        Console.WriteLine("2. Demonstrating Aggregate Reconstitution (Default vs Explicit updatedAt):");
        var externalId = Guid.NewGuid();
        var createdAt = DateTime.UtcNow.AddDays(-30);
        var updatedAt = DateTime.UtcNow.AddDays(-2);

        // Overload/default-arg call 1: updatedAt omitted (null)
        var initialReconstituted = Product.Reconstitute(
            id: Guid.NewGuid(),
            name: "Archived Relay Unit",
            description: "Hydrated without updatedAt",
            price: 120.00m,
            stockQuantity: 8,
            isActive: true,
            createdAt: createdAt);

        // Overload/default-arg call 2: explicit updatedAt
        var reconstitutedProduct = Product.Reconstitute(
            id: externalId,
            name: "Reconstituted Turbine Controller",
            description: "Hydrated from external archival database row",
            price: 1250.00m,
            stockQuantity: 14,
            isActive: true,
            createdAt: createdAt,
            updatedAt: updatedAt);

        if (initialReconstituted.UpdatedAt is not null || reconstitutedProduct.UpdatedAt != updatedAt)
        {
            throw new InvalidOperationException("Product.Reconstitute UpdatedAt mismatch.");
        }

        Console.WriteLine($"   Reconstituted (default updatedAt): UpdatedAt={initialReconstituted.UpdatedAt?.ToString("u") ?? "null"}, IsActive={initialReconstituted.IsActive}");
        Console.WriteLine($"   Reconstituted Product ID: {reconstitutedProduct.Id}");
        Console.WriteLine($"   Name: {reconstitutedProduct.Name}, Price: {reconstitutedProduct.Price:C}, Stock: {reconstitutedProduct.StockQuantity}");
        Console.WriteLine($"   CreatedAt: {reconstitutedProduct.CreatedAt:u}, UpdatedAt: {reconstitutedProduct.UpdatedAt:u}");

        // Modify reconstituted aggregate
        var modResult = reconstitutedProduct.AddStock(6);
        Console.WriteLine($"   Added stock: IsSuccess={modResult.IsSuccess}, New Stock={reconstitutedProduct.StockQuantity}");

        // 3. Custom ITransactionManager execution overloads & savepoint lifecycle
        Console.WriteLine("\n3. Custom ITransactionManager Seam Verification:");
        ITransactionManager txManager = new InMemoryTransactionManager();
        await txManager.ExecuteAsync(async ctx =>
        {
            var sp = await ctx.CreateSavepointAsync("sp_custom_port");
            await sp.ReleaseAsync();
        });
        int computed = await txManager.ExecuteAsync(() => Task.FromResult(42));
        Console.WriteLine($"   Transaction ExecuteAsync overloads verified (computed={computed}).");

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("\n [✓] Level 08 Customization completed successfully.");
        Console.ResetColor();
    }
}
