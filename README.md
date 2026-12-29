# EricksonLopez.EnterpriseApi

Production-ready Clean Architecture reference consumer and cloud-native hosting chassis for modern `.NET 10.0` enterprise applications built on the `EricksonLopez.*` ecosystem.

[![CI](https://img.shields.io/github/actions/workflow/status/ericksonlopezf/dotnet-enterprise-api/ci.yml?branch=main&style=for-the-badge&logo=githubactions&logoColor=white&label=CI)](https://github.com/ericksonlopezf/dotnet-enterprise-api/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg?style=for-the-badge)](https://github.com/ericksonlopezf/dotnet-enterprise-api/blob/main/LICENSE)
[![.NET](https://img.shields.io/badge/.NET_10-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com)
[![Category](https://img.shields.io/badge/Category_D-Reference_Consumer-004880?style=for-the-badge)](https://github.com/ericksonlopezf/dotnet-enterprise-api/blob/main/docs/architecture.md)

---

**EricksonLopez.EnterpriseApi** is the canonical Category D reference consumer (`<IsPackable>false</IsPackable>`) and cloud-native application host for the `EricksonLopez.*` ecosystem on `.NET 10.0` (`net10.0`, C# 14). It unites sovereign domain modeling (`EnterpriseApi.Domain`), compile-time CQRS mediation and FluentValidation (`EnterpriseApi.Application`), parameterized Dapper persistence and JWT authentication (`EnterpriseApi.Infrastructure`), Minimal APIs and correlation middleware (`EnterpriseApi.Api`), and Aspire service defaults (`EricksonLopez.Hosting.Aspire`) into a clean vertical slice architecture.

---

## Table of Contents

- [What Problem It Solves](#what-problem-it-solves)
- [Key Features](#key-features)
- [Solution Projects](#solution-projects)
- [Documentation](#documentation)
- [Installation & Quick Start](#installation--quick-start)
- [Core Code Examples](#core-code-examples)
- [Configuration & Integrations](#configuration--integrations)
- [Architecture & Flow Diagrams](#architecture--flow-diagrams)
- [Best Practices & Troubleshooting](#best-practices--troubleshooting)
- [Contributing](#contributing)
- [License](#license)

---

## What Problem It Solves

1. **Architectural Erosion in Monolithic Web APIs**: Enforces strict unidirectional dependency inversion (`Domain` ← `Application` ← `Infrastructure` ← `Api`), keeping `Product` and `ProductCreatedEvent` free of database or HTTP dependencies.
2. **Exception-Driven Control Flow Overhead**: Expected domain and validation failures (`Product.NameRequired`, `Product.InvalidPrice`, `Product.InsufficientStock`, `Product.NotFound`) return explicit `Result` / `Result<T>` descriptors mapped deterministically to HTTP responses in `ProductEndpoints`.
3. **Reflection & Opaque ORM Bloat**: Uses compile-time `EricksonLopez.Mediator.Generator` registration, explicit `<ImplicitUsings>disable</ImplicitUsings>`, parameterized Dapper `CommandDefinition` queries mapped to typed `ProductRow` records, and source-generated `JsonSerializerContext` (`ShowcaseJsonContext`) in the showcase.

---

## Key Features

- **Strict Clean Architecture Layering**: Isolates `EnterpriseApi.Domain`, `EnterpriseApi.Application`, `EnterpriseApi.Infrastructure`, `EnterpriseApi.Api`, and `EricksonLopez.Hosting.Aspire`.
- **Railway-Oriented `Result` Pattern**: Zero exceptions for expected validation, domain invariant, or not-found paths; translated cleanly to `400 ValidationProblem`, `404 NotFound`, `409 Conflict`, or `500 Problem`.
- **Compile-Time CQRS Mediation & Validation**: `EricksonLopez.Mediator` + `EricksonLopez.Mediator.FluentValidation` (`CreateProductValidator`, `CreateProductsBatchValidator`, `UpdateProductValidator`) with `ValueTask<Result>` handlers.
- **Parameterized Dapper + PostgreSQL `UNNEST` Persistence**: `ProductRepository` over scoped `NpgsqlConnection`, combining single-entity CRUD with single-round-trip vectorized `UNNEST` batch inserts (`AddBatchAsync` / `POST /api/products/batch`) and order-preserving `UNNEST(...) WITH ORDINALITY` batch reads (`FindManyByIdsAsync` / `POST /api/products/batch/query`).
- **Unified Observability & Aspire Defaults**: `EcosystemServiceDefaultsExtensions` (`AddEcosystemServiceDefaults`, `ConfigureOpenTelemetry`, `AddDefaultHealthChecks`, `MapDefaultEndpoints`), Serilog structured logging, and `RequestContextMiddleware` (`X-Correlation-Id`).
- **Hardened JWT Authentication**: HMAC-SHA256 access tokens and 64-byte CSPRNG refresh tokens via `JwtTokenService`, validated with `ClockSkew = TimeSpan.Zero`.
- **Executable 12-Level Showcase**: `samples/EricksonLopez.EnterpriseApi.Showcase` exercises 100% of public AST contracts (`Levels 00–11`) in-memory with zero external database dependencies.

---

## Solution Projects

All five `src/` projects are pure `.NET 10.0` (`net10.0`) reference consumer assemblies (`<IsPackable>false</IsPackable>`, strong-name signed with `EricksonLopez.snk`):

| Project | Target Framework | Packable | Responsibility |
|---|---|---|---|
| `src/EnterpriseApi.Domain` | `net10.0` | `false` | `Product` aggregate root, domain invariants, and `ProductCreatedEvent` |
| `src/EnterpriseApi.Application` | `net10.0` | `false` | CQRS commands, queries, handlers, validators, `ProductDto`, and port interfaces (`IProductRepository`, `IJwtTokenService`, `ICurrentUser`) |
| `src/EnterpriseApi.Infrastructure` | `net10.0` | `false` | Dapper PostgreSQL repository (`ProductRepository`) and HMAC-SHA256 `JwtTokenService` |
| `src/EnterpriseApi.Api` | `net10.0` | `false` | Minimal API host (`Program`), `ProductEndpoints`, `RequestContextMiddleware`, and `ServiceCollectionExtensions` |
| `src/EricksonLopez.Hosting.Aspire` | `net10.0` | `false` | Cloud-native service defaults (`EcosystemServiceDefaultsExtensions`) for OpenTelemetry and `/health` + `/alive` |

---

## Documentation

### Interactive Showcase (Levels 00 to 11)

Run the standalone executable showcase in `samples/EricksonLopez.EnterpriseApi.Showcase`:

```powershell
dotnet run --project samples/EricksonLopez.EnterpriseApi.Showcase -c Release -- --all
```

| Level | File | Focus |
|---|---|---|
| `Level 00` | [Level00_Conceptual.cs](https://github.com/ericksonlopezf/dotnet-enterprise-api/blob/main/samples/EricksonLopez.EnterpriseApi.Showcase/Levels/Level00_Conceptual.cs) | Clean Architecture directionality, `Result<T>` vs exceptions, `Product.Create` invariants |
| `Level 01` | [Level01_QuickStart.cs](https://github.com/ericksonlopezf/dotnet-enterprise-api/blob/main/samples/EricksonLopez.EnterpriseApi.Showcase/Levels/Level01_QuickStart.cs) | `WebApplication` host bootstrap, `AddEcosystemServiceDefaults`, `AddApplication`, route inspection |
| `Level 02` | [Level02_Configuration.cs](https://github.com/ericksonlopezf/dotnet-enterprise-api/blob/main/samples/EricksonLopez.EnterpriseApi.Showcase/Levels/Level02_Configuration.cs) | `AddSerilog`, `AddInfrastructure`, `AddAuth`, OpenTelemetry, and AOT `ShowcaseJsonContext` |
| `Level 03` | [Level03_RealWorldUseCases.cs](https://github.com/ericksonlopezf/dotnet-enterprise-api/blob/main/samples/EricksonLopez.EnterpriseApi.Showcase/Levels/Level03_RealWorldUseCases.cs) | End-to-end CQRS CRUD & stock adjustment via `ISender` |
| `Level 04` | [Level04_AdvancedIntegration.cs](https://github.com/ericksonlopezf/dotnet-enterprise-api/blob/main/samples/EricksonLopez.EnterpriseApi.Showcase/Levels/Level04_AdvancedIntegration.cs) | Native route groups, `UpdateProductRequest`, `AdjustStockRequest`, `RequestContextMiddleware`, `ICurrentUser` |
| `Level 05` | [Level05_BatchProcessing.cs](https://github.com/ericksonlopezf/dotnet-enterprise-api/blob/main/samples/EricksonLopez.EnterpriseApi.Showcase/Levels/Level05_BatchProcessing.cs) | `/health` + `/alive` checks, vectorized `CreateProductsBatchCommand` / `GetProductsByIdsQuery`, and concurrent batch `AdjustStockCommand` execution |
| `Level 06` | [Level06_ErrorHandling.cs](https://github.com/ericksonlopezf/dotnet-enterprise-api/blob/main/samples/EricksonLopez.EnterpriseApi.Showcase/Levels/Level06_ErrorHandling.cs) | Mediator FluentValidation interception, `RemoveStock` bounds, and `ErrorType.NotFound` |
| `Level 07` | [Level07_Scalability.cs](https://github.com/ericksonlopezf/dotnet-enterprise-api/blob/main/samples/EricksonLopez.EnterpriseApi.Showcase/Levels/Level07_Scalability.cs) | `PaginationParameters.Create`, `PagedList<Product>.Map`, and `ToPagedResponse` |
| `Level 08` | [Level08_Customization.cs](https://github.com/ericksonlopezf/dotnet-enterprise-api/blob/main/samples/EricksonLopez.EnterpriseApi.Showcase/Levels/Level08_Customization.cs) | Hexagonal port substitution and `Product.Reconstitute` overloads |
| `Level 09` | [Level09_EcosystemComposition.cs](https://github.com/ericksonlopezf/dotnet-enterprise-api/blob/main/samples/EricksonLopez.EnterpriseApi.Showcase/Levels/Level09_EcosystemComposition.cs) | Cross-package composition across `Result`, `SharedKernel`, `Mediator`, `Pagination`, `Transaction`, `Hosting.Aspire` |
| `Level 10` | [Level10_EnterpriseArchitecture.cs](https://github.com/ericksonlopezf/dotnet-enterprise-api/blob/main/samples/EricksonLopez.EnterpriseApi.Showcase/Levels/Level10_EnterpriseArchitecture.cs) | `JwtTokenService` ephemeral key signing, `ActivityListener` tracing, and Native AOT JSON |
| `Level 11` | [Level11_ComprehensiveApiCoverage.cs](https://github.com/ericksonlopezf/dotnet-enterprise-api/blob/main/samples/EricksonLopez.EnterpriseApi.Showcase/Levels/Level11_ComprehensiveApiCoverage.cs) | Exhaustive public API AST + semantic verification gate (`28/28` methods) |

### Technical Guides & Reference Suite

- **[Public API Inventory](https://github.com/ericksonlopezf/dotnet-enterprise-api/blob/main/docs/showcase/api-inventory.md)** — Canonical 9-column AST inventory of all 5 `src/` projects.
- **[Functional Map (Archetype II)](https://github.com/ericksonlopezf/dotnet-enterprise-api/blob/main/docs/showcase/functional-map.md)** — 6-stage transitions, per-stage contracts, and 5 formal invariant axes.
- **[Architecture Guide](https://github.com/ericksonlopezf/dotnet-enterprise-api/blob/main/docs/architecture.md)** — Layering, lifecycle, AOT/trim status, and AST-grounded Mermaid 12 diagrams.
- **[Getting Started](https://github.com/ericksonlopezf/dotnet-enterprise-api/blob/main/docs/getting-started.md)** — Solution layout, DI setup, and showcase execution.
- **[Quick Start](https://github.com/ericksonlopezf/dotnet-enterprise-api/blob/main/docs/quick-start.md)** — Prerequisites, HTTP `curl` workflows, and expected JSON payloads.
- **[Cookbook](https://github.com/ericksonlopezf/dotnet-enterprise-api/blob/main/docs/cookbook.md)** — 5 production recipes with compilable C# 14 code.
- **[API Reference](https://github.com/ericksonlopezf/dotnet-enterprise-api/blob/main/docs/api-reference.md)** — 12-section Microsoft Learn reference for every public type and member.
- **[Best Practices](https://github.com/ericksonlopezf/dotnet-enterprise-api/blob/main/docs/best-practices.md)** — Invariant, concurrency, security, and AOT engineering guidance.
- **[Performance Guide](https://github.com/ericksonlopezf/dotnet-enterprise-api/blob/main/docs/performance.md)** — Allocation profiles, `ValueTask`, and trim/AOT matrix.
- **[Troubleshooting](https://github.com/ericksonlopezf/dotnet-enterprise-api/blob/main/docs/troubleshooting.md)** — Diagnostic matrix for PostgreSQL, JWT, validation, and tracing issues.
- **[FAQ](https://github.com/ericksonlopezf/dotnet-enterprise-api/blob/main/docs/faq.md)** — Architectural rationale and runtime answers.
- **[Testing Roadmap](https://github.com/ericksonlopezf/dotnet-enterprise-api/blob/main/docs/testing-roadmap.md)** — Test suites, quality gates, and mutation gate configuration.
- **[CI/CD & Quality Gates](https://github.com/ericksonlopezf/dotnet-enterprise-api/blob/main/docs/cicd.md)** — GitHub Actions workflows, secrets, Docker deployment, and `PublicSign` governance.

---

## Installation & Quick Start

### 1. Build & Test the Solution

```powershell
dotnet restore EnterpriseApi.slnx
dotnet build EnterpriseApi.slnx -c Release -warnaserror
dotnet run --project samples/EricksonLopez.EnterpriseApi.Showcase -c Release --no-build -- --all
```

### 2. Optional Local PostgreSQL Setup (for `src/EnterpriseApi.Api`)

```bash
docker run -d \
  --name enterprise-postgres \
  -e POSTGRES_DB=enterprise_api \
  -e POSTGRES_USER=postgres \
  -e POSTGRES_PASSWORD=postgres \
  -p 5432:5432 \
  postgres:17-alpine
```

```sql
CREATE TABLE IF NOT EXISTS products (
    id UUID PRIMARY KEY,
    name VARCHAR(200) NOT NULL,
    description TEXT NOT NULL,
    price NUMERIC(18,2) NOT NULL,
    stock_quantity INT NOT NULL,
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    created_at TIMESTAMPTZ NOT NULL,
    updated_at TIMESTAMPTZ NULL,
    deleted_at TIMESTAMPTZ NULL
);

CREATE INDEX IF NOT EXISTS ix_products_active_created
ON products (is_active, created_at DESC) WHERE deleted_at IS NULL;
```

---

## Core Code Examples

### 1. Minimal Showcase Host Bootstrapping (`Level01_QuickStart.cs`)

> **Showcase vs. `EnterpriseApi.Api`**: The snippet below demonstrates `EricksonLopez.Hosting.Aspire` (`AddEcosystemServiceDefaults` + `MapDefaultEndpoints`) as wired in `samples/EricksonLopez.EnterpriseApi.Showcase`. `src/EnterpriseApi.Api/Program.cs` wires `AddOpenTelemetryObservability()` and `MapHealthChecks("/health")` directly without a project reference to `EricksonLopez.Hosting.Aspire`.

```csharp
using EnterpriseApi.Api.Endpoints.Products;
using EnterpriseApi.Api.Extensions;
using EnterpriseApi.Application.Common.Interfaces;
using EricksonLopez.Hosting.Aspire;
using EricksonLopez.Transaction;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

builder.AddEcosystemServiceDefaults();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddAuth(builder.Configuration);
builder.Services.AddOpenTelemetryObservability();

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.MapDefaultEndpoints();
app.MapProductEndpoints();

await app.RunAsync();
```

### 2. Domain Invariant Protection (`Product.cs`)

```csharp
using EnterpriseApi.Domain.Products;
using EricksonLopez.Result;

Result<Product> created = Product.Create(
    name: "Industrial Sensor v1",
    description: "Precision IoT telemetry node",
    price: 149.99m,
    initialStock: 100);

if (created.IsSuccess)
{
    Result stockResult = created.Value.RemoveStock(10);
}
```

### 3. CQRS Command Handler (`CreateProductHandler.cs`)

```csharp
using System;
using System.Threading;
using System.Threading.Tasks;
using EnterpriseApi.Application.Common.Interfaces;
using EnterpriseApi.Application.Products.Commands;
using EnterpriseApi.Domain.Products;
using EricksonLopez.Mediator;
using EricksonLopez.Result;
using EricksonLopez.Transaction;

public sealed class CustomCreateExample(IProductRepository repository, ITransactionManager transactionManager)
    : ICommandHandler<CreateProductCommand, Result<Guid>>
{
    public async ValueTask<Result<Guid>> Handle(CreateProductCommand request, CancellationToken cancellationToken = default)
    {
        var productResult = Product.Create(request.Name, request.Description, request.Price, request.InitialStock);
        if (productResult.IsFailure)
        {
            return productResult.Error;
        }

        await using var tx = await transactionManager.BeginAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
        await repository.AddAsync(productResult.Value, cancellationToken).ConfigureAwait(false);
        await tx.CommitAsync(cancellationToken).ConfigureAwait(false);

        return productResult.Value.Id;
    }
}
```

### 4. Vectorized PostgreSQL `UNNEST` Bulk Write & Bulk Read (`ProductRepository.cs`)

```csharp
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using EnterpriseApi.Application.Products.Commands;
using EnterpriseApi.Application.Products.Queries;
using EricksonLopez.Mediator;
using EricksonLopez.Result;

static async Task RunBatchAsync(ISender sender, CancellationToken cancellationToken)
{
    // 1. Atomic vectorized batch insert (INSERT INTO products ... SELECT ... FROM UNNEST(...))
    Result<IReadOnlyList<Guid>> batchCreated = await sender.Send(
        new CreateProductsBatchCommand([
            new CreateProductBatchItem("Sensor Alpha", "Industrial node A", 129.99m, 50),
            new CreateProductBatchItem("Sensor Beta", "Industrial node B", 179.99m, 80)
        ]),
        cancellationToken);

    // 2. Order-preserving vectorized batch lookup (INNER JOIN UNNEST(@Ids) WITH ORDINALITY)
    if (batchCreated.IsSuccess)
    {
        Result<IReadOnlyList<ProductDto>> fetched = await sender.Send(
            new GetProductsByIdsQuery(batchCreated.Value),
            cancellationToken);
    }
}
```

---

## Configuration & Integrations

### `src/EnterpriseApi.Api/appsettings.json` Structure

```json
{
  "Serilog": {
    "MinimumLevel": {
      "Default": "Information",
      "Override": {
        "Microsoft": "Warning",
        "Microsoft.Hosting.Lifetime": "Information",
        "System": "Warning"
      }
    }
  },
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Database=enterprise_api;Username=postgres;Password=postgres;Include Error Detail=true"
  },
  "Jwt": {
    "SecretKey": "CHANGE_THIS_TO_A_STRONG_SECRET_KEY_AT_LEAST_32_CHARS",
    "Issuer": "EnterpriseApi",
    "Audience": "EnterpriseApi.Client",
    "ExpiresMinutes": "60"
  },
  "AllowedHosts": "*"
}
```

- **Environment Overrides**: Supply `ConnectionStrings__DefaultConnection` and `Jwt__SecretKey` via environment variables or user secrets outside local development.
- **Health Checks & Observability**: `Program.cs` maps PostgreSQL readiness at `/health` (`AddNpgSql(...)`) and registers `AddOpenTelemetryObservability()` (Console exporters for ASP.NET Core, HTTP client, `ResultMetrics`, `SqlBuilderInstrumentation`, `EricksonLopez.Mediator`, and `EricksonLopez.Events`). `EricksonLopez.Hosting.Aspire` additionally exposes `/health` and `/alive` (`MapDefaultEndpoints`).
- **Docker Container (`src/EnterpriseApi.Api/Dockerfile`)**: Multi-stage `mcr.microsoft.com/dotnet/sdk:10.0-alpine` → `aspnet:10.0-alpine` image running as non-root `appuser` on port `8080` (`ASPNETCORE_URLS=http://+:8080`, `HEALTHCHECK` against `http://localhost:8080/health`).

---

## Architecture & Flow Diagrams

### C4 Level 1 — System Context

```mermaid
flowchart TD
    Client["API Consumers / HTTP Clients (Bearer JWT & JSON)"] -->|"HTTPS / JSON (/api/products, /health)"| System["EricksonLopez.EnterpriseApi (.NET 10 Reference API)"]
    System -->|"Parameterized SQL (Dapper + Npgsql)"| Postgres[("PostgreSQL 17 (products)")]
    System -->|"Structured Logs & OTel Spans / Metrics"| Telemetry["Serilog & OpenTelemetry Exporters"]
```

*(See [docs/architecture.md](https://github.com/ericksonlopezf/dotnet-enterprise-api/blob/main/docs/architecture.md) for full C4 Level 1, Level 2 Containers, and Level 3 Components diagrams.)*

### Clean Architecture Decision Matrix

| Layer | Permitted Responsibilities | Prohibited Elements |
|---|---|---|
| **Domain** (`EnterpriseApi.Domain`) | `Product` aggregate root, invariants, `ProductCreatedEvent`, `Result` returns | Infrastructure, HTTP abstractions, Dapper/SQL, serialization |
| **Application** (`EnterpriseApi.Application`) | Commands, queries, handlers, FluentValidation validators, `ProductDto`, ports | Direct DB connections, Minimal API endpoints, JWT SDKs |
| **Infrastructure** (`EnterpriseApi.Infrastructure`) | Parameterized Dapper `ProductRepository`, `JwtTokenService` | Domain invariant validation, HTTP routing |
| **Presentation & Hosting** (`EnterpriseApi.Api`, `EricksonLopez.Hosting.Aspire`) | `ProductEndpoints`, `RequestContextMiddleware`, DI extensions, OpenTelemetry, `/health` & `/alive` | Domain logic, raw SQL queries |

### Request Execution Pipeline Flow

```mermaid
flowchart TD
    Req["Incoming HTTP Request"] --> Ctx["RequestContextMiddleware: Bind X-Correlation-Id"]
    Ctx --> Auth{"JwtBearer Authentication & Authorization"}
    Auth -- "Denied" --> Prob401["401 / 403 Unauthorized"]
    Auth -- "Allowed" --> MapEndpoint["ProductEndpoints.MapProductEndpoints()"]
    MapEndpoint --> Dispatch["ISender.Send(Command / Query)"]
    Dispatch --> ValBehavior{"EricksonLopez.Mediator.FluentValidation"}
    ValBehavior -- "Invalid" --> FailVal["Result.Failure(ErrorType.Validation)"]
    ValBehavior -- "Valid" --> Handler["CQRS Handler"]
    Handler --> Domain{"Product Aggregate Invariants"}
    Domain -- "Breach" --> FailDomain["Result.Failure(Domain Error)"]
    Domain -- "Valid" --> Tx["ITransactionManager.BeginAsync()"]
    Tx --> Dapper["ProductRepository (Dapper + NpgsqlConnection)"]
    Dapper --> Commit["ITransaction.CommitAsync()"]
    Commit --> SuccessResult["Result&lt;T&gt;.Success"]
    FailVal --> MapHttp["ProductEndpoints.MapFailure()"]
    FailDomain --> MapHttp
    SuccessResult --> OkRes["200 OK / 201 Created / 204 NoContent"]
    MapHttp --> ProbRes["400 ValidationProblem / 404 NotFound / 409 Conflict / 500 Problem"]
```

### API Request Lifecycle State Machine

```mermaid
stateDiagram-v2
    [*] --> IncomingHttpRequest
    IncomingHttpRequest --> CorrelationBinding: "RequestContextMiddleware"
    CorrelationBinding --> AuthenticationCheck: "JwtBearer"
    AuthenticationCheck --> Unauthorized: "Missing or Expired Token"
    AuthenticationCheck --> ValidationStage: "Authorized or Anonymous GET"
    ValidationStage --> ErrorResponse: "FluentValidation Fails"
    ValidationStage --> DomainExecution: "Validation Passes"
    DomainExecution --> ErrorResponse: "Domain Invariant or NotFound"
    DomainExecution --> DatabaseTransaction: "Invariants Upheld"
    DatabaseTransaction --> SuccessResponse: "ITransaction.CommitAsync()"
    Unauthorized --> [*]
    ErrorResponse --> [*]
    SuccessResponse --> [*]
```

---

## Best Practices & Troubleshooting

- See [docs/best-practices.md](https://github.com/ericksonlopezf/dotnet-enterprise-api/blob/main/docs/best-practices.md) for layering, AOT, and security invariants.
- See [docs/troubleshooting.md](https://github.com/ericksonlopezf/dotnet-enterprise-api/blob/main/docs/troubleshooting.md) for diagnostic resolutions covering PostgreSQL, JWT, validation, and OpenTelemetry tracing.

---

## Contributing

Please review [CONTRIBUTING.md](https://github.com/ericksonlopezf/dotnet-enterprise-api/blob/main/CONTRIBUTING.md), [CODE_OF_CONDUCT.md](https://github.com/ericksonlopezf/dotnet-enterprise-api/blob/main/CODE_OF_CONDUCT.md), [SECURITY.md](https://github.com/ericksonlopezf/dotnet-enterprise-api/blob/main/SECURITY.md), [SUPPORT.md](https://github.com/ericksonlopezf/dotnet-enterprise-api/blob/main/SUPPORT.md), and [CHANGELOG.md](https://github.com/ericksonlopezf/dotnet-enterprise-api/blob/main/CHANGELOG.md) before opening a pull request.

---

## License

Distributed under the [MIT License](https://github.com/ericksonlopezf/dotnet-enterprise-api/blob/main/LICENSE). Copyright © 2026 Erickson Lopez.
