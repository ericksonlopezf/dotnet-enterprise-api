# EricksonLopez.EnterpriseApi.Showcase

Official Reference Implementation and Executable Showcase for `EricksonLopez.EnterpriseApi`.

## Overview

`EricksonLopez.EnterpriseApi.Showcase` provides an interactive and automated progressive curriculum (Levels 00 through 11) demonstrating 100% of the public APIs exposed by `EnterpriseApi.Domain`, `EnterpriseApi.Application`, `EnterpriseApi.Infrastructure`, `EnterpriseApi.Api`, and `EricksonLopez.Hosting.Aspire` without external database or network dependencies.

## Pedagogical Curriculum

| Level | Name | Theme | Key APIs & Scenarios |
|---|---|---|---|
| **00** | **Conceptual** | Clean Architecture & Invariants | Domain entity invariants (`Product.Create`), `Result<T>`, exception elimination |
| **01** | **Quick Start** | Host Bootstrapping & Setup | `WebApplication` setup, Aspire service defaults, route inspection |
| **02** | **Configuration** | Cross-Cutting Wiring & AOT | `AddSerilog`, `AddInfrastructure`, `AddAuth`, OpenTelemetry, `ShowcaseJsonContext` |
| **03** | **Real-World** | Product Catalog CQRS Flow | `CreateProductCommand`, `GetProductByIdQuery`, `UpdateProductCommand`, `GetProductsPagedQuery`, `AdjustStockCommand` |
| **04** | **Integration** | Modular Minimal APIs & Middleware | Route mapping, `UpdateProductRequest`, `AdjustStockRequest`, `RequestContextMiddleware`, `ICurrentUser` |
| **05** | **Batch** | Health Checks & Concurrency | `/health` readiness, `/alive` liveness, concurrent batch stock adjustments |
| **06** | **Errors** | ProblemDetails & Result Handling | Mediator FluentValidation interception, domain errors, RFC 7807/9457 error semantics |
| **07** | **Scalability** | PagedList & Streaming Queries | `PaginationParameters.Create`, `PagedList<T>.Map`, `ToPagedResponse` |
| **08** | **Customization** | Hexagonal Port Substitution | `InMemoryProductRepository`, `MockCurrentUser`, `InMemoryTransactionManager`, `Product.Reconstitute` |
| **09** | **Composition** | Cross-Package Composition | Integration across Result, SharedKernel, Mediator, Pagination, Transaction, Aspire |
| **10** | **Enterprise** | Security & Native AOT | `JwtTokenService` ephemeral key signing, `ActivityListener` tracing, `ShowcaseJsonContext` |
| **11** | **Coverage** | 100% Public API Gate | Systematic invocation of all public types, constructors, overloads, and 26 AST methods |

## Execution

### Interactive CLI Menu
```bash
dotnet run --project samples/EricksonLopez.EnterpriseApi.Showcase
```

### Unattended Automated Run (All Levels)
```bash
dotnet run --project samples/EricksonLopez.EnterpriseApi.Showcase -- --all
```

### Live Web API Host
```bash
dotnet run --project samples/EricksonLopez.EnterpriseApi.Showcase -- --web
```
