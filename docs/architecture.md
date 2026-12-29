# Architecture Guide — EricksonLopez.EnterpriseApi

> **Category**: D — Enterprise Reference Consumer (`<IsPackable>false</IsPackable>`)  
> **Target Framework**: `.NET 10.0` (`net10.0`)  
> **Core Invariants**: Clean Architecture, Result Pattern, Explicit Imports (`<ImplicitUsings>disable</ImplicitUsings>`), Strong-Name Signed (`EricksonLopez.snk`), Trim/AOT-Safe Core Libraries.

---

## 1. System Overview & Core Purpose

`EnterpriseApi` serves as the canonical enterprise application host, Clean Architecture reference implementation, and cloud-native integration chassis for the `EricksonLopez.*` ecosystem. It unifies ecosystem primitives across `L0`–`L4` (`Result`, `SharedKernel`, `Mediator`, `Validation`, `Pagination`, `Transaction`, `Events.OpenTelemetry`, `SqlBuilder.OpenTelemetry`) into a Minimal API vertical slice architecture.

### Mission & Architectural Boundaries
- **Core Mission**: Provide an observable, predictable ASP.NET Core 10 host demonstrating CQRS command/query separation, FluentValidation pipeline interception, monadic `Result` error handling, parameterized Dapper persistence over PostgreSQL, and Aspire-aligned service defaults.
- **Scope Matrix**:
  - *In-Scope*: Minimal API route groups (`ProductEndpoints`), compile-time `EricksonLopez.Mediator` dispatching + `EricksonLopez.Mediator.FluentValidation`, aggregate root invariant enforcement (`Product`), Dapper + `NpgsqlConnection` persistence (`ProductRepository`), JWT Bearer authentication (`JwtTokenService`), correlation middleware (`RequestContextMiddleware`), OpenTelemetry metrics/tracing, Serilog logging, and `EricksonLopez.Hosting.Aspire` health/telemetry defaults.
  - *Prohibited*: Opaque ORM change trackers, reflection-driven endpoint scanning, and throwing exceptions for expected validation or domain control flow.

---

## 2. Clean Architecture Layering, Decision Matrix & Port Contracts

`EnterpriseApi` enforces unidirectional dependency flow across 4 application projects and 1 Aspire service-defaults project:

```text
EnterpriseApi.Api (Presentation & Composition Root)
       │
       ├──▶ EnterpriseApi.Application (CQRS Use Cases & Ports) ──▶ EnterpriseApi.Domain (Aggregates & Events)
       │                                                                    ▲
       └──▶ EnterpriseApi.Infrastructure (PostgreSQL Dapper & JWT Adapters) ┘

EricksonLopez.Hosting.Aspire (Standalone Cloud-Native Service Defaults consumed by hosts & Showcase)
```

### Clean Architecture Decision Matrix

| Layer | Permitted Responsibilities | Prohibited Elements |
|---|---|---|
| **Domain** (`EnterpriseApi.Domain`) | `Product` aggregate root, domain invariants, `ProductCreatedEvent`, `Result` / `Result<T>` returns | Infrastructure references, HTTP abstractions, Dapper/SQL, serialization |
| **Application** (`EnterpriseApi.Application`) | CQRS commands, queries, handlers, FluentValidation validators, `ProductDto`, port interfaces (`IProductRepository`, `IJwtTokenService`, `ICurrentUser`) | Direct `NpgsqlConnection` / Dapper calls, Minimal API handlers, JWT signing libraries |
| **Infrastructure** (`EnterpriseApi.Infrastructure`) | Parameterized Dapper `ProductRepository`, `JwtTokenService` (HMAC-SHA256 / CSPRNG) | Domain invariant logic, HTTP endpoint routing |
| **Presentation & Hosting** (`EnterpriseApi.Api`, `EricksonLopez.Hosting.Aspire`) | Minimal APIs (`ProductEndpoints`), `RequestContextMiddleware`, `ServiceCollectionExtensions`, `HttpContextCurrentUser`, OpenTelemetry, health checks (`/health`, `/alive`), Serilog | Domain invariant rules, raw SQL queries |

