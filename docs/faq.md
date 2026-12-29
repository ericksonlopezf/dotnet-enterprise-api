# Frequently Asked Questions (FAQ) — EnterpriseApi

> **Category**: D — Enterprise Reference Consumer (`<IsPackable>false</IsPackable>`)  
> **Target Framework**: `.NET 10.0` (`net10.0`)

---

## 1. Architecture & Design

### Q: Why use Minimal APIs instead of MVC Controllers?
**A:** Minimal APIs (`ProductEndpoints.MapProductEndpoints`) eliminate controller activation overhead, keep route declarations explicit and modular by feature slice, and compose cleanly with `EricksonLopez.Mediator` `ISender`.

### Q: Why use Dapper + parameterized raw SQL instead of an ORM change tracker?
**A:** `ProductRepository` executes explicit parameterized SQL via `CommandDefinition` over a scoped `NpgsqlConnection`, mapping rows into an internal `sealed record ProductRow` and hydrating aggregates with `Product.Reconstitute(...)`. This keeps SQL plans transparent and avoids change-tracker allocations.

### Q: Why do commands and queries return `Result` / `Result<T>` instead of throwing exceptions?
**A:** Expected validation and domain rejections (`Product.NameRequired`, `Product.InvalidPrice`, `Product.InsufficientStock`, `Product.NotFound`) are part of the method contract. Returning `Result` / `Result<T>` avoids stack-unwinding overhead and forces callers (`ProductEndpoints`) to handle failures explicitly.

---

## 2. Configuration & Runtime

### Q: How are `X-Correlation-Id` headers handled?
**A:** `RequestContextMiddleware` reads `X-Correlation-Id` from incoming request headers (falling back to `Activity.Current?.Id ?? Guid.NewGuid().ToString()`), writes it to the response `X-Correlation-Id` header, and assigns `HttpContext.TraceIdentifier` for structured logging.

### Q: Can I run the showcase without PostgreSQL or Docker?
**A:** Yes. `samples/EricksonLopez.EnterpriseApi.Showcase` uses `InMemoryProductRepository`, `InMemoryTransactionManager`, and `MockCurrentUser` to execute Levels `00`–`11` locally in milliseconds (`dotnet run --project samples/EricksonLopez.EnterpriseApi.Showcase -- --all`).

### Q: Which projects in the solution are trim/AOT-compatible?
**A:** `EnterpriseApi.Domain`, `EnterpriseApi.Application`, `EnterpriseApi.Infrastructure`, and `EricksonLopez.Hosting.Aspire` all build with `<IsAotCompatible>true</IsAotCompatible>` and `<EnableTrimAnalyzer>true</EnableTrimAnalyzer>` under `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`. `EnterpriseApi.Api` sets `<IsAotCompatible>false</IsAotCompatible>` for host-level Serilog and ASP.NET Core integrations, while `samples/EricksonLopez.EnterpriseApi.Showcase` demonstrates source-generated JSON serialization via `ShowcaseJsonContext`.
