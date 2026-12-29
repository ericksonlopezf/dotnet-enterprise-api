# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [2.0.0] - 2026-12-29

### Breaking Changes

- **BC-001: Replaced `MediatR` (`14.2.0`) with `EricksonLopez.Mediator` (`3.0.0`) Across Application and Presentation Layers**
  - **Component**: `EnterpriseApi.Application` (`src/EnterpriseApi.Application/EnterpriseApi.Application.csproj`), command/query handlers (`src/EnterpriseApi.Application/Products/Commands/*.cs`, `src/EnterpriseApi.Application/Products/Queries/*.cs`), `ServiceCollectionExtensions.AddApplication` (`src/EnterpriseApi.Api/Extensions/ServiceCollectionExtensions.cs:40-49`), and `ProductEndpoints` (`src/EnterpriseApi.Api/Endpoints/Products/ProductEndpoints.cs`)
  - **Previous State**: CQRS requests and handlers implemented `MediatR` (`14.2.0`) contracts (`MediatR.IRequest<T>`, `IRequestHandler<TRequest, TResponse>`, `MediatR.ISender`) returning `Task<TResponse>` and registered via runtime assembly scanning (`services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(...))`).
  - **Current State**: Migrated all commands, queries, handlers, and Minimal API endpoints to `EricksonLopez.Mediator` (`3.0.0`) contracts (`ICommand<TResult>`, `IQuery<TResult>`, `ICommandHandler<,>`, `IQueryHandler<,>`, `ISender`) returning `ValueTask<TResponse>`, wired at compile time via `EricksonLopez.Mediator.Generator` and `services.AddEricksonLopezMediator()`.
  - **Impact**: Compile-time breaking change (`CS0246`, `CS0535`) for any downstream handler, endpoint, or unit test referencing `MediatR` types, `Task`-returning `Handle` signatures, or `AddMediatR(...)`.
  - **Migration**: Replace `using MediatR;` with `using EricksonLopez.Mediator;`, implement `ICommand<T>` / `IQuery<T>` and `ICommandHandler<,>` / `IQueryHandler<,>` returning `ValueTask<TResponse>`, and register mediators via `services.AddEricksonLopezMediator()`.
    ```csharp
    // Before (MediatR 14.2.0 reflection-based handler)
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using EricksonLopez.SharedKernel.Results;
    using MediatR;

    public sealed record CreateProductCommand(string Name, string Description, decimal Price, int InitialStock)
        : IRequest<Result<Guid>>;

    public sealed class CreateProductHandler : IRequestHandler<CreateProductCommand, Result<Guid>>
    {
        public async Task<Result<Guid>> Handle(CreateProductCommand request, CancellationToken ct)
        {
            return Guid.NewGuid();
        }
    }

    // After (EricksonLopez.Mediator 3.0.0 source-generated AOT handler)
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using EricksonLopez.Mediator;
    using EricksonLopez.Result;

    public sealed record CreateProductCommand(string Name, string Description, decimal Price, int InitialStock)
        : ICommand<Result<Guid>>;

    public sealed class CreateProductHandler : ICommandHandler<CreateProductCommand, Result<Guid>>
    {
        public async ValueTask<Result<Guid>> Handle(CreateProductCommand request, CancellationToken cancellationToken = default)
        {
            return Guid.NewGuid();
        }
    }
    ```