### Port Contracts vs. Adapters
- **Application Ports**: `IProductRepository`, `IJwtTokenService`, and `ICurrentUser` are declared inside `EnterpriseApi.Application.Common.Interfaces`.
- **Infrastructure Adapters**: `ProductRepository` (Dapper + `NpgsqlConnection`) and `JwtTokenService` (HMAC-SHA256) reside in `EnterpriseApi.Infrastructure`.
- **Presentation & Composition Root**: `EnterpriseApi.Api` registers application, infrastructure, authentication, Serilog, OpenTelemetry, CORS, output caching, and Minimal API routes (`ProductEndpoints`), plus `HttpContextCurrentUser` (`internal sealed class`) implementing `ICurrentUser`.
- **Cloud Hosting Defaults**: `EricksonLopez.Hosting.Aspire` provides `EcosystemServiceDefaultsExtensions` (`AddEcosystemServiceDefaults`, `ConfigureOpenTelemetry`, `AddDefaultHealthChecks`, `MapDefaultEndpoints`).

---

## 3. Runtime Lifecycles (Bootstrap, Execution, Teardown)

### 3.1 Bootstrap & Dependency Injection
1. **Host Instantiation**: `WebApplication.CreateBuilder(args)` initializes configuration and hosting defaults.
2. **Service Registration (`EnterpriseApi.Api/Program.cs` & `ServiceCollectionExtensions`)**:
   - `builder.AddSerilog()` configures Serilog structured logging from configuration.
   - `builder.Services.AddApplication()` registers `AddEricksonLopezMediator()`, `AddMediatorFluentValidation()`, `CreateProductValidator`, `CreateProductsBatchValidator`, `GetProductsByIdsValidator`, `UpdateProductValidator`, and validation failure factories for `Guid`, `IReadOnlyList<Guid>`, and `IReadOnlyList<ProductDto>`.
   - `builder.Services.AddInfrastructure(configuration)` registers scoped `NpgsqlConnection`, `IProductRepository` (`ProductRepository`), singleton `IDbConnectionFactory` (`PostgreSqlConnectionFactory`), scoped `ITransactionManager` (`TransactionManager`), `IJwtTokenService` (`JwtTokenService`), `IHttpContextAccessor`, and `ICurrentUser` (`HttpContextCurrentUser`).
   - `builder.Services.AddAuth(configuration)` configures JWT Bearer validation (`ClockSkew = TimeSpan.Zero`).
   - `builder.Services.AddOpenTelemetryObservability()` binds `ResultMetrics`, `SqlBuilderInstrumentation`, `EricksonLopez.Mediator`, and `EricksonLopez.Events` telemetry inside `EnterpriseApi.Api/Program.cs`, paired with `AddHealthChecks().AddNpgSql(...)` and `MapHealthChecks("/health")`.
   - `EricksonLopez.Hosting.Aspire` (`builder.AddEcosystemServiceDefaults()` and `app.MapDefaultEndpoints()` for `/health` and `/alive`) is demonstrated standalone in `samples/EricksonLopez.EnterpriseApi.Showcase` and tested in `tests/EricksonLopez.Hosting.Aspire.Tests`, rather than being referenced directly by `EnterpriseApi.Api.csproj`.
3. **Middleware & Endpoint Pipeline**: `UseSerilogRequestLogging()`, `UseExceptionHandler()`, `UseStatusCodePages()`, optional `MapOpenApi()`, `UseHttpsRedirection()`, `UseCors()`, `UseOutputCache()`, `UseAuthentication()`, `UseAuthorization()`, `UseMiddleware<RequestContextMiddleware>()`, `MapProductEndpoints()`, and health check endpoints.

