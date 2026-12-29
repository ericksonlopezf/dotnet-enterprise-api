# Functional Map — `dotnet-enterprise-api` (Archetype II)

> **Architectural Archetype**: **Archetype II — Mediation, Cross-Cutting State, Security, Resilience & Data**  
> **Scope**: End-to-end execution contracts across `EnterpriseApi.Api`, `EnterpriseApi.Application`, `EnterpriseApi.Domain`, `EnterpriseApi.Infrastructure`, and `EricksonLopez.Hosting.Aspire`.  
> **Source of Truth**: All symbols and contracts below derive strictly from [api-inventory.md](api-inventory.md).

---

## 1. End-to-End Archetype II Transition Flow

```mermaid
flowchart LR
    S1["1. Application Entry & Context Resolution (RequestContextMiddleware / JwtBearer)"] --> S2["2. Pipeline Interception & Validation Guard (ISender / FluentValidation)"]
    S2 --> S3["3. Domain Invariants & Transaction Scope (Product / ITransactionManager)"]
    S3 --> S4["4. Parameterized Dapper Persistence (ProductRepository / NpgsqlConnection)"]
    S4 --> S5["5. Telemetry, OpenTelemetry Spans & Result Wrapping (Result&lt;T&gt; / Hosting.Aspire)"]
    S5 --> S6["6. Deterministic HTTP Response & Resource Disposal (ProductEndpoints / RFC 9457)"]
```

---

## 2. Per-Transition Contract Matrix

| Stage | Input Type | Responsible Component | Observable Mutation / Side Effect | Output Type |
|---|---|---|---|---|
| **Stage 1: Entry & Context Resolution** | `HttpContext` (HTTP request + optional `X-Correlation-Id` + `Bearer` JWT) | `RequestContextMiddleware`, `AddAuth` (`JwtBearer`), `HttpContextCurrentUser` | Binds `X-Correlation-Id` on response headers and `HttpContext.TraceIdentifier`; validates JWT signature, issuer, audience, and expiry (`ClockSkew = TimeSpan.Zero`); populates `ICurrentUser`. | Authenticated/correlated `HttpContext` + bound route/body DTO (`CreateProductCommand`, `UpdateProductRequest`, `AdjustStockRequest`, `GetProductsPagedQuery`, `Guid`) |
| **Stage 2: Pipeline Interception & Validation Guard** | `ICommand<T>` or `IQuery<T>` | `ISender` (`EricksonLopez.Mediator`), `AddMediatorFluentValidation()`, `CreateProductValidator`, `CreateProductsBatchValidator`, `GetProductsByIdsValidator`, `UpdateProductValidator` | Executes registered FluentValidation rules prior to handler invocation; short-circuits invalid requests with aggregated `Error` (`ErrorType.Validation`) without allocating exceptions. | Either short-circuited `Result` / `Result<T>` failure or validated request forwarded to handler |
| **Stage 3: Domain Invariants & Transaction Scope** | Validated `CreateProductCommand` / `CreateProductsBatchCommand` / `UpdateProductCommand` / `AdjustStockCommand` | `Product` (`AggregateRoot<Guid>`), `ITransactionManager` | Enforces `Name` length (`1..200`), `Price > 0`, `StockQuantity >= 0`; `Product.Create(...)` stages `ProductCreatedEvent`; `ITransactionManager.BeginAsync(...)` opens ambient `ITransactionContext`. | `Result<Product>` / `Result` + active ambient `ITransaction` |
| **Stage 4: Parameterized Dapper & `UNNEST` Persistence** | `Product`, `IReadOnlyList<Product>`, `IReadOnlyList<Guid>`, or `PaginationParameters` + `string? search` | `ProductRepository` (`IProductRepository`), `ITransactionManager.CurrentContext`, `NpgsqlConnection` | Enlists Dapper `CommandDefinition`s in `ITransactionManager.CurrentContext` (`Connection` + `Transaction`) when active, or falls back to scoped `NpgsqlConnection`; executes parameterized SQL and single-round-trip PostgreSQL `UNNEST` batch inserts (`AddBatchAsync`) / `UNNEST(...) WITH ORDINALITY` batch reads (`FindManyByIdsAsync`); commits via `ITransaction.CommitAsync(...)`. | `Product?`, `IReadOnlyList<Product>`, `PagedList<Product>`, `int`, `bool`, or committed mutation `Result` |
| **Stage 5: Telemetry & Result Wrapping** | Handler outcome (`Result`, `Result<Guid>`, `Result<ProductDto>`, `Result<PagedList<ProductDto>>`) | `EcosystemServiceDefaultsExtensions`, `ServiceCollectionExtensions.AddOpenTelemetryObservability`, `AddSerilog` | Emits OpenTelemetry traces/metrics (`AspNetCore`, `HttpClient`, `EricksonLopez.Mediator`, `EricksonLopez.Events`, `EricksonLopez.SqlBuilder`, `ResultMetrics`), Serilog structured events, and maps `PagedList<Product>` to `PagedList<ProductDto>`. | Typed `Result` / `Result<T>` returned to `ProductEndpoints` |
| **Stage 6: HTTP Dispatch & Resource Disposal** | `Result` / `Result<T>` + `HttpContext` | `ProductEndpoints.MapProductEndpoints`, `ToPagedResponse`, DI scope disposal | Serializes `200 OK` (`PagedResponse` / `ProductDto`), `201 Created` (`GetProductById`), `204 NoContent`, or RFC 7807/9457 error responses (`404 NotFound`, `400 ValidationProblem`, `409 Conflict`, `500 Problem`); disposes `ITransaction` and scoped `NpgsqlConnection`. | HTTP `IResult` response + clean pool return |

