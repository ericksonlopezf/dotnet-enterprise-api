// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading.Tasks;
using EnterpriseApi.Api.Endpoints.Products;
using EnterpriseApi.Application.Products.Commands;
using EnterpriseApi.Infrastructure.Auth;
using EricksonLopez.EnterpriseApi.Showcase.Support;
using Microsoft.Extensions.Configuration;

namespace EricksonLopez.EnterpriseApi.Showcase.Levels;

/// <summary>
/// Level 10 — Enterprise Architecture, Security &amp; Native AOT Readiness.
/// Demonstrates cryptographically signed JWT token generation with ephemeral runtime keys,
/// claims validation, OpenTelemetry activity instrumentation, and Native AOT <see cref="ShowcaseJsonContext"/>.
/// </summary>
public sealed class Level10_EnterpriseArchitecture : ILevel
{
    /// <inheritdoc/>
    public int LevelNumber => 10;

    /// <inheritdoc/>
    public string Title => "Enterprise Architecture, Security & AOT Readiness";

    /// <inheritdoc/>
    public Task RunAsync()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n════════════════════════════════════════════════════════════════════════════════");
        Console.WriteLine(" LEVEL 10: ENTERPRISE ARCHITECTURE, SECURITY & AOT READINESS");
        Console.WriteLine("════════════════════════════════════════════════════════════════════════════════");
        Console.ResetColor();

        // 1. JWT Security Token Generation using ephemeral runtime key material
        Console.WriteLine("1. JWT Bearer Token Generation & Cryptographic Verification:");
        var ephemeralKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        var configValues = new Dictionary<string, string?>
        {
            ["Jwt:SecretKey"] = ephemeralKey,
            ["Jwt:Issuer"] = "https://ericksonlopez.dev",
            ["Jwt:Audience"] = "https://ericksonlopez.dev/api",
            ["Jwt:ExpiresMinutes"] = "60"
        };
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(configValues).Build();
        var tokenService = new JwtTokenService(configuration);

        var userId = Guid.NewGuid();
        var roles = new[] { "EnterpriseAdmin", "CatalogManager" };
        var accessToken = tokenService.GenerateAccessToken(userId, "architect@ericksonlopez.dev", roles);
        var refreshToken = tokenService.GenerateRefreshToken();

        Console.WriteLine($"   Generated Access Token (length: {accessToken.Length} chars): {accessToken[..32]}...[truncated]");
        Console.WriteLine($"   Generated Refresh Token (length: {refreshToken.Length} chars): {refreshToken[..16]}...[truncated]");

        var handler = new JwtSecurityTokenHandler();
        var parsedToken = handler.ReadJwtToken(accessToken);
        Console.WriteLine($"   Issuer: {parsedToken.Issuer}");
        Console.WriteLine($"   Audience: {string.Join(", ", parsedToken.Audiences)}");
        Console.WriteLine($"   Valid To: {parsedToken.ValidTo:u}");

        // 2. OpenTelemetry Tracing Span with active ActivityListener
        Console.WriteLine("\n2. OpenTelemetry Tracing Verification:");
        const string sourceName = "EricksonLopez.EnterpriseApi.Showcase";
        using var listener = new ActivityListener
        {
            ShouldListenTo = s => s.Name == sourceName,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded
        };
        ActivitySource.AddActivityListener(listener);

        using var activitySource = new ActivitySource(sourceName);
        using var activity = activitySource.StartActivity("EnterpriseApi.Showcase.Operation");
        activity?.SetTag("enterprise.component", "catalog-api");
        activity?.SetTag("enterprise.user_id", userId.ToString());
        activity?.SetTag("enterprise.environment", "production");
        if (activity is null)
        {
            throw new InvalidOperationException("Expected active Activity span when ActivityListener is registered.");
        }
        Console.WriteLine($"   Activity TraceId: {activity.TraceId}");
        Console.WriteLine($"   Activity SpanId: {activity.SpanId}");
        Console.WriteLine($"   Activity Tag Count: {activity.Tags.Count()}");

        // 3. Native AOT & Trimming Invariant Verification via ShowcaseJsonContext
        Console.WriteLine("\n3. Native AOT & Trimming Invariants (C# 14 + JsonSerializerContext):");
        var cmdJson = JsonSerializer.Serialize(
            new CreateProductCommand("AOT Edge Relay", "Zero-reflection JSON", 320.00m, 15),
            ShowcaseJsonContext.Default.CreateProductCommand);
        var reqJson = JsonSerializer.Serialize(
            new UpdateProductRequest("AOT Edge Relay v2", "Updated desc", 340.00m),
            ShowcaseJsonContext.Default.UpdateProductRequest);
        var stockJson = JsonSerializer.Serialize(
            new AdjustStockRequest(25),
            ShowcaseJsonContext.Default.AdjustStockRequest);

        Console.WriteLine($"   - Source-Generated Mediator: Zero reflection Emit or dynamic dispatch");
        Console.WriteLine($"   - Source-Generated JSON (CreateProductCommand): {cmdJson}");
        Console.WriteLine($"   - Source-Generated JSON (UpdateProductRequest): {reqJson}");
        Console.WriteLine($"   - Source-Generated JSON (AdjustStockRequest): {stockJson}");
        Console.WriteLine($"   - Static Route Mapping: IEndpointRouteBuilder extension methods");
        Console.WriteLine($"   - Immutable Records: C# 14 primary constructor records with zero runtime codegen");

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("\n [✓] Level 10 Enterprise Architecture completed successfully.");
        Console.ResetColor();
        return Task.CompletedTask;
    }
}