- **BC-002: Replaced `ValidationBehavior<TRequest, TResponse>` (`ValidationException`) with `EricksonLopez.Mediator.FluentValidation` (`3.0.0`)**
  - **Component**: `ServiceCollectionExtensions.AddApplication` (`src/EnterpriseApi.Api/Extensions/ServiceCollectionExtensions.cs:40-49`), `CreateProductValidator`, and `UpdateProductValidator` (replacing deleted `src/EnterpriseApi.Application/Common/Behaviors/ValidationBehavior.cs`)
  - **Previous State**: Custom `ValidationBehavior<TRequest, TResponse>` implemented `MediatR.IPipelineBehavior<TRequest, TResponse>` (`RequestHandlerDelegate<TResponse> next`, `Task<TResponse>`), used assembly scanning (`AddValidatorsFromAssembly`), and threw `FluentValidation.ValidationException` on invalid requests.
  - **Current State**: Removed `ValidationBehavior` and migrated to `EricksonLopez.Mediator.FluentValidation` (`3.0.0`) and `EricksonLopez.Result.FluentValidation` (`4.0.0`), explicitly registering `AddMediatorFluentValidation()`, `AddMediatorFluentValidationValidator<CreateProductValidator, CreateProductCommand>()`, `AddMediatorFluentValidationValidator<UpdateProductValidator, UpdateProductCommand>()`, and `AddMediatorValidationFailureFactory<Guid>()`, returning `Result` failures (`ErrorType.Validation` with `InnerErrors`) instead of throwing exceptions.
  - **Impact**: Compile-time and behavioral breaking change (`CS0246`, `CS0535`): custom MediatR `IPipelineBehavior<,>` implementations fail to compile until updated to `EricksonLopez.Mediator.IPipelineBehavior<TRequest, TResponse>` with `INext<TResponse>`, and callers expecting `ValidationException` now receive validation failure `Result` payloads mapped to HTTP `400 ValidationProblemDetails`.
  - **Migration**: Remove custom MediatR validation behaviors, register validators explicitly with `AddMediatorFluentValidation()` and `AddMediatorValidationFailureFactory<Guid>()`, and update any custom pipeline behaviors to accept `INext<TResponse>` and return `ValueTask<TResponse>`.
    ```csharp
    // Before (MediatR DI registration & custom delegate behavior throwing ValidationException)
    using FluentValidation;
    using MediatR;

    services.AddMediatR(cfg =>
    {
        cfg.RegisterServicesFromAssembly(typeof(CreateProductCommand).Assembly);
        cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
    });
    services.AddValidatorsFromAssembly(typeof(CreateProductCommand).Assembly);

    // After (EricksonLopez.Mediator.FluentValidation zero-allocation pipeline registration)
    using System;
    using EnterpriseApi.Application.Products.Commands;
    using EricksonLopez.Mediator;

    services.AddEricksonLopezMediator();
    services.AddMediatorFluentValidation();
    services.AddMediatorFluentValidationValidator<CreateProductValidator, CreateProductCommand>();
    services.AddMediatorFluentValidationValidator<UpdateProductValidator, UpdateProductCommand>();
    services.AddMediatorValidationFailureFactory<Guid>();
    ```

- **BC-003: Removed `IUnitOfWork` Contract in Favor of `EricksonLopez.Transaction.ITransactionManager` (`3.0.0`)**
  - **Component**: `CreateProductHandler` (`src/EnterpriseApi.Application/Products/Commands/CreateProductHandler.cs:18-42`), `UpdateProductHandler`, `AdjustStockHandler`, and `ServiceCollectionExtensions.AddInfrastructure` (`src/EnterpriseApi.Api/Extensions/ServiceCollectionExtensions.cs:64-86`) (replacing deleted `IUnitOfWork` and `NpgsqlUnitOfWork`)
  - **Previous State**: Application command handlers injected `IUnitOfWork` (which declared only `Task<int> SaveChangesAsync(CancellationToken ct = default)`) backed by a no-op `NpgsqlUnitOfWork` registration in `EnterpriseApi.Api`.
  - **Current State**: Removed `IUnitOfWork` and `NpgsqlUnitOfWork`, and migrated all transactional command handlers to `EricksonLopez.Transaction.ITransactionManager` (`3.0.0`) backed by `PostgreSqlConnectionFactory` (`IDbConnectionFactory`) and `TransactionManager` from `EricksonLopez.Transaction.PostgreSql`, opening explicit `await using` scopes via `transactionManager.BeginAsync(...)` and committing via `tx.CommitAsync(...)`.
  - **Impact**: Compile-time breaking change (`CS0246`) for any handler, persistence adapter, or unit test mocking `IUnitOfWork`, and requires `IDbConnectionFactory` and `ITransactionManager` registration in DI.
  - **Migration**: Inject `ITransactionManager` from `EricksonLopez.Transaction`, wrap write operations in `await using var tx = await transactionManager.BeginAsync(cancellationToken: ct)`, commit with `await tx.CommitAsync(ct)`, and register `IDbConnectionFactory` + `ITransactionManager` in `AddInfrastructure`.
    ```csharp
    // Before (Custom IUnitOfWork contract)
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using EnterpriseApi.Application.Common.Interfaces;
    using EricksonLopez.SharedKernel.Results;

    public sealed class CreateProductHandler(IProductRepository repository, IUnitOfWork unitOfWork)
    {
        public async Task<Result<Guid>> Handle(CreateProductCommand request, CancellationToken ct)
        {
            await repository.AddAsync(product, ct);
            await unitOfWork.SaveChangesAsync(ct);
            return product.Id;
        }
    }

    // After (EricksonLopez.Transaction.ITransactionManager)
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using EnterpriseApi.Application.Common.Interfaces;
    using EricksonLopez.Mediator;
    using EricksonLopez.Result;
    using EricksonLopez.Transaction;

    public sealed class CreateProductHandler(IProductRepository repository, ITransactionManager transactionManager)
        : ICommandHandler<CreateProductCommand, Result<Guid>>
    {
        public async ValueTask<Result<Guid>> Handle(CreateProductCommand request, CancellationToken cancellationToken = default)
        {
            await using var tx = await transactionManager.BeginAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
            await repository.AddAsync(productResult.Value, cancellationToken).ConfigureAwait(false);
            await tx.CommitAsync(cancellationToken).ConfigureAwait(false);
            return productResult.Value.Id;
        }
    }
    ```

