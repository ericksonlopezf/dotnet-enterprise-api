# Enterprise API Scenario Cookbooks — EricksonLopez.EnterpriseApi

> **Category**: D — Enterprise Reference Consumer (`<IsPackable>false</IsPackable>`)  
> **Target Framework**: `.NET 10.0` (`net10.0`, C# 14)  
> **Source of Truth**: Grounded strictly in [api-inventory.md](showcase/api-inventory.md) and [functional-map.md](showcase/functional-map.md).

---

## Recipe 1: Bootstrapping the Minimal API Host with Application, Infrastructure, and Aspire Defaults

### Problem
A production microservice host must wire CQRS handlers, FluentValidation pipelines, PostgreSQL Dapper repositories, JWT authentication, OpenTelemetry instrumentation, Serilog structured logging, and liveness/readiness probes in a deterministic startup sequence without reflection-based assembly scanning.

### Solution
Compose `ServiceCollectionExtensions` (`AddSerilog`, `AddApplication`, `AddInfrastructure`, `AddAuth`, `AddOpenTelemetryObservability`) together with `EcosystemServiceDefaultsExtensions` (`AddEcosystemServiceDefaults`, `MapDefaultEndpoints`) and `ProductEndpoints.MapProductEndpoints`.

### Complete Code
```csharp
// Copyright © Erickson Lopez. MIT License.
using EnterpriseApi.Api.Endpoints.Products;
using EnterpriseApi.Api.Extensions;
using EnterpriseApi.Api.Middleware;
using EricksonLopez.Hosting.Aspire;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace EricksonLopez.EnterpriseApi.Cookbook;

public static class HostBootstrapRecipe
{
    public static WebApplication BuildHost(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.AddSerilog();
        builder.AddEcosystemServiceDefaults();
        builder.Services.AddApplication();
        builder.Services.AddInfrastructure(builder.Configuration);
        builder.Services.AddAuth(builder.Configuration);
        builder.Services.AddOpenTelemetryObservability();
        builder.Services.AddProblemDetails();

        var app = builder.Build();
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseMiddleware<RequestContextMiddleware>();

        app.MapDefaultEndpoints();
        app.MapProductEndpoints();

        return app;
    }
}
```

### Explanation
1. `builder.AddSerilog()` binds structured Serilog logging from `IConfiguration`.
2. `builder.AddEcosystemServiceDefaults()` configures OpenTelemetry logging, metrics, and tracing along with the `"self"` liveness health check.
3. `builder.Services.AddApplication()` registers `EricksonLopez.Mediator`, `CreateProductValidator`, `UpdateProductValidator`, and the validation failure factory for `Guid`.
4. `builder.Services.AddInfrastructure(builder.Configuration)` registers scoped `NpgsqlConnection`, `ProductRepository`, `TransactionManager`, `JwtTokenService`, and `ICurrentUser`.
5. `builder.Services.AddAuth(builder.Configuration)` configures strict JWT Bearer validation (`ClockSkew = TimeSpan.Zero`).
6. `app.MapDefaultEndpoints()` and `app.MapProductEndpoints()` register `/health`, `/alive`, and the `/api/products` Minimal API route group.

### Best Practices
- Register `app.UseExceptionHandler()` and `app.UseStatusCodePages()` before custom middleware (`RequestContextMiddleware`) so unhandled exceptions never leak stack traces.
- Keep `NpgsqlConnection` registered with `ServiceLifetime.Scoped` via `AddInfrastructure` so connections are recycled per HTTP request.

### Common Pitfalls
- Calling `AddDefaultHealthChecks()` manually after `AddEcosystemServiceDefaults()` on the same `IHostApplicationBuilder` registers a duplicate `"self"` health check and throws an `ArgumentException` at startup.
- Missing `Jwt:SecretKey` or `ConnectionStrings:DefaultConnection` in configuration causes startup or token generation guard exceptions (`ArgumentException.ThrowIfNullOrEmpty`).

---

## Recipe 2: Executing Validated CQRS Commands with Transactional Persistence

### Problem
Command endpoints must validate caller payloads, enforce domain invariants inside the `Product` aggregate root, persist state atomically, and return explicit failures via `Result` / `Result<T>` without throwing exceptions for expected business rejections.

### Solution
Dispatch `CreateProductCommand`, `UpdateProductCommand`, or `AdjustStockCommand` through `ISender`, backed by `CreateProductValidator` / `UpdateProductValidator` and `ITransactionManager` inside `CreateProductHandler` / `AdjustStockHandler`.

### Complete Code
```csharp
// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading;
using System.Threading.Tasks;
using EnterpriseApi.Api.Extensions;
using EnterpriseApi.Application.Common.Interfaces;
using EnterpriseApi.Application.Products.Commands;
using EnterpriseApi.Domain.Products;
using EricksonLopez.Mediator;
using EricksonLopez.Pagination;
using EricksonLopez.Pagination.Abstractions;
using EricksonLopez.Result;
using EricksonLopez.Transaction;
using Microsoft.Extensions.DependencyInjection;

namespace EricksonLopez.EnterpriseApi.Cookbook;

public static class CqrsCommandRecipe
{
    public static async Task<Result<Guid>> CreateAndRestockAsync(
        IProductRepository repository,
        ITransactionManager transactionManager,
        CancellationToken ct)
    {
        var services = new ServiceCollection();
        services.AddApplication();
        services.AddSingleton(repository);
        services.AddSingleton(transactionManager);

        await using var provider = services.BuildServiceProvider();
        var sender = provider.GetRequiredService<ISender>();

        Result<Guid> createResult = await sender.Send(
            new CreateProductCommand(
                Name: "Optical Torque Sensor",
                Description: "High-precision industrial torque telemetry unit",
                Price: 349.99m,
                InitialStock: 20),
            ct);

        if (createResult.IsFailure)
        {
            return createResult;
        }

        Result restockResult = await sender.Send(
            new AdjustStockCommand(createResult.Value, 10),
            ct);

        return restockResult.IsSuccess
            ? Result<Guid>.Success(createResult.Value)
            : restockResult.Error;
    }
}
```

### Explanation
1. `services.AddApplication()` wires `EricksonLopez.Mediator` and pre-handler FluentValidation (`CreateProductValidator`, `UpdateProductValidator`).
2. `sender.Send(new CreateProductCommand(...), ct)` runs `CreateProductValidator` first; invalid inputs short-circuit with `ErrorType.Validation` before reaching `CreateProductHandler`.
3. `CreateProductHandler.Handle(...)` calls `Product.Create(...)`, opens a transaction via `transactionManager.BeginAsync(cancellationToken: ct)`, calls `repository.AddAsync(...)`, and commits via `tx.CommitAsync(ct)`.
4. `AdjustStockHandler.Handle(...)` loads the aggregate via `repository.FindAsync(...)`, invokes `product.AddStock(...)` or `product.RemoveStock(...)`, and commits only when the domain mutation succeeds.

### Best Practices
- Always forward `CancellationToken` into `sender.Send(...)` so cancellations propagate through `ITransactionManager` and `IProductRepository` Dapper `CommandDefinition`s.
- Check `result.IsFailure` (or `result.IsSuccess`) before reading `result.Value`.

### Common Pitfalls
- Reading `result.Value` on a failed `Result<T>` throws `InvalidOperationException`; always inspect `IsSuccess` or `IsFailure` first.
- Calling `Product.Create(...)` when loading existing rows from PostgreSQL raises a spurious `ProductCreatedEvent`; use `Product.Reconstitute(...)` in repositories.

---

## Recipe 3: Querying Paginated Catalog Products with `PaginationParameters` and `PagedList<T>.Map`

### Problem
Listing catalog endpoints must bound page sizes to prevent unbounded memory reads, support optional text filtering, and project domain `Product` aggregates into immutable `ProductDto` records and HTTP envelope responses without exposing domain internals.

### Solution
Dispatch `GetProductsPagedQuery` through `ISender` (handled by `GetProductsPagedHandler`), which normalizes bounds via `PaginationParameters.Create(...)`, queries `IProductRepository.GetPagedAsync(...)`, maps items with `PagedList<Product>.Map(...)`, and converts to HTTP responses via `ToPagedResponse(httpContext.Request)`.

### Complete Code
```csharp
// Copyright © Erickson Lopez. MIT License.
using System.Threading;
using System.Threading.Tasks;
using EnterpriseApi.Application.Common.Interfaces;
using EnterpriseApi.Application.Products.Queries;
using EricksonLopez.Pagination;
using EricksonLopez.Pagination.Abstractions;
using EricksonLopez.Pagination.AspNetCore;
using EricksonLopez.Result;
using Microsoft.AspNetCore.Http;

namespace EricksonLopez.EnterpriseApi.Cookbook;

public static class PagedCatalogRecipe
{
    public static async Task<IResult> QueryCatalogAsync(
        IProductRepository repository,
        HttpContext httpContext,
        int page,
        int pageSize,
        string? search,
        CancellationToken ct)
    {
        var handler = new GetProductsPagedHandler(repository);
        Result<PagedList<ProductDto>> result = await handler.Handle(
            new GetProductsPagedQuery(page, pageSize, search),
            ct);

        return result.IsSuccess
            ? Results.Ok(result.Value.ToPagedResponse(httpContext.Request))
            : Results.Problem(result.Error.Description);
    }
}
```

### Explanation
1. `GetProductsPagedHandler.Handle(...)` validates/constructs `PaginationParameters.Create(request.Page, request.PageSize)`.
2. `repository.GetPagedAsync(pagination, request.Search, ct)` executes parameterized count and `LIMIT`/`OFFSET` queries in `ProductRepository`, hydrating rows with `Product.Reconstitute(...)` and returning `PagedList<Product>.WithCount(...)`.
3. `products.Map(p => new ProductDto(...))` transforms domain entities into `ProductDto` while preserving `Page`, `PageSize`, `TotalCount`, `TotalPages`, `HasNextPage`, and `HasPreviousPage`.
4. `ToPagedResponse(httpContext.Request)` wraps the page into `PagedResponse<ProductDto>` with `NextPageUrl` and `PreviousPageUrl`.

### Best Practices
- Pass `CancellationToken` to `GetPagedAsync` so aborted HTTP requests cancel in-flight PostgreSQL queries cleanly.
- Project to `ProductDto` inside the Application handler rather than serializing `Product` domain entities directly from endpoints.

### Common Pitfalls
- Passing raw unvalidated `pageSize` directly to SQL without `PaginationParameters.Create(...)` risks unbounded result sets.
- Expecting `NextPageUrl` to appear when `HasNextPage == false` — `PagedResponse<T>` omits null `NextPageUrl` / `PreviousPageUrl` properties when absent.

---

## Recipe 4: Issuing Cryptographically Signed JWT Tokens and Propagating Correlation IDs

### Problem
Protected catalog endpoints (`POST /api/products`, `PUT /api/products/{id}`, `POST /api/products/{id}/stock`) require signed JWT access tokens and end-to-end `X-Correlation-Id` tracing across HTTP responses and structured logs.

### Solution
Issue HMAC-SHA256 access tokens and 64-byte CSPRNG refresh tokens with `JwtTokenService`, validate incoming bearer tokens via `ServiceCollectionExtensions.AddAuth`, and propagate correlation headers via `RequestContextMiddleware`.

### Complete Code
```csharp
// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Threading.Tasks;
using EnterpriseApi.Api.Middleware;
using EnterpriseApi.Application.Common.Interfaces;
using EnterpriseApi.Infrastructure.Auth;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace EricksonLopez.EnterpriseApi.Cookbook;

public static class SecurityAndCorrelationRecipe
{
    public static async Task<(string AccessToken, string RefreshToken, string CorrelationId)> IssueAndCorrelateAsync()
    {
        var ephemeralKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:SecretKey"] = ephemeralKey,
                ["Jwt:Issuer"] = "https://ericksonlopez.dev",
                ["Jwt:Audience"] = "https://ericksonlopez.dev/api",
                ["Jwt:ExpiresMinutes"] = "60"
            })
            .Build();

        IJwtTokenService tokenService = new JwtTokenService(config);
        string accessToken = tokenService.GenerateAccessToken(
            Guid.NewGuid(),
            "operator@ericksonlopez.dev",
            ["CatalogManager"]);
        string refreshToken = tokenService.GenerateRefreshToken();

        var httpContext = new DefaultHttpContext();
        httpContext.Response.Body = new MemoryStream();
        var middleware = new RequestContextMiddleware(_ => Task.CompletedTask);
        await middleware.InvokeAsync(httpContext);

        string correlationId = httpContext.Response.Headers["X-Correlation-Id"].ToString();
        return (accessToken, refreshToken, correlationId);
    }
}
```

### Explanation
1. `JwtTokenService.GenerateAccessToken(...)` validates `Jwt:SecretKey` via `ArgumentException.ThrowIfNullOrEmpty`, constructs standard `NameIdentifier`, `Email`, `Jti`, `Iat`, and `Role` claims, and signs with `SecurityAlgorithms.HmacSha256`.
2. `JwtTokenService.GenerateRefreshToken()` generates 64 random bytes using `RandomNumberGenerator.GetBytes(64)` and encodes them as Base64.
3. `RequestContextMiddleware.InvokeAsync(httpContext)` preserves an incoming `X-Correlation-Id` header if present, or falls back to `Activity.Current?.Id ?? Guid.NewGuid().ToString()`, copying it to both `context.Response.Headers["X-Correlation-Id"]` and `context.TraceIdentifier`.

### Best Practices
- Keep `ClockSkew = TimeSpan.Zero` (as configured in `ServiceCollectionExtensions.AddAuth`) so expired JWTs are rejected immediately without a 5-minute default grace window.
- Store `Jwt:SecretKey` in a secure secret store or environment variable in production and generate ephemeral keys at runtime for local tests/demos.

### Common Pitfalls
- Hardcoding production signing keys in `appsettings.json` or source files exposes token forgery risks.
- Registering `RequestContextMiddleware` after endpoints prevents correlation IDs from being stamped on `TraceIdentifier` before handler logging runs.

---

## Recipe 5: Native AOT Source-Generated JSON Serialization for API Contracts

### Problem
Using reflection-based `JsonSerializer.Serialize<T>(value)` triggers trim/AOT warnings (`IL2026`, `IL3050`) and incurs runtime metadata reflection overhead in Native AOT deployments.

### Solution
Declare a compile-time `JsonSerializerContext` (`ShowcaseJsonContext`) annotating `ProductDto`, `CreateProductCommand`, `UpdateProductCommand`, `AdjustStockCommand`, `UpdateProductRequest`, and `AdjustStockRequest`, and pass its generated `JsonTypeInfo<T>` metadata to `JsonSerializer`.

### Complete Code
```csharp
// Copyright © Erickson Lopez. MIT License.
using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using EnterpriseApi.Api.Endpoints.Products;
using EnterpriseApi.Application.Products.Commands;
using EnterpriseApi.Application.Products.Queries;

namespace EricksonLopez.EnterpriseApi.Cookbook;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(ProductDto))]
[JsonSerializable(typeof(CreateProductCommand))]
[JsonSerializable(typeof(UpdateProductRequest))]
[JsonSerializable(typeof(AdjustStockRequest))]
public partial class RecipeJsonContext : JsonSerializerContext;

public static class AotSerializationRecipe
{
    public static ProductDto? RoundtripProduct(ProductDto dto)
    {
        string json = JsonSerializer.Serialize(dto, RecipeJsonContext.Default.ProductDto);
        return JsonSerializer.Deserialize(json, RecipeJsonContext.Default.ProductDto);
    }
}
```

### Explanation
1. `[JsonSerializable(typeof(...))]` instructs the System.Text.Json Roslyn source generator to emit compile-time serialization converters and metadata resolvers for each contract.
2. `JsonSerializer.Serialize(dto, RecipeJsonContext.Default.ProductDto)` executes zero-reflection serialization compatible with Native AOT and IL trimming.

### Best Practices
- Register every request, command, query, and response DTO type on the `JsonSerializerContext` before publishing with `<PublishAot>true</PublishAot>`.
- Use `[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]` to match ASP.NET Core Minimal API JSON naming defaults.

### Common Pitfalls
- Omitting collection types (e.g. `List<ProductDto>`) from `[JsonSerializable]` causes `NotSupportedException` at runtime under Native AOT when serializing lists.
- Invoking `JsonSerializer.Serialize(value)` without passing `JsonTypeInfo<T>` or `JsonSerializerContext` falls back to reflection.

---

## Recipe 6: Vectorized PostgreSQL `UNNEST` Bulk Write & Order-Preserving Bulk Read

### Problem
Inserting or reading hundreds of catalog items via sequential `AddAsync` / `FindAsync` loops incurs $O(N)$ network round-trips and WAL flush stalls, while dynamic `IN (...)` string concatenation fragments PostgreSQL query plan caches and introduces SQL injection hazards.

### Solution
Dispatch `CreateProductsBatchCommand` and `GetProductsByIdsQuery` through `ISender`, backed by `ProductRepository.AddBatchAsync` (`INSERT INTO products ... SELECT ... FROM UNNEST(...)`) and `ProductRepository.FindManyByIdsAsync` (`INNER JOIN UNNEST(@Ids) WITH ORDINALITY ... ORDER BY u.ord`).

### Complete Code
```csharp
// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using EnterpriseApi.Application.Products.Commands;
using EnterpriseApi.Application.Products.Queries;
using EricksonLopez.Mediator;
using EricksonLopez.Result;

namespace EricksonLopez.EnterpriseApi.Cookbook;

public static class UnnestBatchRecipe
{
    public static async Task<Result<IReadOnlyList<ProductDto>>> SeedAndFetchBatchAsync(
        ISender sender,
        CancellationToken ct)
    {
        Result<IReadOnlyList<Guid>> created = await sender.Send(
            new CreateProductsBatchCommand([
                new CreateProductBatchItem("Edge Gateway A", "Industrial Modbus gateway", 499.00m, 40),
                new CreateProductBatchItem("Edge Gateway B", "Industrial OPC-UA gateway", 649.00m, 25)
            ]),
            ct);

        if (created.IsFailure)
        {
            return created.Error;
        }

        return await sender.Send(new GetProductsByIdsQuery(created.Value), ct);
    }
}
```

### Explanation
1. `CreateProductsBatchHandler` validates every `CreateProductBatchItem` via `Product.Create(...)` before acquiring an `ITransaction`, guaranteeing all-or-nothing invariant enforcement with zero wasted database round-trips on invalid payloads.
2. `ProductRepository.AddBatchAsync` unpacks the validated aggregates into columnar arrays (`Guid[]`, `string[]`, `decimal[]`, `int[]`, `bool[]`, UTC `DateTime[]`) and executes a single parameterized `UNNEST` statement.
3. `ProductRepository.FindManyByIdsAsync` deduplicates input identifiers and joins `UNNEST(@Ids) WITH ORDINALITY AS u(id, ord)` so PostgreSQL returns matching active products in deterministic caller order.

### Best Practices
- Bound batch sizes (`CreateProductsBatchValidator.MaxBatchSize = 1_000`) to cap per-request array allocations and PostgreSQL packet sizes.
- Register `AddMediatorValidationFailureFactory<IReadOnlyList<Guid>>()` and `AddMediatorValidationFailureFactory<IReadOnlyList<ProductDto>>()` in `AddApplication` so validation failures remain zero-reflection and AOT-compatible.

### Common Pitfalls
- Passing `DateTime` values with `DateTimeKind.Unspecified` directly to Npgsql `timestamptz[]` parameters throws `ArgumentException`; always normalize timestamps to `DateTimeKind.Utc` as `ProductRepository.AddBatchAsync` does.