### 3.2 Execution Lifecycle (6 Stages)
1. **Stage 1 (Entry & Context Resolution)**: `RequestContextMiddleware` binds `X-Correlation-Id` and `HttpContext.TraceIdentifier`; JWT Bearer middleware validates caller claims into `ICurrentUser`.
2. **Stage 2 (Validation Interception)**: `ISender.Send(...)` invokes `EricksonLopez.Mediator.FluentValidation` (`CreateProductValidator` / `CreateProductsBatchValidator` / `GetProductsByIdsValidator` / `UpdateProductValidator`), short-circuiting invalid inputs as `Result` failures.
3. **Stage 3 (Domain Invariant Enforcement)**: `Product.Create(...)` (including all-or-nothing pre-transaction batch validation in `CreateProductsBatchHandler`), `Product.UpdateDetails(...)`, `Product.AddStock(...)`, or `Product.RemoveStock(...)` enforce invariants and return `Result` / `Result<Product>`.
4. **Stage 4 (Transactional & Vectorized `UNNEST` Persistence)**: Handlers open `await using var tx = await transactionManager.BeginAsync(...)`, execute parameterized Dapper SQL (including single-round-trip `UNNEST` batch writes via `AddBatchAsync` and `UNNEST(...) WITH ORDINALITY` batch reads via `FindManyByIdsAsync`) in `ProductRepository`, and commit via `tx.CommitAsync(...)`.
5. **Stage 5 (Telemetry & Projection)**: OpenTelemetry traces/metrics and Serilog record execution; queries project `Product` into `ProductDto` and `PagedList<ProductDto>`.
6. **Stage 6 (Deterministic HTTP Mapping)**: `ProductEndpoints` translates `Result` / `Result<T>` to `200 OK` (`ToPagedResponse` / `ProductDto`), `201 Created`, `204 NoContent`, or RFC 7807/9457 `NotFound` / `ValidationProblem` / `Conflict` / `Problem`.

### 3.3 Teardown & Graceful Shutdown
- Scoped `ITransaction` and `NpgsqlConnection` instances dispose deterministically at the end of each request scope.
- OpenTelemetry providers flush buffered spans and metrics on host shutdown.

---

## 4. Invariant Enforcement & Result Pattern

All expected validation and domain failures are represented explicitly via `Result` and `Result<T>` from `EricksonLopez.Result`:
- **Validation Errors**: `ErrorType.Validation` (`Product.NameRequired`, `Product.NameTooLong`, `Product.InvalidPrice`, `Product.InvalidStock`, `Product.InvalidQuantity`, `Product.InsufficientStock`, or FluentValidation `InnerErrors`).
- **Missing Resources**: `ErrorType.NotFound` (`Product.NotFound`).
- **Unhandled Host Faults**: Captured by `app.UseExceptionHandler()` and `app.UseStatusCodePages()` without leaking stack traces.

---

## 5. Native AOT & Zero-Allocation Principles

- **Trim/AOT Compatibility in Core & Hosting Libraries**: `EnterpriseApi.Domain`, `EnterpriseApi.Application`, `EnterpriseApi.Infrastructure`, and `EricksonLopez.Hosting.Aspire` compile with `<IsAotCompatible>true</IsAotCompatible>` and `<EnableTrimAnalyzer>true</EnableTrimAnalyzer>` under `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`. (`EnterpriseApi.Api` disables trim analyzer due to ASP.NET Core MVC/Serilog/Npgsql host integration.)
- **Source-Generated Mediator & JSON**: `EnterpriseApi.Application` uses `EricksonLopez.Mediator.Generator` for compile-time handler registration; `EricksonLopez.EnterpriseApi.Showcase` demonstrates `ShowcaseJsonContext` (`JsonSerializerContext`) for zero-reflection JSON serialization.
- **Reduced Allocation Async**: All Mediator handlers return `ValueTask<Result>` or `ValueTask<Result<T>>`.

---

## 6. Thread Safety & Concurrency Guarantees

- **Immutable Contracts**: Commands, queries, `CreateProductBatchItem`, `ProductCreatedEvent`, `ProductDto`, `GetProductsByIdsRequest`, `UpdateProductRequest`, and `AdjustStockRequest` are declared as `sealed record` types.
- **Scoped Database Connections**: `NpgsqlConnection` is scoped per request (`AddScoped`), never shared across concurrent requests.
- **Stateless Middleware**: `RequestContextMiddleware` operates solely on the active `HttpContext` and `Activity.Current`.

---