---

## 3. Five Formal Invariant Axes

### Axis (a): Caller Preconditions
- **Host Configuration**: `Jwt:SecretKey` must be non-null and non-empty (`ArgumentException.ThrowIfNullOrEmpty` in `JwtTokenService.GenerateAccessToken` and `AddAuth`); `ConnectionStrings:DefaultConnection` must be provided for `NpgsqlConnection` and health checks.
- **Builder & Extension Guards**: `EcosystemServiceDefaultsExtensions` methods enforce `ArgumentNullException.ThrowIfNull(builder)` / `ThrowIfNull(app)`.
- **Domain & Command Contracts**: `Product.Create` requires non-whitespace `name` (`<= 200` chars), `price > 0`, and `initialStock >= 0`. `Product.UpdateDetails` requires non-whitespace `name` (`<= 200` chars) and `price > 0`. `Product.AddStock` and `Product.RemoveStock` require `quantity > 0` (`RemoveStock` additionally requires `quantity <= StockQuantity`).
- **Pagination Bounds**: `GetProductsPagedHandler` constructs `PaginationParameters.Create(request.Page, request.PageSize)`, clamping/validating page boundaries before hitting persistence.

### Axis (b): Atomicity & Consistency Boundary
- **Single- & Multi-Aggregate Transaction Boundary**: Each write command (`CreateProductHandler`, `CreateProductsBatchHandler`, `UpdateProductHandler`, `AdjustStockHandler`) wraps repository persistence (`AddAsync` / `AddBatchAsync` / `UpdateAsync`) inside an explicit `await using var tx = await transactionManager.BeginAsync(...)`. `ProductRepository` enlists Dapper `CommandDefinition`s directly onto `transactionManager.CurrentContext.Connection` and `transactionManager.CurrentContext.Transaction`, invoking `await tx.CommitAsync(cancellationToken)` only after all domain invariants succeed.
- **Uncommitted Disposal Rollback**: If any failure or cancellation occurs before `tx.CommitAsync(...)`, exiting the `await using` scope rolls back and disposes the transaction without committing partial state.
- **Read Isolation & Event Suppression**: Read operations (`FindAsync`, `GetPagedAsync`) materialize aggregates via `Product.Reconstitute(...)`, which never raises `ProductCreatedEvent`, preventing phantom events during queries.

### Axis (c): Failure Model (`Result`/`Error` vs Guard Exceptions)
- **Expected Domain & Validation Failures (Zero Exceptions)**:
  - Validation pipeline failures (`CreateProductValidator`, `UpdateProductValidator`) return `Result` / `Result<Guid>` with `ErrorType.Validation` and `InnerErrors` carrying `propertyName` metadata.
  - Domain invariant rejections (`Product.NameRequired`, `Product.NameTooLong`, `Product.InvalidPrice`, `Product.InvalidStock`, `Product.InvalidQuantity`, `Product.InsufficientStock`) return `Error.Validation(...)`.
  - Missing aggregate lookups (`GetProductByIdHandler`, `UpdateProductHandler`, `AdjustStockHandler`) return `Error.NotFound("Product.NotFound", ...)`.
- **HTTP Translation (`ProductEndpoints.MapFailure`)**:
  - `ErrorType.NotFound` -> `Results.NotFound(error.Description)` (404)
  - `ErrorType.Validation` -> `Results.ValidationProblem(BuildValidationErrors(error))` (400 with `InnerErrors` grouped by `propertyName` or `error.Code`)
  - `ErrorType.Conflict` -> `Results.Conflict(error.Description)` (409)
  - Fallback `_` -> `Results.Problem(error.Description)` (500)
