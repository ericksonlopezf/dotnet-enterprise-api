# Best Practices — `dotnet-enterprise-api`

> **Category**: D — Enterprise Reference Consumer (`<IsPackable>false</IsPackable>`)  
> **Target Framework**: `.NET 10.0` (`net10.0`, C# 14)

---

## 1. Domain & Invariant Modeling

- **Protect Invariants at Construction**: Always instantiate new aggregates via `Product.Create(...)` so name length (`<= 200`), positive `Price`, non-negative `StockQuantity`, and `ProductCreatedEvent` staging are enforced atomically.
- **Reconstitute Without Side Effects**: Always call `Product.Reconstitute(...)` when hydrating database rows in repositories (`ProductRepository`) so `ProductCreatedEvent` is not raised on read queries.
- **Return Explicit `Result` / `Result<T>`**: Never throw exceptions for validation or business failures (`Product.InsufficientStock`, `Product.NotFound`). Reserve exceptions strictly for developer misconfiguration (`ArgumentNullException`, `ArgumentException`) or fatal I/O faults.

---

## 2. CQRS & Application Layer Hygiene

- **Dispatch via `ISender`**: Route commands and queries through `EricksonLopez.Mediator.ISender` so `EricksonLopez.Mediator.FluentValidation` (`CreateProductValidator`, `UpdateProductValidator`) executes automatically before handlers run.
- **Project Before Serialization**: Map `Product` aggregates to `ProductDto` inside query handlers (`GetProductByIdHandler`, `GetProductsPagedHandler`) rather than exposing domain entities from HTTP endpoints.
- **Propagate `CancellationToken`**: Thread `CancellationToken` from Minimal API endpoints through `ISender.Send`, `ITransactionManager`, `IProductRepository`, and Dapper `CommandDefinition`.

---

## 3. Persistence, Security & Hosting

- **Scope `NpgsqlConnection` Per Request**: Register `NpgsqlConnection`, `IProductRepository`, `ITransactionManager`, and `ICurrentUser` with `ServiceLifetime.Scoped` via `ServiceCollectionExtensions.AddInfrastructure(...)`.
- **Use Parameterized Dapper SQL**: Never concatenate or interpolate user input into SQL text; use `CommandDefinition` with strongly typed parameters and explicit `ProductRow` records.
- **Enforce Zero JWT Clock Skew**: Keep `ClockSkew = TimeSpan.Zero` (`AddAuth`) and inject `Jwt:SecretKey` via environment variables or secret stores at runtime.
- **Avoid Duplicate Health Checks**: Call `builder.AddEcosystemServiceDefaults()` once per host builder rather than combining it with a redundant `builder.AddDefaultHealthChecks()` call.
- **Use Source-Generated JSON Contexts for AOT**: Annotate request/response DTOs (`ProductDto`, `UpdateProductRequest`, `AdjustStockRequest`) in a `JsonSerializerContext` (`ShowcaseJsonContext`) when targeting Native AOT or trim-safe serialization.