## 7. C4 Architecture (Levels 1–3) & AST-Grounded Mermaid 12 Suite

### 7.1 C4 Level 1 — System Context

```mermaid
flowchart TD
    Client["API Consumers / HTTP Clients (Bearer JWT & JSON)"] -->|"HTTPS / JSON (/api/products, /health)"| System["EricksonLopez.EnterpriseApi (.NET 10 Reference API)"]
    Operator["Platform & Observability Operators"] -->|"Health Probes & Telemetry Inspection"| System
    System -->|"Parameterized SQL over Npgsql (Dapper)"| Postgres[("PostgreSQL 17 Database (products table)")]
    System -->|"Structured Logs & OTel Spans / Metrics"| Telemetry["Serilog Console & OpenTelemetry Exporters"]
```

### 7.2 C4 Level 2 — Containers

```mermaid
flowchart TD
    Client["HTTP Client / Swagger / curl"] -->|"HTTP/HTTPS :5286 / :7228 / :8080"| ApiHost["EnterpriseApi.Api (ASP.NET Core 10 Minimal API / Docker aspnet:10.0-alpine)"]
    subgraph InProcess ["In-Process Clean Architecture Layers (net10.0, IsPackable=false)"]
        ApiHost --> AppLayer["EnterpriseApi.Application (Mediator + FluentValidation + Ports)"]
        ApiHost --> InfraLayer["EnterpriseApi.Infrastructure (Dapper + JwtTokenService)"]
        InfraLayer --> AppLayer
        AppLayer --> DomainLayer["EnterpriseApi.Domain (Product Aggregate + DomainEvent)"]
    end
    InfraLayer -->|"NpgsqlConnection + ITransactionManager"| Postgres[("PostgreSQL 17 (products)")]
    Showcase["EricksonLopez.EnterpriseApi.Showcase (Standalone CLI / Web Host)"] -->|"In-Memory Ports & Aspire Defaults"| Aspire["EricksonLopez.Hosting.Aspire (OpenTelemetry + /health + /alive)"]
    Showcase --> ApiHost
```

### 7.3 C4 Level 3 — Components & Package Dependencies

```mermaid
flowchart TD
    subgraph Presentation ["Presentation & Hosting"]
        Api["EnterpriseApi.Api (net10.0 Web Host)"]
        Aspire["EricksonLopez.Hosting.Aspire (net10.0)"]
    end

    subgraph Application ["Application Core"]
        App["EnterpriseApi.Application (net10.0)"]
    end

    subgraph Infrastructure ["Infrastructure Adapters"]
        Infra["EnterpriseApi.Infrastructure (net10.0)"]
    end

    subgraph Domain ["Domain Core"]
        Dom["EnterpriseApi.Domain (net10.0)"]
    end

    subgraph Ecosystem ["Ecosystem Packages (L0-L4)"]
        Result["EricksonLopez.Result"]
        Shared["EricksonLopez.SharedKernel"]
        Mediator["EricksonLopez.Mediator + Validation"]
        Pagination["EricksonLopez.Pagination"]
        Transaction["EricksonLopez.Transaction"]
    end

    Api --> App
    Api --> Infra
    Infra --> App
    App --> Dom
    Dom --> Result
    Dom --> Shared
    App --> Mediator
    App --> Pagination
    App --> Transaction
    Aspire -. "Consumed by Host & Showcase" .-> Api
```

### 7.4 End-to-End Request Flow

```mermaid
flowchart LR
    Req["HTTP Request: POST /api/products"] --> MW["RequestContextMiddleware: Bind X-Correlation-Id"]
    MW --> Auth["JwtBearer Auth Check"]
    Auth -- "Unauthorized" --> Resp401["401 Unauthorized"]
    Auth -- "Authorized" --> EP["ProductEndpoints.MapProductEndpoints"]
    EP --> Send["ISender.Send(CreateProductCommand)"]
    Send --> Val{"CreateProductValidator"}
    Val -- "Invalid" --> ErrVal["Result.Failure(Validation)"]
    Val -- "Valid" --> Handler["CreateProductHandler.Handle()"]
    Handler --> Create{"Product.Create()"}
    Create -- "Invariant Violated" --> ErrDom["Result.Failure(Domain Validation)"]
    Create -- "Valid" --> Tx["ITransactionManager.BeginAsync()"]
    Tx --> Repo["ProductRepository.AddAsync()"]
    Repo --> Commit["ITransaction.CommitAsync()"]
    Commit --> Ok["Result&lt;Guid&gt;.Success(product.Id)"]
    Ok --> Http201["201 Created (GetProductById)"]
    ErrVal --> Http400["400 ValidationProblem"]
    ErrDom --> Http400
```

