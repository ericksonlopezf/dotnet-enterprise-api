// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading.Tasks;
using EnterpriseApi.Application.Products.Queries;
using EnterpriseApi.Domain.Products;
using EricksonLopez.Pagination;
using EricksonLopez.Pagination.Abstractions;
using EricksonLopez.Pagination.AspNetCore;
using Microsoft.AspNetCore.Http;

namespace EricksonLopez.EnterpriseApi.Showcase.Levels;

/// <summary>
/// Level 7 — Scalability &amp; Streaming Pagination.
/// Demonstrates <see cref="PaginationParameters"/>, <see cref="PagedList{T}"/> projection mapping,
/// metadata verification, and ASP.NET Core <c>ToPagedResponse</c> envelope generation.
/// </summary>
public sealed class Level07_Scalability : ILevel
{
    /// <inheritdoc/>
    public int LevelNumber => 7;

    /// <inheritdoc/>
    public string Title => "Scalability & Streaming Pagination";

    /// <inheritdoc/>
    public async Task RunAsync()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n════════════════════════════════════════════════════════════════════════════════");
        Console.WriteLine(" LEVEL 07: SCALABILITY & STREAMING PAGINATION");
        Console.WriteLine("════════════════════════════════════════════════════════════════════════════════");
        Console.ResetColor();

        var repo = new InMemoryProductRepository();

        // Seed 100 catalog products
        const int totalItems = 100;
        Console.WriteLine($"1. Seeding {totalItems} Catalog Products into In-Memory Store...");
        for (int i = 1; i <= totalItems; i++)
        {
            string category = (i % 3 == 0) ? "Industrial" : (i % 2 == 0) ? "Consumer" : "Embedded";
            var product = Product.Create(
                $"{category} Telemetry Unit #{i:D3}",
                $"High-reliability sensor model {i} for {category.ToLowerInvariant()} deployment",
                100.00m + (i * 2.5m),
                50 + i).Value;

            await repo.AddAsync(product);
        }

        Console.WriteLine("\n2. Querying Page 1 (PageSize = 10, Search = 'Industrial'):");
        var page1Params = PaginationParameters.Create(1, 10);
        var page1 = await repo.GetPagedAsync(page1Params, search: "Industrial");

        Console.WriteLine($"   Total Matching Items: {page1.TotalCount}");
        Console.WriteLine($"   Total Pages: {page1.TotalPages}");
        Console.WriteLine($"   Current Page: {page1.Page}");
        Console.WriteLine($"   Has Next Page: {page1.HasNextPage}");
        Console.WriteLine($"   Has Previous Page: {page1.HasPreviousPage}");
        Console.WriteLine($"   Items on Current Page: {page1.Count}");

        Console.WriteLine("\n3. Projecting Domain Entities to ProductDto via PagedList.Map & ToPagedResponse:");
        var dtoPage = page1.Map(p => new ProductDto(
            p.Id, p.Name, p.Description, p.Price, p.StockQuantity, p.IsActive, p.CreatedAt));

        foreach (var item in dtoPage)
        {
            Console.WriteLine($"   - {item.Name} | {item.Price:C} | Stock: {item.StockQuantity}");
        }

        var httpContext = new DefaultHttpContext();
        httpContext.Request.Scheme = "https";
        httpContext.Request.Host = new HostString("api.ericksonlopez.dev");
        httpContext.Request.Path = "/api/products";
        var pagedResponse = dtoPage.ToPagedResponse(httpContext.Request);
        Console.WriteLine($"   PagedResponse: Page={pagedResponse.Page}, PageSize={pagedResponse.PageSize}, NextPageUrl={pagedResponse.NextPageUrl}");

        Console.WriteLine("\n4. Querying Last Page:");
        int lastPageNumber = (int)(page1.TotalPages ?? 1L);
        var lastPageParams = PaginationParameters.Create(lastPageNumber, 10);
        var lastPage = await repo.GetPagedAsync(lastPageParams, search: "Industrial");
        if (lastPage.HasNextPage || !lastPage.HasPreviousPage)
        {
            throw new InvalidOperationException("Unexpected pagination flags on last page.");
        }
        Console.WriteLine($"   Page {lastPage.Page}/{lastPage.TotalPages}: HasNextPage={lastPage.HasNextPage}, HasPreviousPage={lastPage.HasPreviousPage}");

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("\n [✓] Level 07 Scalability completed successfully.");
        Console.ResetColor();
    }
}
