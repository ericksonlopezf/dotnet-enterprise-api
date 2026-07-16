# dotnet-enterprise-api

[![CI](https://img.shields.io/github/actions/workflow/status/ericksonlopezf/dotnet-enterprise-api/ci.yml?branch=main&style=for-the-badge&logo=githubactions&logoColor=white&label=CI)](https://github.com/ericksonlopezf/dotnet-enterprise-api/actions)
[![.NET](https://img.shields.io/badge/.NET_10-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg?style=for-the-badge)](LICENSE)

Enterprise-grade REST API template built on **Clean Architecture**, **CQRS**, and **DDD** principles with ASP.NET Core 10 Minimal APIs.

> **This is the anchor project of the ecosystem.** It consumes [`dotnet-shared-kernel`](https://github.com/ericksonlopezf/dotnet-shared-kernel) and [`dapper-extensions-pg`](https://github.com/ericksonlopezf/dapper-extensions-pg) as NuGet packages, and demonstrates how these abstractions compose into a real production-grade API.

---

## Architecture

```
src/
├── EnterpriseApi.Domain/          ← Entities, value objects, domain events
│   └── Products/                  ← Product aggregate
├── EnterpriseApi.Application/     ← CQRS: Commands, Queries, Validators, Behaviors
│   ├── Products/Commands/         ← CreateProduct, UpdateProduct, AdjustStock
│   ├── Products/Queries/          ← GetProductById, GetProductsPaged
│   └── Common/Behaviors/          ← MediatR pipeline: ValidationBehavior
├── EnterpriseApi.Infrastructure/  ← Dapper repositories, JWT, migrations
│   ├── Persistence/Repositories/  ← ProductRepository (Dapper + UNNEST)
│   └── Auth/                      ← JwtTokenService
└── EnterpriseApi.Api/             ← Minimal API endpoints, middleware, DI wiring
    ├── Endpoints/Products/        ← ProductEndpoints (MapGroup)
    └── Middleware/                ← RequestContextMiddleware (Correlation ID)

tests/
├── EnterpriseApi.Tests.Unit/      ← Domain + Application handler tests (NSubstitute)
└── EnterpriseApi.Tests.Integration/ ← API + DB tests (Testcontainers + WebApplicationFactory)
```

### Dependency graph

```
Domain ← Application ← Infrastructure ← Api
          ↑
     (interfaces only — dependency inversion)
```

---

## Tech Stack

| Layer | Technology |
|---|---|
| Framework | ASP.NET Core 10 Minimal APIs |
| CQRS | MediatR 12 |
| Validation | FluentValidation 11 (pipeline behavior) |
| Persistence | Dapper + Npgsql (via `dapper-extensions-pg`) |
| Auth | JWT Bearer (HMAC-SHA256, refresh token rotation) |
| Logging | Serilog (structured, with correlation IDs) |
| Testing | xUnit + NSubstitute + AwesomeAssertions + Testcontainers |

---

## Key Patterns

### CQRS with MediatR

Commands and queries are co-located by feature:

```csharp
// Command + Validator + Handler in one file
public sealed record CreateProductCommand(string Name, decimal Price, int Stock)
    : IRequest<Result<Guid>>;

public sealed class CreateProductValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Price).GreaterThan(0);
    }
}

public sealed class CreateProductHandler(IProductRepository repo, IUnitOfWork uow)
    : IRequestHandler<CreateProductCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CreateProductCommand cmd, CancellationToken ct)
    {
        var product = Product.Create(cmd.Name, cmd.Description, cmd.Price, cmd.Stock);
        if (product.IsFailure) return product.Error;

        await repo.AddAsync(product.Value, ct);
        await uow.SaveChangesAsync(ct);
        return product.Value.Id;
    }
}
```

### ValidationBehavior (MediatR Pipeline)

FluentValidation runs automatically before every handler via `IPipelineBehavior<TRequest, TResponse>`. If validation fails, the handler is never called:

```
Request → ValidationBehavior → Handler → Response
              ↓ (if invalid)
          ValidationException → 422 Unprocessable Entity
```

### Result Pattern (no exceptions for business failures)

```csharp
// Domain method returns Result instead of throwing
public Result RemoveStock(int quantity)
{
    if (quantity > StockQuantity)
        return Error.Validation("Product.InsufficientStock", "...");
    StockQuantity -= quantity;
    return Result.Success();
}
```

### Minimal API Error Mapping

```csharp
return result.IsSuccess
    ? Results.NoContent()
    : result.Error.Type == ErrorType.NotFound
        ? Results.NotFound(result.Error.Description)
        : Results.Problem(result.Error.Description);
```

---

## Getting Started

### Prerequisites

- .NET 10 SDK
- PostgreSQL (or Docker Desktop for local development)

### Configuration

```json
// appsettings.Development.json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Database=enterprise_api;Username=postgres;Password=postgres"
  },
  "Jwt": {
    "SecretKey": "your-256-bit-secret-key-minimum-32-chars",
    "Issuer": "EnterpriseApi",
    "Audience": "EnterpriseApi.Client",
    "ExpiresMinutes": "60"
  }
}
```

### Run

```bash
dotnet run --project src/EnterpriseApi.Api
```

### Test

```bash
# Unit tests
dotnet test tests/EnterpriseApi.Tests.Unit

# Integration tests (requires Docker)
dotnet test tests/EnterpriseApi.Tests.Integration
```

---

## Related Repositories

| Repo | Role |
|---|---|
| [`dotnet-shared-kernel`](https://github.com/ericksonlopezf/dotnet-shared-kernel) | BaseEntity, Result, ValueObject, Specifications |
| [`dapper-extensions-pg`](https://github.com/ericksonlopezf/dapper-extensions-pg) | Bulk ops, pagination, transactions for PostgreSQL |
| [`testing-patterns-dotnet`](https://github.com/ericksonlopezf/testing-patterns-dotnet) | Advanced testing patterns (same domain as this API) |

---

## License

MIT © [Erickson López](https://github.com/ericksonlopezf)
