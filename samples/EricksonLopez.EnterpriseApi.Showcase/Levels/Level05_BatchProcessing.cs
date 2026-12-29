// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using EnterpriseApi.Api.Extensions;
using EnterpriseApi.Application.Common.Interfaces;
using EnterpriseApi.Application.Products.Commands;
using EnterpriseApi.Application.Products.Queries;
using EnterpriseApi.Domain.Products;
using EricksonLopez.Hosting.Aspire;
using EricksonLopez.Mediator;
using EricksonLopez.Transaction;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace EricksonLopez.EnterpriseApi.Showcase.Levels;

/// <summary>
/// Level 5 — Background &amp; Batch Processing.
/// Demonstrates readiness/liveness health checks and high-throughput concurrent batch operations
/// with explicit <see cref="CancellationToken"/> propagation.
/// </summary>
public sealed class Level05_BatchProcessing : ILevel
{
    /// <inheritdoc/>
    public int LevelNumber => 5;

    /// <inheritdoc/>
    public string Title => "Batch Processing, Health Checks & Concurrency";

    /// <inheritdoc/>
    public async Task RunAsync()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n════════════════════════════════════════════════════════════════════════════════");
        Console.WriteLine(" LEVEL 05: BATCH PROCESSING, HEALTH CHECKS & CONCURRENCY");
        Console.WriteLine("════════════════════════════════════════════════════════════════════════════════");
        Console.ResetColor();

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));

        // 1. Health checks demonstration
        Console.WriteLine("1. Inspecting Ecosystem Health Checks:");
        var builder = WebApplication.CreateBuilder();
        builder.AddDefaultHealthChecks();
        var app = builder.Build();

        var healthService = app.Services.GetRequiredService<HealthCheckService>();
        var readinessReport = await healthService.CheckHealthAsync(cts.Token);
        var livenessReport = await healthService.CheckHealthAsync(r => r.Tags.Contains("live"), cts.Token);
        if (readinessReport.Status != HealthStatus.Healthy || livenessReport.Status != HealthStatus.Healthy)
        {
            throw new InvalidOperationException("Expected healthy readiness and liveness reports.");
        }
        Console.WriteLine($"   Readiness (/health) Status: {readinessReport.Status}");
        Console.WriteLine($"   Liveness (/alive) Status: {livenessReport.Status}");

        // 2. High-throughput concurrent stock adjustments
        Console.WriteLine("\n2. High-Throughput Batch Processing (Concurrent Stock Adjustments):");
        var services = new ServiceCollection();
        services.AddApplication();
        var repo = new InMemoryProductRepository();
        services.AddSingleton<IProductRepository>(repo);
        services.AddSingleton<ITransactionManager, InMemoryTransactionManager>();
        services.AddSingleton<ICurrentUser, MockCurrentUser>();

        using var sp = services.BuildServiceProvider();
        var sender = sp.GetRequiredService<ISender>();

        // Seed 10 products atomically via vectorized CreateProductsBatchCommand (PostgreSQL UNNEST contract)
        const int productCount = 10;
        var batchItems = Enumerable.Range(0, productCount)
            .Select(i => new CreateProductBatchItem(
                $"Batch Product #{i:D2}",
                "Batch processing demonstration item",
                50.00m + i,
                100))
            .ToArray();

        var batchCreateResult = await sender.Send(new CreateProductsBatchCommand(batchItems), cts.Token);
        if (batchCreateResult.IsFailure || batchCreateResult.Value.Count != productCount)
        {
            throw new InvalidOperationException("Expected CreateProductsBatchCommand to create all 10 products.");
        }

        var productIds = batchCreateResult.Value.ToArray();
        var batchReadResult = await sender.Send(new GetProductsByIdsQuery([productIds[9], productIds[0]]), cts.Token);
        if (batchReadResult.IsFailure || batchReadResult.Value.Count != 2 || batchReadResult.Value[0].Id != productIds[9])
        {
            throw new InvalidOperationException("Expected GetProductsByIdsQuery to preserve caller lookup order.");
        }
        Console.WriteLine($"   Seeded {productCount} products via CreateProductsBatchCommand and verified ordered GetProductsByIdsQuery.");

        // Execute 50 concurrent stock adjustment commands across products
        const int batchSize = 50;
        var sw = Stopwatch.StartNew();
        var tasks = Enumerable.Range(0, batchSize).Select(async index =>
        {
            var targetId = productIds[index % productCount];
            var delta = (index % 2 == 0) ? 5 : -2;
            var cmd = new AdjustStockCommand(targetId, delta);
            var res = await sender.Send(cmd, cts.Token);
            return res.IsSuccess;
        });

        var results = await Task.WhenAll(tasks);
        sw.Stop();

        int successCount = results.Count(s => s);
        if (successCount != batchSize)
        {
            throw new InvalidOperationException($"Expected {batchSize}/{batchSize} batch commands to succeed, got {successCount}.");
        }
        Console.WriteLine($"   Dispatched {batchSize} concurrent AdjustStock commands in {sw.Elapsed.TotalMilliseconds:F2} ms");
        Console.WriteLine($"   Success Rate: {successCount}/{batchSize} ({(successCount * 100.0 / batchSize):F1}%)");

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("\n [✓] Level 05 Batch Processing completed successfully.");
        Console.ResetColor();
    }
}
