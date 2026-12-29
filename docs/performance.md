# Performance & Allocation Guide — EnterpriseApi

> **Category**: D — Enterprise Reference Consumer (`<IsPackable>false</IsPackable>`)  
> **Target Framework**: `.NET 10.0` (`net10.0`)

---

## 1. Architectural Performance Principles

`EnterpriseApi` avoids common throughput bottlenecks in ASP.NET Core enterprise services through four structural choices:

1. **Value-Type Return Contracts (`ValueTask<Result<T>>`)**: All Mediator handlers (`CreateProductHandler`, `CreateProductsBatchHandler`, `UpdateProductHandler`, `AdjustStockHandler`, `GetProductByIdHandler`, `GetProductsByIdsHandler`, `GetProductsPagedHandler`) return `ValueTask<Result>` or `ValueTask<Result<T>>`, avoiding heap `Task` allocations when short-circuiting synchronously.
2. **Zero Control-Flow Exceptions**: Domain validation (`Product.Create`, `Product.UpdateDetails`, `Product.AddStock`, `Product.RemoveStock`) and `CreateProductValidator` / `CreateProductsBatchValidator` / `UpdateProductValidator` return struct-based `Result` / `Error` values instead of throwing exceptions and unwinding stacks.
3. **Compile-Time Mediator Dispatching**: `EricksonLopez.Mediator.Generator` emits static handler registration at build time via `AddEricksonLopezMediator()` and `AddMediatorFluentValidation()`, eliminating startup assembly scanning and runtime reflection dispatch.
4. **Raw Parameterized Dapper SQL & Vectorized PostgreSQL `UNNEST`**: `ProductRepository` executes explicit parameterized `CommandDefinition` SQL queries mapped into an internal `sealed record ProductRow` and reconstituted via `Product.Reconstitute(...)`, while `AddBatchAsync` and `FindManyByIdsAsync` pack columnar arrays into PostgreSQL `UNNEST(...)` (`WITH ORDINALITY` on batch reads) to eliminate N+1 round-trips and dynamic SQL string concatenation.

---

## 2. Allocation & Runtime Profile by Layer

| Component | Operation | Allocation / Execution Profile |
|---|---|---|
| `Product.Create` | Aggregate creation & invariant checks | Single `Product` + `ProductCreatedEvent` allocation; `Result<Product>` is a struct |
| `Product.Reconstitute` | Cold-storage hydration | Single `Product` allocation; zero domain event allocations |
| `Product.AddStock` / `RemoveStock` | In-memory stock invariant check | Zero heap allocations on valid transitions |
| `ProductRepository` | `FindAsync` / `GetPagedAsync` / `AddAsync` / `UpdateAsync` | Parameterized Dapper `CommandDefinition` over scoped `NpgsqlConnection` |
| `ProductRepository` | `AddBatchAsync` / `FindManyByIdsAsync` | Single-round-trip vectorized PostgreSQL `UNNEST` array parameters (`WITH ORDINALITY` order preservation on reads; bounded to `<= 1,000` items in CQRS layer) |
| `RequestContextMiddleware` | `InvokeAsync` | O(1) header lookup and `TraceIdentifier` assignment per request |
| `ShowcaseJsonContext` | Source-generated JSON serialization | Compile-time `JsonTypeInfo<T>` metadata; zero runtime reflection |

---

## 3. Native AOT & Trimming Status

- `EnterpriseApi.Domain`, `EnterpriseApi.Application`, `EnterpriseApi.Infrastructure`, and `EricksonLopez.Hosting.Aspire` build with `<IsAotCompatible>true</IsAotCompatible>` and `<EnableTrimAnalyzer>true</EnableTrimAnalyzer>` under `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>` with `0` warnings.
- `EnterpriseApi.Api` intentionally sets `<IsAotCompatible>false</IsAotCompatible>` and `<EnableTrimAnalyzer>false</EnableTrimAnalyzer>` due to full ASP.NET Core host, Serilog configuration binding, and Npgsql/Dapper host integration.
- `samples/EricksonLopez.EnterpriseApi.Showcase` demonstrates source-generated JSON serialization via `ShowcaseJsonContext` (`JsonSerializerContext`).