### 7.5 Runtime Component Interaction Sequence

```mermaid
sequenceDiagram
    autonumber
    participant Client as "HTTP Client"
    participant MW as "RequestContextMiddleware"
    participant EP as "ProductEndpoints"
    participant Med as "ISender"
    participant Handler as "CreateProductHandler"
    participant Dom as "Product"
    participant Tx as "ITransactionManager"
    participant Repo as "ProductRepository"

    Client->>MW: "POST /api/products"
    MW->>EP: "Set X-Correlation-Id & TraceIdentifier"
    EP->>Med: "Send(CreateProductCommand, ct)"
    Med->>Med: "Run CreateProductValidator"
    Med->>Handler: "Handle(command, ct)"
    Handler->>Dom: "Product.Create(name, description, price, initialStock)"
    Dom-->>Handler: "Result<Product>"
    Handler->>Tx: "BeginAsync(ct)"
    Tx-->>Handler: "ITransaction"
    Handler->>Repo: "AddAsync(product, ct)"
    Repo-->>Handler: "Task completed"
    Handler->>Tx: "CommitAsync(ct)"
    Handler-->>EP: "Result<Guid>"
    EP-->>Client: "201 Created or ValidationProblem"
```

### 7.6 Domain Entities & Port Contracts

```mermaid
classDiagram
    class Product {
        +string Name
        +string Description
        +decimal Price
        +int StockQuantity
        +bool IsActive
        +DateTime CreatedAt
        +DateTime? UpdatedAt
        +Create(name, description, price, initialStock) Result~Product~
        +Reconstitute(id, name, description, price, stockQuantity, isActive, createdAt, updatedAt) Product
        +UpdateDetails(name, description, price) Result
        +AddStock(quantity) Result
        +RemoveStock(quantity) Result
        +Deactivate() void
        +Activate() void
    }

    class ProductCreatedEvent {
        +Guid ProductId
        +string Name
        +decimal Price
    }

    class IProductRepository {
        <<interface>>
        +FindAsync(id, ct) Task~Product?~
        +FindManyByIdsAsync(ids, ct) Task~IReadOnlyList~Product~~
        +GetPagedAsync(pagination, search, ct) Task~PagedList~Product~~
        +AddAsync(product, ct) Task
        +AddBatchAsync(products, ct) Task~int~
        +UpdateAsync(product, ct) Task
        +ExistsAsync(id, ct) Task~bool~
    }

    class IJwtTokenService {
        <<interface>>
        +GenerateAccessToken(userId, email, roles) string
        +GenerateRefreshToken() string
    }

    class ICurrentUser {
        <<interface>>
        +Guid? UserId
        +string? Email
        +bool IsAuthenticated
    }

    class ProductRepository {
        +FindAsync(id, ct) Task~Product?~
        +FindManyByIdsAsync(ids, ct) Task~IReadOnlyList~Product~~
        +GetPagedAsync(pagination, search, ct) Task~PagedList~Product~~
        +AddAsync(product, ct) Task
        +AddBatchAsync(products, ct) Task~int~
        +UpdateAsync(product, ct) Task
        +ExistsAsync(id, ct) Task~bool~
    }

    class JwtTokenService {
        +GenerateAccessToken(userId, email, roles) string
        +GenerateRefreshToken() string
    }

    Product ..> ProductCreatedEvent : "raises on Create()"
    IProductRepository <|.. ProductRepository
    IJwtTokenService <|.. JwtTokenService
```

### 7.7 Error Classification & HTTP Mapping Decision Tree

