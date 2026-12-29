# Troubleshooting Guide — EnterpriseApi

> **Category**: D — Enterprise Reference Consumer (`<IsPackable>false</IsPackable>`)  
> **Target Framework**: `.NET 10.0` (`net10.0`)

---

## 1. Diagnostic Matrix

| Issue | Symptom | Root Cause | Resolution |
|---|---|---|---|
| PostgreSQL Connection Refused | API fails database operations with `NpgsqlException: Connection refused` | PostgreSQL is offline or `ConnectionStrings:DefaultConnection` is misconfigured | Start PostgreSQL (`docker ps` / `pg_isready`) and verify `ConnectionStrings:DefaultConnection`, or run `samples/EricksonLopez.EnterpriseApi.Showcase -- --all` for in-memory execution. |
| Missing `Jwt:SecretKey` | Startup `AddAuth` throws `NullReferenceException` or `JwtTokenService.GenerateAccessToken` throws `ArgumentException` | `Jwt:SecretKey` is absent or empty in configuration | Provide a 256-bit+ `Jwt:SecretKey` via environment variables or user secrets. |
| Missing Authorization Header | `POST`, `PUT`, or `POST .../stock` returns `401 Unauthorized` | Caller omitted `Authorization: Bearer <TOKEN>` or token expired (`ClockSkew = TimeSpan.Zero`) | Issue a fresh JWT via `IJwtTokenService.GenerateAccessToken` and attach the `Bearer` header. |
| Invariant Validation Rejection | API returns `400 ValidationProblem` with `Product.InvalidPrice` or `Product.NameRequired` | Input violates `CreateProductValidator`, `UpdateProductValidator`, or `Product` invariants | Supply non-empty `Name` (`<= 200` chars), `Price > 0`, and `InitialStock >= 0`. |
| Duplicate Health Check Registration | Startup throws `ArgumentException: Duplicate health checks were registered with the name(s): self` | Both `AddEcosystemServiceDefaults()` and `AddDefaultHealthChecks()` were called on the same `IHostApplicationBuilder` | Call `AddEcosystemServiceDefaults()` alone, which already invokes `AddDefaultHealthChecks()`. |
| Duplicate `ProductCreatedEvent` | Queries trigger creation side effects | `Product.Create(...)` was called during DB row mapping | Use `Product.Reconstitute(...)` when hydrating existing database rows. |

---

## 2. Common Scenarios

### Diagnosing Missing OpenTelemetry Spans
1. Ensure `builder.Services.AddOpenTelemetryObservability()` (in `EnterpriseApi.Api`) or `builder.AddEcosystemServiceDefaults()` (in `EricksonLopez.Hosting.Aspire`) is registered.
2. When recording custom `ActivitySource` spans in tests or console tools, attach an `ActivityListener` (as demonstrated in `Level10_EnterpriseArchitecture.cs`) so `ActivitySource.StartActivity(...)` does not return `null`.
3. Register `app.UseMiddleware<RequestContextMiddleware>()` before endpoint mapping so `X-Correlation-Id` and `HttpContext.TraceIdentifier` are populated.

### Handling `Product.NotFound` and `Product.InsufficientStock`
- `GetProductByIdHandler`, `UpdateProductHandler`, and `AdjustStockHandler` return `Error.NotFound("Product.NotFound", ...)` when `IProductRepository.FindAsync` returns `null` (mapped to HTTP `404` by `ProductEndpoints`).
- `AdjustStockHandler` returns `Error.Validation("Product.InsufficientStock", ...)` when a negative delta exceeds `Product.StockQuantity` (mapped to HTTP `400 ValidationProblem`).
