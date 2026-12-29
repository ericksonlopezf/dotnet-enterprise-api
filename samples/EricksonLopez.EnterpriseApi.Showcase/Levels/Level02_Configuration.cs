// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading.Tasks;
using EnterpriseApi.Api.Extensions;
using EnterpriseApi.Application.Common.Interfaces;
using EnterpriseApi.Application.Products.Queries;
using EricksonLopez.EnterpriseApi.Showcase.Support;
using EricksonLopez.Hosting.Aspire;
using EricksonLopez.Mediator;
using EricksonLopez.Transaction;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EricksonLopez.EnterpriseApi.Showcase.Levels;

/// <summary>
/// Level 2 — Complete Configuration, Cross-Cutting Registration &amp; Native AOT JSON Serialization.
/// Demonstrates configuration binding, JWT auth wiring, OpenTelemetry tracing and metrics,
/// Serilog registration, Aspire defaults, DI container validation, and <see cref="ShowcaseJsonContext"/>.
/// </summary>
public sealed class Level02_Configuration : ILevel
{
    /// <inheritdoc/>
    public int LevelNumber => 2;

    /// <inheritdoc/>
    public string Title => "Configuration, Cross-Cutting Wiring & AOT Serialization";

    /// <inheritdoc/>
    public Task RunAsync()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n════════════════════════════════════════════════════════════════════════════════");
        Console.WriteLine(" LEVEL 02: CONFIGURATION, CROSS-CUTTING WIRING & AOT SERIALIZATION");
        Console.WriteLine("════════════════════════════════════════════════════════════════════════════════");
        Console.ResetColor();

        // Ephemeral runtime-generated symmetric key (zero hardcoded production secrets)
        var ephemeralJwtKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

        // 1. In-memory configuration source simulating production appsettings.json
        var configValues = new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = "Host=localhost;Database=enterprise_api_catalog;Username=postgres;Password=postgres",
            ["Jwt:SecretKey"] = ephemeralJwtKey,
            ["Jwt:Issuer"] = "https://ericksonlopez.dev",
            ["Jwt:Audience"] = "https://ericksonlopez.dev/api",
            ["Jwt:ExpiresMinutes"] = "60"
        };

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configValues)
            .Build();

        Console.WriteLine("1. Validating Configuration Keys:");
        Console.WriteLine($"   - DefaultConnection: {configuration.GetConnectionString("DefaultConnection")}");
        Console.WriteLine($"   - Jwt:Issuer: {configuration["Jwt:Issuer"]}");
        Console.WriteLine($"   - Jwt:Audience: {configuration["Jwt:Audience"]}");
        Console.WriteLine($"   - Jwt:ExpiresMinutes: {configuration["Jwt:ExpiresMinutes"]}");

        // 2. Configure WebApplicationBuilder with all EnterpriseApi.Api and Hosting.Aspire extensions
        var builder = WebApplication.CreateBuilder();
        builder.Configuration.AddConfiguration(configuration);

        builder.AddSerilog();
        builder.Services.AddApplication();
        builder.Services.AddInfrastructure(configuration);
        builder.Services.AddAuth(configuration);
        builder.Services.AddOpenTelemetryObservability();
        builder.ConfigureOpenTelemetry();
        builder.AddDefaultHealthChecks();

        // Substitute in-memory ports for standalone execution without live PostgreSQL
        builder.Services.AddSingleton<IProductRepository, InMemoryProductRepository>();
        builder.Services.AddSingleton<ITransactionManager, InMemoryTransactionManager>();
        builder.Services.AddSingleton<ICurrentUser, MockCurrentUser>();

        var app = builder.Build();

        Console.WriteLine("\n2. Service Resolution & DI Container Health Verification:");
        using (var scope = app.Services.CreateScope())
        {
            var sp = scope.ServiceProvider;
            var sender = sp.GetRequiredService<ISender>();
            var repo = sp.GetRequiredService<IProductRepository>();
            var tx = sp.GetRequiredService<ITransactionManager>();
            var currentUser = sp.GetRequiredService<ICurrentUser>();
            var tokenService = sp.GetRequiredService<IJwtTokenService>();

            Console.WriteLine($"   [✓] Resolved ISender: {sender.GetType().Name}");
            Console.WriteLine($"   [✓] Resolved IProductRepository: {repo.GetType().Name}");
            Console.WriteLine($"   [✓] Resolved ITransactionManager: {tx.GetType().Name}");
            Console.WriteLine($"   [✓] Resolved IJwtTokenService: {tokenService.GetType().Name}");
            Console.WriteLine($"   [✓] Resolved ICurrentUser: {currentUser.Email} (IsAuthenticated: {currentUser.IsAuthenticated})");
        }

        // 3. Native AOT Source-Generated JSON Serialization Roundtrip
        Console.WriteLine("\n3. Native AOT Source-Generated JSON Serialization (ShowcaseJsonContext):");
        var sampleDto = new ProductDto(
            Guid.NewGuid(),
            "AOT Calibrated Valve",
            "Trim-safe serialized catalog entry",
            175.50m,
            42,
            true,
            DateTime.UtcNow);

        var json = JsonSerializer.Serialize(sampleDto, ShowcaseJsonContext.Default.ProductDto);
        var roundtripped = JsonSerializer.Deserialize(json, ShowcaseJsonContext.Default.ProductDto);
        if (roundtripped is null || roundtripped.Id != sampleDto.Id)
        {
            throw new InvalidOperationException("Native AOT JSON serialization roundtrip failed.");
        }
        Console.WriteLine($"   Serialized JSON ({json.Length} chars): {json}");
        Console.WriteLine($"   Deserialized DTO: Name='{roundtripped.Name}', Price={roundtripped.Price}");

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("\n [✓] Level 02 Configuration verification completed successfully.");
        Console.ResetColor();
        return Task.CompletedTask;
    }
}