- **Guard Exceptions (Developer / Misconfiguration Defects Only)**:
  - `ArgumentNullException` for null DI builders (`EcosystemServiceDefaultsExtensions`) and `ArgumentException` for missing `Jwt:SecretKey` (`JwtTokenService`).
  - Unhandled infrastructure exceptions are trapped by `app.UseExceptionHandler()` in `EnterpriseApi.Api/Program.cs` and emitted as masked ProblemDetails.

### Axis (d): Temporal Semantics
- **UTC Timestamps**: `Product.Create` stamps `CreatedAt = DateTime.UtcNow`; `Product.UpdateDetails` and `ProductRepository.UpdateAsync` stamp `UpdatedAt = DateTime.UtcNow`.
- **JWT Token Lifetimes**: `JwtTokenService.GenerateAccessToken` sets `notBefore: DateTime.UtcNow`, `iat` Unix seconds, and `expires: DateTime.UtcNow.AddMinutes(expiresMinutes)` (default `60`). `ServiceCollectionExtensions.AddAuth` enforces `ValidateLifetime = true` with `ClockSkew = TimeSpan.Zero` (zero grace period after expiration).
- **Output Cache TTL**: `EnterpriseApi.Api/Program.cs` configures a base `OutputCache` expiration of `TimeSpan.FromSeconds(30)`.
- **Health Endpoint Caching**: `MapDefaultEndpoints` sets `AllowCachingResponses = false` on `/health` and `/alive` so probes always reflect real-time status.
- **Cooperative Cancellation**: `CancellationToken` flows from Minimal API endpoints through `ISender.Send`, handlers, `ITransactionManager`, `IProductRepository`, and Dapper `CommandDefinition`.

### Axis (e): Safety & Liveness Guarantees Under Concurrency
- **Scoped Connection Safety**: `NpgsqlConnection`, `IProductRepository`, `ITransactionManager`, and `ICurrentUser` are registered with `ServiceLifetime.Scoped` in `AddInfrastructure`, preventing cross-request connection sharing or thread-safety hazards while ensuring prompt pool return.
- **Stateless Immutable Contracts**: All commands, queries, events (`ProductCreatedEvent`), DTOs (`ProductDto`), and HTTP request payloads (`UpdateProductRequest`, `AdjustStockRequest`) are `sealed record` types safe for concurrent dispatch.
- **Middleware Reentrancy**: `RequestContextMiddleware` captures no mutable shared state across requests and relies strictly on per-request `HttpContext` and ambient `Activity.Current`.
- **Liveness & Readiness Probes**: `AddDefaultHealthChecks` + `MapDefaultEndpoints` expose `/alive` (tagged `"live"`) and `/health` (all checks including `AddNpgSql(...)` in `EnterpriseApi.Api`) so container orchestrators can distinguish process liveness from database readiness.

---

## 4. Runtime Sequence & State Transitions

```mermaid
sequenceDiagram
    autonumber
    participant Client as "HTTP Client"
    participant MW as "RequestContextMiddleware"
    participant EP as "ProductEndpoints"
    participant Med as "ISender (EricksonLopez.Mediator)"
    participant H as "CreateProductHandler"
    participant Dom as "Product (AggregateRoot<Guid>)"
    participant Tx as "ITransactionManager"
    participant Repo as "ProductRepository (Dapper)"

    Client->>MW: "POST /api/products (Bearer JWT)"
    MW->>EP: "Propagate X-Correlation-Id & TraceIdentifier"
    EP->>Med: "Send(CreateProductCommand, ct)"
    Med->>Med: "Execute CreateProductValidator"
    Med->>H: "Handle(CreateProductCommand, ct)"
    H->>Dom: "Product.Create(name, description, price, initialStock)"
    Dom-->>H: "Result<Product>"
    H->>Tx: "BeginAsync(ct)"
    Tx-->>H: "ITransaction"
    H->>Repo: "AddAsync(product, ct)"
    Repo-->>H: "Task completed"
    H->>Tx: "CommitAsync(ct)"
    H-->>EP: "Result<Guid>"
    EP-->>Client: "201 Created (GetProductById) or ValidationProblem"
```

```mermaid
stateDiagram-v2
    [*] --> Active: "Product.Create() [IsActive = true]"
    Active --> Active: "UpdateDetails() / AddStock() / RemoveStock()"
    Active --> Inactive: "Deactivate() [IsActive = false]"
    Inactive --> Active: "Activate() [IsActive = true]"
    Inactive --> Inactive: "UpdateDetails() / Stock operations"
```
