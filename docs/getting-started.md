# Getting Started: EnterpriseApi

> **Target Framework**: `.NET 10.0` (`net10.0`) | **Ecosystem**: `EricksonLopez.*`

---

## 1. Introduction

`EnterpriseApi` is the Category D reference enterprise host architecture within the `EricksonLopez.*` ecosystem. It demonstrates Clean Architecture layering, domain-driven invariants, monadic `Result` error handling, compile-time CQRS mediation (`EricksonLopez.Mediator`), parameterized Dapper persistence over PostgreSQL, and Aspire-aligned service defaults.

---

## 2. Solution Structure

The solution contains 5 `src/` projects and 1 executable showcase:

- `src/EnterpriseApi.Domain`: Core domain entity (`Product`), domain event (`ProductCreatedEvent`), and invariant enforcement via `EricksonLopez.Result` and `EricksonLopez.SharedKernel`.
- `src/EnterpriseApi.Application`: CQRS commands (`CreateProductCommand`, `CreateProductsBatchCommand`, `UpdateProductCommand`, `AdjustStockCommand`), queries (`GetProductByIdQuery`, `GetProductsByIdsQuery`, `GetProductsPagedQuery`), FluentValidation validators, `ProductDto`, and port interfaces (`IProductRepository`, `IJwtTokenService`, `ICurrentUser`).
- `src/EnterpriseApi.Infrastructure`: Dapper + PostgreSQL `UNNEST` persistence (`ProductRepository` with ambient `ITransactionContext` enlistment) and HMAC-SHA256 JWT token issuance (`JwtTokenService`).
- `src/EnterpriseApi.Api`: Minimal API endpoints (`ProductEndpoints`), correlation middleware (`RequestContextMiddleware`), DI composition extensions (`ServiceCollectionExtensions`), Serilog logging, and OpenTelemetry observability.
- `src/EricksonLopez.Hosting.Aspire`: Reusable Aspire service defaults (`EcosystemServiceDefaultsExtensions` for OpenTelemetry and `/health` + `/alive` endpoints).
- `samples/EricksonLopez.EnterpriseApi.Showcase`: Self-contained executable showcase (Levels `00`–`11`) running in-memory with zero external database dependencies.

---

## 3. Dependency Injection Setup

In `src/EnterpriseApi.Api/Program.cs`, compose the Clean Architecture layers and PostgreSQL health checks in sequence:

```csharp
using EnterpriseApi.Api.Endpoints.Products;
using EnterpriseApi.Api.Extensions;
using EnterpriseApi.Api.Middleware;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

builder.AddSerilog();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddAuth(builder.Configuration);
builder.Services.AddOpenTelemetryObservability();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks()
    .AddNpgSql(builder.Configuration.GetConnectionString("DefaultConnection")!);

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<RequestContextMiddleware>();

app.MapProductEndpoints();
app.MapHealthChecks("/health");

await app.RunAsync();
```

> **Note (`EricksonLopez.Hosting.Aspire`)**: `EnterpriseApi.Api.csproj` configures OpenTelemetry and `/health` directly without referencing `EricksonLopez.Hosting.Aspire`. For Aspire service-defaults wiring (`builder.AddEcosystemServiceDefaults()` and `app.MapDefaultEndpoints()` exposing `/health` and `/alive`), see `samples/EricksonLopez.EnterpriseApi.Showcase/Levels/Level01_QuickStart.cs` and `src/EricksonLopez.Hosting.Aspire`.

---

## 4. Invariant-First Error Handling

Handlers return `Result` or `Result<T>` instead of throwing expected validation or not-found exceptions. `ProductEndpoints` translates `ErrorType` deterministically to HTTP responses:

```csharp
using System;
using System.Collections.Generic;
using EnterpriseApi.Application.Products.Commands;
using EricksonLopez.Mediator;
using EricksonLopez.Result;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

Result<Guid> result = await sender.Send(command, ct);

return result.IsSuccess
    ? Results.CreatedAtRoute("GetProductById", new RouteValueDictionary { ["id"] = result.Value }, result.Value)
    : Results.ValidationProblem(new Dictionary<string, string[]>
    {
        [result.Error.Code] = [result.Error.Description]
    });
```

---

## 5. Run the Executable Showcase (No Database Required)

```powershell
dotnet run --project samples/EricksonLopez.EnterpriseApi.Showcase -- --all
```