```mermaid
flowchart TD
    Cmd["Incoming Command / Query"] --> Pipe{"FluentValidation Pipeline"}
    Pipe -- "Failure" --> EVal["ErrorType.Validation (InnerErrors)"]
    Pipe -- "Pass" --> Exec{"Handler + Domain Execution"}
    Exec -- "Missing Entity" --> ENotFound["ErrorType.NotFound"]
    Exec -- "Invariant Breach" --> EVal
    Exec -- "Conflict" --> EConflict["ErrorType.Conflict"]
    Exec -- "Unexpected Error" --> EOther["ErrorType.Failure"]
    Exec -- "Success" --> Ok["HTTP 200 OK / 201 Created / 204 NoContent"]

    EVal --> Map400["Results.ValidationProblem() (400)"]
    ENotFound --> Map404["Results.NotFound() (404)"]
    EConflict --> Map409["Results.Conflict() (409)"]
    EOther --> Map500["Results.Problem() (500)"]
```

### 7.8 Product Lifecycle State Machine

```mermaid
stateDiagram-v2
    [*] --> Active: "Product.Create() [IsActive = true]"
    Active --> Active: "UpdateDetails() / AddStock() / RemoveStock()"
    Active --> Inactive: "Deactivate()"
    Inactive --> Active: "Activate()"
    Inactive --> Inactive: "UpdateDetails() / AddStock() / RemoveStock()"
```

---

## 8. Architectural Contract Summary (`WHAT / WHY / WHEN / HOW / TRADE-OFFS`)

- **WHAT**: Reference Clean Architecture + DDD Minimal API host (`net10.0`, `<IsPackable>false</IsPackable>`) integrating `EricksonLopez.Result`, `SharedKernel`, `Mediator`, `Pagination`, `Transaction`, and OpenTelemetry extensions.
- **WHY**: Eliminates reflection-based MediatR assembly scanning, ORM change-tracker allocations, and exception-driven control flow while keeping `Domain`, `Application`, `Infrastructure`, and `EricksonLopez.Hosting.Aspire` trim/AOT-compatible.
- **WHEN**: Use as the architectural template for `.NET 10.0` microservices consuming `EricksonLopez.*` packages; do **not** treat it as a NuGet-packable library or an out-of-the-box multi-tenant/outbox template (those capabilities reside in dedicated `EricksonLopez.*` packages not currently wired into `ProductEndpoints`).
- **HOW**: See `ServiceCollectionExtensions` (`AddApplication`, `AddInfrastructure`, `AddAuth`, `AddOpenTelemetryObservability`, `AddSerilog`), `ProductEndpoints.MapProductEndpoints`, and `samples/EricksonLopez.EnterpriseApi.Showcase`.
- **TRADE-OFFS & Scope Boundaries**:
  - `ProductRepository` executes parameterized Dapper `CommandDefinition` SQL queries per operation (single-row `INSERT`/`UPDATE`, `COUNT(*)` + `LIMIT`/`OFFSET`) and single-round-trip PostgreSQL `UNNEST` batch queries (`AddBatchAsync` via multi-array `FROM UNNEST(...)` and `FindManyByIdsAsync` via `INNER JOIN UNNEST(@Ids) WITH ORDINALITY`).
  - `EnterpriseApi.Api` sets `<IsAotCompatible>false</IsAotCompatible>` and `<EnableTrimAnalyzer>false</EnableTrimAnalyzer>` for full ASP.NET Core / Serilog / Npgsql host integration.
  - `src/EnterpriseApi.Api/Program.cs` configures `policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()` and `appsettings.json` contains a placeholder `Jwt:SecretKey` for local reference convenience; production deployments must restrict CORS origins and inject secrets via environment variables (`Jwt__SecretKey`, `ConnectionStrings__DefaultConnection`).
  - `src/EnterpriseApi.Api/Dockerfile` builds `EnterpriseApi.Api.csproj` standalone (`sdk:10.0-alpine` → `aspnet:10.0-alpine`, non-root `appuser`, port `8080`, `HEALTHCHECK` on `/health`); no `docker-compose.yml` exists in the repository.