- **BC-004: Migrated Pagination Contracts and `GET /api/products` Envelope from `EricksonLopez.SharedKernel.Pagination` to `EricksonLopez.Pagination` (`3.0.0`)**
  - **Component**: `IProductRepository.GetPagedAsync` (`src/EnterpriseApi.Application/Common/Interfaces/IProductRepository.cs:31`), `GetProductsPagedQuery`, `GetProductsPagedHandler` (`src/EnterpriseApi.Application/Products/Queries/GetProductsPagedHandler.cs:28-35`), `ProductRepository.GetPagedAsync`, and `ProductEndpoints.GetProducts` (`src/EnterpriseApi.Api/Endpoints/Products/ProductEndpoints.cs:66-76`)
  - **Previous State**: Repository and query contracts referenced `EricksonLopez.SharedKernel.Pagination` (`PaginationParameters.Of(...)`, `PagedList<ProductDto>.Create(...)`), `ProductRepository` called `EricksonLopez.DapperExtensions.PostgreSQL.Pagination.QueryPagedAsync<Product>`, and `GET /api/products` serialized `PagedList<ProductDto>` (with `pageNumber`).
  - **Current State**: Migrated to `EricksonLopez.Pagination.Abstractions` and `EricksonLopez.Pagination` (`3.0.0`) (`PaginationParameters.Create(...)`, `PagedList<Product>.WithCount(...)`, `products.Map(...)`), replaced `QueryPagedAsync` with explicit parameterized Dapper `CommandDefinition` queries, and updated `GET /api/products` to return `PagedResponse<ProductDto>` via `ToPagedResponse(httpContext.Request)` from `EricksonLopez.Pagination.AspNetCore` (exposing `page`, `nextPageUrl`, and `previousPageUrl` instead of `pageNumber`).
  - **Impact**: Compile-time breaking change (`CS0246`, `CS0117`, `CS1501`) for `IProductRepository` implementations and tests referencing `EricksonLopez.SharedKernel.Pagination`, and wire-format breaking change for HTTP clients reading `pageNumber` on `GET /api/products`.
  - **Migration**: Update imports to `EricksonLopez.Pagination`, `EricksonLopez.Pagination.Abstractions`, and `EricksonLopez.Pagination.AspNetCore`, replace `PaginationParameters.Of` with `PaginationParameters.Create`, and update HTTP clients to consume `PagedResponse<ProductDto>` (`page` instead of `pageNumber`).
    ```csharp
    // Before (EricksonLopez.SharedKernel.Pagination)
    using EricksonLopez.SharedKernel.Pagination;

    var pagination = PaginationParameters.Of(request.Page, request.PageSize);
    var products = await repository.GetPagedAsync(pagination, request.Search, ct);
    // HTTP GET /api/products returned Results.Ok(result.Value) with "pageNumber"

    // After (EricksonLopez.Pagination 3.0.0 + AspNetCore PagedResponse)
    using EricksonLopez.Pagination;
    using EricksonLopez.Pagination.Abstractions;
    using EricksonLopez.Pagination.AspNetCore;

    var pagination = PaginationParameters.Create(request.Page, request.PageSize);
    var products = await repository.GetPagedAsync(pagination, request.Search, cancellationToken).ConfigureAwait(false);
    // HTTP GET /api/products returns Results.Ok(result.Value.ToPagedResponse(httpContext.Request)) with "page"
    ```

- **BC-005: Migrated `Product` Aggregate Root and `ProductEndpoints` Mapping to `EricksonLopez.Result` (`4.0.0`) and `EricksonLopez.SharedKernel` (`5.0.0`)**
  - **Component**: `Product` aggregate root (`src/EnterpriseApi.Domain/Products/Product.cs:16,154-169`), `ProductCreatedEvent`, and `ProductEndpoints` (`src/EnterpriseApi.Api/Endpoints/Products/ProductEndpoints.cs:89-166`)
  - **Previous State**: `Product` inherited `Entity<Guid>` (`EricksonLopez.SharedKernel.Domain`) and returned `EricksonLopez.SharedKernel.Results.Result`; `Product.UpdateDetails` did not validate `name.Length > 200`; `POST /api/products` returned HTTP `201 Created` with a `null` body; and `PUT /api/products/{id}` / `POST /api/products/{id}/stock` returned HTTP `500 Problem` on validation or not-found errors.
  - **Current State**: Upgraded `Product` to `AggregateRoot<Guid>` (`EricksonLopez.SharedKernel` `5.0.0`) and `EricksonLopez.Result` (`4.0.0`), added `Product.NameTooLong` (`name.Length > 200`) validation to `Product.UpdateDetails`, updated `POST /api/products` to return the created `Guid` in the `201 Created` JSON body, and routed all endpoint failures through `ProductEndpoints.MapFailure(Error)` (`404 NotFound`, `400 ValidationProblem` grouped by `"propertyName"`, `409 Conflict`, or `500 Problem`).
  - **Impact**: Compile-time breaking change (`CS0246`, `CS0234`) for callers referencing `EricksonLopez.SharedKernel.Domain` or `EricksonLopez.SharedKernel.Results`, plus HTTP wire/status breaking changes for clients expecting empty `201` bodies, HTTP `500` on invalid updates, or names exceeding 200 characters in `UpdateDetails`.
  - **Migration**: Replace `EricksonLopez.SharedKernel.Domain` and `EricksonLopez.SharedKernel.Results` with `EricksonLopez.SharedKernel` (`5.0.0`) and `EricksonLopez.Result` (`4.0.0`), update clients to handle `201 Created` `Guid` payloads and `400`/`404`/`409` error responses, and enforce `<= 200`-character product names on updates.
    ```csharp
    // Before (Legacy SharedKernel namespaces & endpoint error mapping)
    using EricksonLopez.SharedKernel.Domain;
    using EricksonLopez.SharedKernel.Results;

    public sealed class Product : Entity<Guid> { /* ... */ }
    // UpdateProduct returned Results.Problem(result.Error.Description) on any failure
    // CreateProduct returned Results.CreatedAtRoute("GetProductById", new { id = result.Value }, null)

    // After (EricksonLopez.SharedKernel 5.0.0 + EricksonLopez.Result 4.0.0 + MapFailure)
    using System;
    using EricksonLopez.Result;
    using EricksonLopez.SharedKernel;

    public sealed class Product : AggregateRoot<Guid> { /* ... */ }
    // UpdateProduct returns result.IsSuccess ? Results.NoContent() : MapFailure(result.Error)
    // CreateProduct returns Results.CreatedAtRoute("GetProductById", new RouteValueDictionary { ["id"] = result.Value }, result.Value)
    ```

### Added
- Added canonical PostgreSQL `UNNEST` vectorized batch write and batch read use cases across all Clean Architecture layers (`IProductRepository.AddBatchAsync` & `FindManyByIdsAsync`, `ProductRepository` single-round-trip `UNNEST` insert and `WITH ORDINALITY` ordered lookup, `CreateProductBatchItem`, `CreateProductsBatchCommand`, `CreateProductsBatchValidator`, `CreateProductsBatchHandler`, `GetProductsByIdsQuery`, `GetProductsByIdsHandler`, `POST /api/products/batch`, `POST /api/products/batch/query`, unit/integration tests, and Showcase Level 05 / Level 11 coverage).
- Added `EricksonLopez.Hosting.Aspire` (`EcosystemServiceDefaultsExtensions`) providing `AddEcosystemServiceDefaults`, `ConfigureOpenTelemetry`, `AddDefaultHealthChecks`, and `MapDefaultEndpoints` (`/health` and `/alive`).
- Added `ServiceCollectionExtensions.AddOpenTelemetryObservability()` integrating `EricksonLopez.Result.OpenTelemetry`, `EricksonLopez.SqlBuilder.OpenTelemetry`, `EricksonLopez.Mediator.OpenTelemetry`, and `EricksonLopez.Events.OpenTelemetry`.
- Added `Product.Reconstitute(...)` factory method on `Product` and strongly-typed `ProductRow` Dapper projection in `ProductRepository` (replacing reflection property setting).
- Added `samples/EricksonLopez.EnterpriseApi.Showcase` (`Levels 00–11` with `ShowcaseJsonContext` Native AOT JSON source generation) and technical documentation suite under `docs/`.

### Changed
- Standardized all projects on `.NET 10.0` (`net10.0`), C# 14 (`LangVersion=14.0`), `AnalysisLevel=10.0-recommended`, `<ImplicitUsings>disable</ImplicitUsings>`, strong-name signing (`EricksonLopez.snk`), and Central Package Management (`Directory.Packages.props`).
- Aligned `Directory.Packages.props` with upstream ecosystem packages: `EricksonLopez.Events.OpenTelemetry` `3.0.0`, `EricksonLopez.Mediator*` `3.0.0`, `EricksonLopez.Pagination*` `3.0.0`, `EricksonLopez.Result*` `4.0.0`, `EricksonLopez.SharedKernel` `5.0.0`, `EricksonLopez.SqlBuilder.OpenTelemetry` `3.0.0`, `EricksonLopez.Transaction*` `3.0.0`, and `EricksonLopez.Validation` `3.0.0`.
- Refactored `EnterpriseApi.Application` and `EnterpriseApi.Domain` into single-top-level-type-per-file compilation units (`CreateProductCommand`, `CreateProductHandler`, `CreateProductValidator`, `UpdateProductCommand`, `UpdateProductHandler`, `UpdateProductValidator`, `AdjustStockCommand`, `AdjustStockHandler`, `GetProductByIdQuery`, `GetProductByIdHandler`, `GetProductsPagedQuery`, `GetProductsPagedHandler`, `ProductDto`, `ProductCreatedEvent`, `ICurrentUser`, `IJwtTokenService`, `IProductRepository`).
- Hardened `JwtTokenService.GenerateAccessToken` with `ArgumentException.ThrowIfNullOrEmpty(secretKey)` and `CultureInfo.InvariantCulture` formatting, and updated `ProductRepository` queries with explicit column projections and `CommandDefinition` cancellation tokens.

## [1.0.0] - 2026-07-16

### Added
- Initial Clean Architecture REST API template (ASP.NET Core 10 Minimal APIs)
- CQRS command/query structure and FluentValidation rules
- JWT Bearer authentication with refresh token generation (`JwtTokenService`)
- Dapper + Npgsql persistence layer (`ProductRepository`)
- Result pattern error handling and Serilog structured logging with correlation IDs
- Unit tests (`EnterpriseApi.Tests.Unit`), integration tests (`EnterpriseApi.Tests.Integration`), and GitHub Actions CI workflows

[Unreleased]: https://github.com/ericksonlopezf/dotnet-enterprise-api/compare/v2.0.0...HEAD
[2.0.0]: https://github.com/ericksonlopezf/dotnet-enterprise-api/compare/v1.0.0...v2.0.0
[1.0.0]: https://github.com/ericksonlopezf/dotnet-enterprise-api/releases/tag/v1.0.0
