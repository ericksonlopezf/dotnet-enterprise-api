# Public API Reference — `dotnet-enterprise-api`

> **Category**: D — Enterprise Reference Consumer (`<IsPackable>false</IsPackable>`)  
> **Target Framework**: `.NET 10.0` (`net10.0`, C# 14)  
> **Source of Truth**: Grounded strictly in [api-inventory.md](showcase/api-inventory.md).

---

## `EnterpriseApi.Domain.Products.Product.Create`

### 1. Signature
```csharp
public static Result<Product> Create(string name, string description, decimal price, int initialStock)
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `name` | `string` | Product display name; trimmed on success. | Cannot be `null`, whitespace, or exceed 200 characters (`Product.NameRequired`, `Product.NameTooLong`). | None (required) |
| `description` | `string` | Textual product description; trimmed on creation. | Non-null string. | None (required) |
| `price` | `decimal` | Unit retail price. | Must be strictly `> 0m` (`Product.InvalidPrice`). | None (required) |
| `initialStock` | `int` | Opening inventory quantity. | Must be `>= 0` (`Product.InvalidStock`). | None (required) |

### 3. Returns
`Result<Product>` containing the newly created active `Product` aggregate (`IsActive == true`, `UpdatedAt == null`) on success, or an `ErrorType.Validation` error on invariant failure.

### 4. Exceptions & Failure Contracts
- **Expected Failures (`Result<Product>`)**: `Product.NameRequired`, `Product.NameTooLong`, `Product.InvalidPrice`, `Product.InvalidStock`.
- **Guard Exceptions**: None for domain rule violations (`NullReferenceException` only if caller passes `null` for `description` when `name` is valid).

### 5. Remarks
Enforces domain invariants at construction time, assigns `Guid.NewGuid()` and `DateTime.UtcNow`, and stages a `ProductCreatedEvent` via `RaiseDomainEvent`.

### 6. Basic Example
```csharp
using EnterpriseApi.Domain.Products;
using EricksonLopez.Result;

Result<Product> result = Product.Create("Optical Sensor", "Industrial telemetry unit", 149.99m, 25);
if (result.IsSuccess)
{
    Product product = result.Value;
}
```

### 7. Advanced Example
```csharp
using System;
using EnterpriseApi.Domain.Products;
using EricksonLopez.Result;

Result<Product> result = Product.Create("Laser Gauge", "Precision calibration gauge", 299.00m, 10);
if (result.IsFailure)
{
    Console.WriteLine($"{result.Error.Code}: {result.Error.Description}");
    return;
}
```

### 8. Best Practices
- Always inspect `IsSuccess` or `IsFailure` before accessing `result.Value`.

### 9. Performance Profile
O(1) time; allocates only the `Product` aggregate and initial `ProductCreatedEvent` record (`Result<Product>` is a value-type struct).

### 10. Common Errors
- Calling `Product.Create` when hydrating database rows; use `Product.Reconstitute` instead to avoid raising duplicate `ProductCreatedEvent`s.

### 11. When to Use
When creating a brand-new `Product` aggregate root in response to a user or domain command.

### 12. When NOT to Use
Do not use when materializing existing records from PostgreSQL or for read-only DTO projections (use `ProductDto`).

---

## `EnterpriseApi.Domain.Products.Product.Reconstitute`

### 1. Signature
```csharp
public static Product Reconstitute(
    Guid id,
    string name,
    string description,
    decimal price,
    int stockQuantity,
    bool isActive,
    DateTime createdAt,
    DateTime? updatedAt = null)
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `id` | `Guid` | Persisted aggregate identifier. | Valid persisted `Guid`. | None (required) |
| `name` | `string` | Persisted product name. | Hydrated directly without re-running `Create` validation. | None (required) |
| `description` | `string` | Persisted product description. | Hydrated directly without trimming or event emission. | None (required) |
| `price` | `decimal` | Persisted unit price. | Stored decimal price value. | None (required) |
| `stockQuantity` | `int` | Persisted stock count. | Stored integer quantity. | None (required) |
| `isActive` | `bool` | Persisted active status flag. | `true` if active, `false` if deactivated. | None (required) |
| `createdAt` | `DateTime` | Persisted UTC creation timestamp. | UTC `DateTime`. | None (required) |
| `updatedAt` | `DateTime?` | Optional UTC timestamp of last update. | `null` when never modified. | `null` |

### 3. Returns
A reconstituted `Product` instance with an empty `DomainEvents` collection.

### 4. Exceptions & Failure Contracts
- **Expected Failures**: None; assumes data loaded from persistent storage was already validated on write.
- **Guard Exceptions**: None.

### 5. Remarks
Bypasses `RaiseDomainEvent` so database queries and repository lookups never emit creation events.

### 6. Basic Example
```csharp
using System;
using EnterpriseApi.Domain.Products;

Product product = Product.Reconstitute(
    Guid.NewGuid(), "Sensor", "Telemetry node", 99.95m, 10, true, DateTime.UtcNow);
```

### 7. Advanced Example
```csharp
using System;
using EnterpriseApi.Domain.Products;

Product product = Product.Reconstitute(
    Guid.NewGuid(), "Sensor", "Telemetry node", 99.95m, 10, false,
    DateTime.UtcNow.AddDays(-7), DateTime.UtcNow);
```

### 8. Best Practices
- Preserve exact UTC timestamps from PostgreSQL when passing `createdAt` and `updatedAt`.

### 9. Performance Profile
O(1) time; single `Product` object allocation with zero domain event allocations.

### 10. Common Errors
- Using `Reconstitute` for new domain creations where `ProductCreatedEvent` and invariant checks are required.

### 11. When to Use
Inside repository implementations (such as `ProductRepository`) when hydrating `Product` from persisted rows.

### 12. When NOT to Use
Do not use for user-initiated product creation; call `Product.Create` instead.

---

## `EnterpriseApi.Domain.Products.Product.UpdateDetails`

### 1. Signature
```csharp
public Result UpdateDetails(string name, string description, decimal price)
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `name` | `string` | Updated product display name; trimmed on assignment. | Must be non-whitespace and `<= 200` characters (`Product.NameRequired`, `Product.NameTooLong`). | None (required) |
| `description` | `string` | Updated textual description; trimmed on assignment. | Non-null string. | None (required) |
| `price` | `decimal` | Updated unit price. | Must be strictly `> 0m` (`Product.InvalidPrice`). | None (required) |

### 3. Returns
`Result.Success()` when valid, updating `Name`, `Description`, `Price`, and `UpdatedAt = DateTime.UtcNow`; otherwise an `ErrorType.Validation` failure.

### 4. Exceptions & Failure Contracts
- **Expected Failures (`Result`)**: `Product.NameRequired`, `Product.NameTooLong`, `Product.InvalidPrice`.
- **Guard Exceptions**: None for business rule rejections.

### 5. Remarks
Mutates the `Product` aggregate atomically; state remains unchanged if any validation check fails.

### 6. Basic Example
```csharp
using EnterpriseApi.Domain.Products;
using EricksonLopez.Result;

Product product = Product.Create("Sensor v1", "Initial", 50.00m, 10).Value;
Result updateResult = product.UpdateDetails("Sensor v2", "Updated", 55.00m);
```

### 7. Advanced Example
```csharp
using System;
using EnterpriseApi.Domain.Products;
using EricksonLopez.Result;

Product product = Product.Create("Sensor v1", "Initial", 50.00m, 10).Value;
Result updateResult = product.UpdateDetails("Sensor v2", "Calibrated", 60.00m);
if (updateResult.IsFailure)
{
    Console.WriteLine(updateResult.Error.Code);
}
```

### 8. Best Practices
- Persist the mutated aggregate within an `ITransactionManager` scope after `UpdateDetails` succeeds.

### 9. Performance Profile
O(1) time; zero auxiliary heap allocations beyond the trimmed strings.

### 10. Common Errors
- Ignoring the returned `Result` and persisting an unchanged aggregate assuming an exception would be thrown.

### 11. When to Use
When updating catalog name, description, or price through `UpdateProductHandler`.

### 12. When NOT to Use
Do not use to adjust inventory stock levels; call `AddStock` or `RemoveStock`.

---

## `EnterpriseApi.Domain.Products.Product.AddStock`

### 1. Signature
```csharp
public Result AddStock(int quantity)
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `quantity` | `int` | Integer units to add to `StockQuantity`. | Must be strictly `> 0` (`Product.InvalidQuantity`). | None (required) |

### 3. Returns
`Result.Success()` after incrementing `StockQuantity`, or `Error.Validation("Product.InvalidQuantity", ...)` if `quantity <= 0`.

### 4. Exceptions & Failure Contracts
- **Expected Failures (`Result`)**: `Product.InvalidQuantity` (`ErrorType.Validation`).
- **Guard Exceptions**: None.

### 5. Remarks
Maintains non-negative `StockQuantity` invariant.

### 6. Basic Example
```csharp
using EnterpriseApi.Domain.Products;
using EricksonLopez.Result;

Product product = Product.Create("Relay", "Power relay", 25.00m, 10).Value;
Result res = product.AddStock(15);
```

### 7. Advanced Example
```csharp
using EnterpriseApi.Domain.Products;
using EricksonLopez.Result;

Product product = Product.Create("Relay", "Power relay", 25.00m, 10).Value;
Result res = product.AddStock(0);
if (res.IsFailure)
{
    // res.Error.Code == "Product.InvalidQuantity"
}
```

### 8. Best Practices
- Route positive stock deltas from `AdjustStockCommand` to `AddStock` and negative deltas to `RemoveStock`.

### 9. Performance Profile
O(1) time; zero heap allocations.

### 10. Common Errors
- Passing a negative delta to `AddStock` instead of calling `RemoveStock`.

### 11. When to Use
For warehouse replenishment and positive inventory adjustments.

### 12. When NOT to Use
Do not use for inventory deductions; use `RemoveStock(int)`.

---

## `EnterpriseApi.Domain.Products.Product.RemoveStock`

### 1. Signature
```csharp
public Result RemoveStock(int quantity)
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `quantity` | `int` | Integer units to deduct from `StockQuantity`. | Must satisfy `0 < quantity <= StockQuantity` (`Product.InvalidQuantity`, `Product.InsufficientStock`). | None (required) |

### 3. Returns
`Result.Success()` after decrementing `StockQuantity`, or an `ErrorType.Validation` failure (`Product.InvalidQuantity` or `Product.InsufficientStock`).

### 4. Exceptions & Failure Contracts
- **Expected Failures (`Result`)**: `Product.InvalidQuantity`, `Product.InsufficientStock`.
- **Guard Exceptions**: None.

### 5. Remarks
Prevents `StockQuantity` from ever becoming negative.

### 6. Basic Example
```csharp
using EnterpriseApi.Domain.Products;
using EricksonLopez.Result;

Product product = Product.Create("Relay", "Power relay", 25.00m, 10).Value;
Result res = product.RemoveStock(4);
```

### 7. Advanced Example
```csharp
using System;
using EnterpriseApi.Domain.Products;
using EricksonLopez.Result;

Product product = Product.Create("Relay", "Power relay", 25.00m, 5).Value;
Result res = product.RemoveStock(10);
if (res.IsFailure)
{
    Console.WriteLine($"{res.Error.Code}: {res.Error.Description}");
}
```

### 8. Best Practices
- Always persist inside a transaction via `AdjustStockHandler` when `RemoveStock` succeeds.

### 9. Performance Profile
O(1) time; zero heap allocations on success.

### 10. Common Errors
- Passing a negative integer (`-5`) from `AdjustStockCommand.Quantity` without taking `Math.Abs(request.Quantity)`.

### 11. When to Use
When fulfilling orders or reducing inventory count.

### 12. When NOT to Use
Do not use for restocking; call `AddStock(int)`.

---

## `EnterpriseApi.Domain.Products.Product.Deactivate`

### 1. Signature
```csharp
public void Deactivate()
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `None` | `N/A` | Parameterless state transition method (`IsActive = false`). | Idempotent; safe to invoke regardless of current `IsActive` value. | `N/A` |

### 3. Returns
`void`. Sets `IsActive = false`.

### 4. Exceptions & Failure Contracts
- **Expected Failures**: None (idempotent state assignment).
- **Guard Exceptions**: None.

### 5. Remarks
Idempotent; calling `Deactivate()` on an already inactive product leaves `IsActive == false`.

### 6. Basic Example
```csharp
using EnterpriseApi.Domain.Products;

Product product = Product.Create("Sensor", "Catalog item", 15.00m, 5).Value;
product.Deactivate();
```

### 7. Advanced Example
```csharp
using System.Threading;
using System.Threading.Tasks;
using EnterpriseApi.Application.Common.Interfaces;
using EnterpriseApi.Domain.Products;

static async Task RetireAsync(IProductRepository repo, Product product, CancellationToken ct)
{
    product.Deactivate();
    await repo.UpdateAsync(product, ct);
}
```

### 8. Best Practices
- Follow `Deactivate()` with `IProductRepository.UpdateAsync` inside an `ITransactionManager` boundary.

### 9. Performance Profile
O(1) time; 0 B heap allocation.

### 10. Common Errors
- Forgetting to call `UpdateAsync` after mutating `IsActive` in memory.

### 11. When to Use
When discontinuing or temporarily hiding a catalog product.

### 12. When NOT to Use
Do not use when hard-deleting or soft-deleting rows (`deleted_at` is managed at persistence level).

---

## `EnterpriseApi.Domain.Products.Product.Activate`

### 1. Signature
```csharp
public void Activate()
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `None` | `N/A` | Parameterless state transition method (`IsActive = true`). | Idempotent; safe to invoke regardless of current `IsActive` value. | `N/A` |

### 3. Returns
`void`. Sets `IsActive = true`.

### 4. Exceptions & Failure Contracts
- **Expected Failures**: None (idempotent state assignment).
- **Guard Exceptions**: None.

### 5. Remarks
Restores `IsActive = true` after prior deactivation.

### 6. Basic Example
```csharp
using EnterpriseApi.Domain.Products;

Product product = Product.Create("Sensor", "Catalog item", 15.00m, 5).Value;
product.Deactivate();
product.Activate();
```

### 7. Advanced Example
```csharp
using System.Threading;
using System.Threading.Tasks;
using EnterpriseApi.Application.Common.Interfaces;
using EnterpriseApi.Domain.Products;

static async Task ReactivateAsync(IProductRepository repo, Product product, CancellationToken ct)
{
    product.Activate();
    await repo.UpdateAsync(product, ct);
}
```

### 8. Best Practices
- Persist state changes transactionally via `IProductRepository.UpdateAsync`.

### 9. Performance Profile
O(1) time; 0 B heap allocation.

### 10. Common Errors
- Calling `Activate()` expecting it to restore stock quantity; stock must be adjusted via `AddStock`.

### 11. When to Use
When re-enabling a previously deactivated catalog item.

### 12. When NOT to Use
Do not use immediately after `Product.Create`, which initializes `IsActive = true`.

---

## `EnterpriseApi.Domain.Products.ProductCreatedEvent`

### 1. Signature
```csharp
public sealed record ProductCreatedEvent(Guid ProductId, string Name, decimal Price) : DomainEvent
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `ProductId` | `Guid` | Unique identifier of the created product. | Non-empty `Guid` assigned by `Product.Create`. | None (required) |
| `Name` | `string` | Display name of the created product. | Matches trimmed `Product.Name`. | None (required) |
| `Price` | `decimal` | Initial retail price of the created product. | Positive decimal matching `Product.Price`. | None (required) |

### 3. Returns
Immutable `ProductCreatedEvent` record inheriting `EventId` and `OccurredOn` from `EricksonLopez.SharedKernel.DomainEvent`.

### 4. Exceptions & Failure Contracts
- **Expected Failures**: None.
- **Guard Exceptions**: None.

### 5. Remarks
Raised automatically inside `Product.Create(...)` and never raised during `Product.Reconstitute(...)`.

### 6. Basic Example
```csharp
using System;
using EnterpriseApi.Domain.Products;

var evt = new ProductCreatedEvent(Guid.NewGuid(), "Sensor", 49.99m);
```

### 7. Advanced Example
```csharp
using System;
using EnterpriseApi.Domain.Products;

Product product = Product.Create("Sensor", "IoT unit", 49.99m, 10).Value;
var evt = new ProductCreatedEvent(product.Id, product.Name, product.Price);
Console.WriteLine($"{evt.EventId} @ {evt.OccurredOn:u}");
```

### 8. Best Practices
- Keep domain events immutable and carry only essential scalar snapshot fields.

### 9. Performance Profile
O(1) construction; single sealed record allocation.

### 10. Common Errors
- Publishing `ProductCreatedEvent` before the database transaction commits.

### 11. When to Use
When signaling that a new `Product` aggregate root was created.

### 12. When NOT to Use
Do not use as an HTTP API response DTO (use `ProductDto`).

---

## `EnterpriseApi.Application.Common.Interfaces.ICurrentUser`

### 1. Signature
```csharp
public interface ICurrentUser
{
    Guid? UserId { get; }
    string? Email { get; }
    bool IsAuthenticated { get; }
}
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `None` | `N/A` | Interface exposing read-only caller identity properties (`UserId`, `Email`, `IsAuthenticated`). | Returns `null` / `false` when the HTTP request is unauthenticated. | `N/A` |

### 3. Returns
Exposes `Guid? UserId`, `string? Email`, and `bool IsAuthenticated`.

### 4. Exceptions & Failure Contracts
- **Expected Failures**: Returns `null` / `false` when the request is unauthenticated.
- **Guard Exceptions**: None.

### 5. Remarks
Implemented internally in `EnterpriseApi.Api` by `HttpContextCurrentUser` and registered as scoped in `AddInfrastructure`.

### 6. Basic Example
```csharp
using EnterpriseApi.Application.Common.Interfaces;

static bool CanAudit(ICurrentUser user) => user.IsAuthenticated && user.UserId.HasValue;
```

### 7. Advanced Example
```csharp
using System;
using EnterpriseApi.Application.Common.Interfaces;

public sealed class StubCurrentUser(Guid? userId, string? email) : ICurrentUser
{
    public Guid? UserId => userId;
    public string? Email => email;
    public bool IsAuthenticated => userId.HasValue;
}
```

### 8. Best Practices
- Register `ICurrentUser` with `ServiceLifetime.Scoped` when backed by `IHttpContextAccessor`.

### 9. Performance Profile
O(1) claim lookup per property access.

### 10. Common Errors
- Capturing a scoped `ICurrentUser` inside a singleton service, causing stale `HttpContext` references.

### 11. When to Use
When application services need caller identity without depending on ASP.NET Core `HttpContext`.

### 12. When NOT to Use
Do not use for cryptographic token signing; use `IJwtTokenService`.

---

## `EnterpriseApi.Application.Common.Interfaces.IJwtTokenService`

### 1. Signature
```csharp
public interface IJwtTokenService
{
    string GenerateAccessToken(Guid userId, string email, IEnumerable<string> roles);
    string GenerateRefreshToken();
}
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `userId` | `Guid` | Authenticated user identifier emitted as `NameIdentifier` claim. | Valid `Guid`. | None (required) |
| `email` | `string` | Authenticated user email emitted as `Email` claim. | Non-null email string. | None (required) |
| `roles` | `IEnumerable<string>` | Security roles emitted as `ClaimTypes.Role` claims. | Non-null sequence of role strings. | None (required) |

### 3. Returns
`GenerateAccessToken` returns a compact signed JWT string; `GenerateRefreshToken` returns a Base64 CSPRNG token string.

### 4. Exceptions & Failure Contracts
- **Expected Failures**: None.
- **Guard Exceptions**: `JwtTokenService` throws `ArgumentException` if `Jwt:SecretKey` is null or empty.

### 5. Remarks
Decouples token issuance from `System.IdentityModel.Tokens.Jwt` in `EnterpriseApi.Application`.

### 6. Basic Example
```csharp
using System;
using EnterpriseApi.Application.Common.Interfaces;

static (string Access, string Refresh) Issue(IJwtTokenService tokens, Guid userId)
    => (tokens.GenerateAccessToken(userId, "user@ericksonlopez.dev", ["User"]), tokens.GenerateRefreshToken());
```

### 7. Advanced Example
```csharp
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using EnterpriseApi.Application.Common.Interfaces;
using EnterpriseApi.Infrastructure.Auth;
using Microsoft.Extensions.Configuration;

var key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
var cfg = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
{
    ["Jwt:SecretKey"] = key,
    ["Jwt:Issuer"] = "https://ericksonlopez.dev",
    ["Jwt:Audience"] = "https://ericksonlopez.dev/api"
}).Build();
IJwtTokenService svc = new JwtTokenService(cfg);
string jwt = svc.GenerateAccessToken(Guid.NewGuid(), "admin@ericksonlopez.dev", ["Admin"]);
```

### 8. Best Practices
- Use 256-bit or larger secret keys for HMAC-SHA256 signing.

### 9. Performance Profile
Cryptographic HMAC-SHA256 signing + 64-byte `RandomNumberGenerator` allocation per call.

### 10. Common Errors
- Omitting `Jwt:SecretKey` in configuration, which throws `ArgumentException` at runtime.

### 11. When to Use
When issuing access and refresh tokens for authenticated users.

### 12. When NOT to Use
Do not use to validate incoming tokens; ASP.NET Core `JwtBearer` middleware handles validation via `AddAuth`.

---

## `EnterpriseApi.Application.Common.Interfaces.IProductRepository`

### 1. Signature
```csharp
public interface IProductRepository
{
    Task<Product?> FindAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<Product>> FindManyByIdsAsync(IReadOnlyList<Guid> ids, CancellationToken ct = default);
    Task<PagedList<Product>> GetPagedAsync(PaginationParameters pagination, string? search = null, CancellationToken ct = default);
    Task AddAsync(Product product, CancellationToken ct = default);
    Task<int> AddBatchAsync(IReadOnlyList<Product> products, CancellationToken ct = default);
    Task UpdateAsync(Product product, CancellationToken ct = default);
    Task<bool> ExistsAsync(Guid id, CancellationToken ct = default);
}
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `id` | `Guid` | Unique identifier of the product. | Non-empty `Guid` for single-row lookups (`FindAsync`, `ExistsAsync`). | None (required) |
| `ids` | `IReadOnlyList<Guid>` | Ordered batch of product identifiers for `FindManyByIdsAsync`. | Non-null list; empty list returns empty result set. | None (required) |
| `pagination` | `PaginationParameters` | Validated page index and page size for `GetPagedAsync`. | Valid `PaginationParameters` instance. | None (required) |
| `search` | `string?` | Optional case-insensitive search substring in `GetPagedAsync`. | Filters `name` and `description` via `ILIKE` when non-whitespace. | `null` |
| `product` | `Product` | Aggregate root instance to insert or update. | Non-null `Product` aggregate. | None (required) |
| `products` | `IReadOnlyList<Product>` | Batch of aggregate roots to insert via `AddBatchAsync`. | Non-null list; empty list returns `0`. | None (required) |
| `ct` | `CancellationToken` | Cooperative cancellation token propagated to Npgsql/Dapper commands. | Optional cancellation signal. | `default` |

### 3. Returns
Asynchronous `Task` / `Task<T>` results returning `Product?`, `IReadOnlyList<Product>`, `PagedList<Product>`, `int`, or `bool`.

### 4. Exceptions & Failure Contracts
- **Expected Failures**: `FindAsync` returns `null` when missing; `ExistsAsync` returns `false`.
- **Guard Exceptions**: Connectivity or SQL errors surface as `NpgsqlException` in PostgreSQL adapters.

### 5. Remarks
Implemented in production by `ProductRepository` and in standalone demonstrations by `InMemoryProductRepository`.

### 6. Basic Example
```csharp
using System;
using System.Threading;
using System.Threading.Tasks;
using EnterpriseApi.Application.Common.Interfaces;
using EnterpriseApi.Domain.Products;

static async Task<Product?> LoadAsync(IProductRepository repo, Guid id, CancellationToken ct)
    => await repo.FindAsync(id, ct);
```

### 7. Advanced Example
```csharp
using System.Threading;
using System.Threading.Tasks;
using EnterpriseApi.Application.Common.Interfaces;
using EnterpriseApi.Domain.Products;
using EricksonLopez.Pagination;
using EricksonLopez.Pagination.Abstractions;

static async Task<PagedList<Product>> SearchAsync(IProductRepository repo, string term, CancellationToken ct)
{
    var paging = PaginationParameters.Create(1, 25);
    return await repo.GetPagedAsync(paging, term, ct);
}
```

### 8. Best Practices
- Always pass `CancellationToken` into every repository call.

### 9. Performance Profile
Single-roundtrip parameterized SQL queries in `ProductRepository`; O(1) dictionary lookups in `InMemoryProductRepository`.

### 10. Common Errors
- Registering `IProductRepository` as singleton when backed by a scoped `NpgsqlConnection`.

### 11. When to Use
In Application handlers (`CreateProductHandler`, `UpdateProductHandler`, `AdjustStockHandler`, `GetProductByIdHandler`, `GetProductsPagedHandler`).

### 12. When NOT to Use
Do not call `IProductRepository` directly from Minimal API endpoints; dispatch commands/queries via `ISender`.

---

## `EnterpriseApi.Application.Products.Commands.CreateProductCommand` & `CreateProductHandler` & `CreateProductValidator`

### 1. Signature
```csharp
public sealed record CreateProductCommand(string Name, string Description, decimal Price, int InitialStock) : ICommand<Result<Guid>>;

public sealed class CreateProductValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductValidator();
}

public sealed class CreateProductHandler(IProductRepository repository, ITransactionManager transactionManager)
    : ICommandHandler<CreateProductCommand, Result<Guid>>
{
    public ValueTask<Result<Guid>> Handle(CreateProductCommand request, CancellationToken cancellationToken = default);
}
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `Name` / `Description` / `Price` / `InitialStock` | `string`, `string`, `decimal`, `int` | `CreateProductCommand` payload fields. | `Name` non-empty & `<= 200`; `Description` non-empty; `Price > 0`; `InitialStock >= 0`. | None (required) |
| `repository` | `IProductRepository` | Repository port for persistence. | Non-null `IProductRepository` injected via DI. | None (required) |
| `transactionManager` | `ITransactionManager` | Transaction coordinator for atomic commit. | Non-null `ITransactionManager` injected via DI. | None (required) |
| `request` | `CreateProductCommand` | Command instance to handle. | Non-null command record. | None (required) |
| `cancellationToken` | `CancellationToken` | Cooperative cancellation token. | Propagated to `BeginAsync`, `AddAsync`, and `CommitAsync`. | `default` |

### 3. Returns
`ValueTask<Result<Guid>>` containing the created `Product.Id` on success, or validation/domain `Error` on failure.

### 4. Exceptions & Failure Contracts
- **Expected Failures**: FluentValidation `ErrorType.Validation` errors and `Product.Create` validation failures.
- **Guard Exceptions**: Infrastructure persistence exceptions if database connection fails.

### 5. Remarks
Registered automatically with `EricksonLopez.Mediator.Generator` when `AddApplication()` is invoked.

### 6. Basic Example
```csharp
using System;
using System.Threading.Tasks;
using EnterpriseApi.Application.Products.Commands;
using EricksonLopez.Mediator;
using EricksonLopez.Result;

static async Task<Result<Guid>> ExecuteAsync(ISender sender)
    => await sender.Send(new CreateProductCommand("Relay", "Power relay", 25.00m, 10));
```

### 7. Advanced Example
```csharp
using System;
using System.Threading;
using System.Threading.Tasks;
using EnterpriseApi.Application.Common.Interfaces;
using EnterpriseApi.Application.Products.Commands;
using EricksonLopez.Result;
using EricksonLopez.Transaction;

static async Task<Result<Guid>> InvokeHandlerAsync(IProductRepository repo, ITransactionManager tx, CancellationToken ct)
{
    var handler = new CreateProductHandler(repo, tx);
    return await handler.Handle(new CreateProductCommand("Sensor", "Optical", 100.00m, 5), ct);
}
```

### 8. Best Practices
- Dispatch `CreateProductCommand` via `ISender` in production so `CreateProductValidator` executes automatically.

### 9. Performance Profile
`ValueTask<Result<Guid>>` eliminates heap `Task` allocations on synchronous validation failure paths.

### 10. Common Errors
- Invoking `CreateProductHandler.Handle` directly when expecting `CreateProductValidator` to run (validators execute in the Mediator pipeline, though `Product.Create` still guards domain rules).

### 11. When to Use
For creating new catalog products through CQRS mediation.

### 12. When NOT to Use
Do not use for updating existing products (use `UpdateProductCommand`).

---

## `EnterpriseApi.Application.Products.Commands.UpdateProductCommand` & `UpdateProductHandler` & `UpdateProductValidator`

### 1. Signature
```csharp
public sealed record UpdateProductCommand(Guid Id, string Name, string Description, decimal Price) : ICommand<Result>;

public sealed class UpdateProductValidator : AbstractValidator<UpdateProductCommand>
{
    public UpdateProductValidator();
}

public sealed class UpdateProductHandler(IProductRepository repository, ITransactionManager transactionManager)
    : ICommandHandler<UpdateProductCommand, Result>
{
    public ValueTask<Result> Handle(UpdateProductCommand request, CancellationToken cancellationToken = default);
}
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `Id` / `Name` / `Description` / `Price` | `Guid`, `string`, `string`, `decimal` | Target product ID and updated metadata fields. | `Id != Guid.Empty`; `Name` non-empty & `<= 200`; `Price > 0`. | None (required) |
| `repository` | `IProductRepository` | Repository port for loading and saving the aggregate. | Non-null `IProductRepository`. | None (required) |
| `transactionManager` | `ITransactionManager` | Transaction coordinator for atomic commit. | Non-null `ITransactionManager`. | None (required) |
| `request` | `UpdateProductCommand` | Command payload. | Non-null command record. | None (required) |
| `cancellationToken` | `CancellationToken` | Cooperative cancellation token. | Propagated to repository and transaction calls. | `default` |

### 3. Returns
`ValueTask<Result>` returning `Result.Success()`, `Error.NotFound("Product.NotFound", ...)`, or `ErrorType.Validation`.

### 4. Exceptions & Failure Contracts
- **Expected Failures**: `Product.NotFound`, `Product.NameRequired`, `Product.NameTooLong`, `Product.InvalidPrice`.
- **Guard Exceptions**: None for expected misses or invalid inputs.

### 5. Remarks
Validates `Id`, `Name` (`<= 200`), and `Price > 0` in `UpdateProductValidator` before loading the aggregate.

### 6. Basic Example
```csharp
using System;
using System.Threading.Tasks;
using EnterpriseApi.Application.Products.Commands;
using EricksonLopez.Mediator;
using EricksonLopez.Result;

static async Task<Result> UpdateAsync(ISender sender, Guid id)
    => await sender.Send(new UpdateProductCommand(id, "Relay v2", "Updated", 30.00m));
```

### 7. Advanced Example
```csharp
using System;
using System.Threading;
using System.Threading.Tasks;
using EnterpriseApi.Application.Common.Interfaces;
using EnterpriseApi.Application.Products.Commands;
using EricksonLopez.Result;
using EricksonLopez.Transaction;

static async Task<Result> InvokeAsync(IProductRepository repo, ITransactionManager tx, Guid id, CancellationToken ct)
{
    var handler = new UpdateProductHandler(repo, tx);
    return await handler.Handle(new UpdateProductCommand(id, "Relay v2", "Updated", 30.00m), ct);
}
```

### 8. Best Practices
- Map `ErrorType.NotFound` to HTTP `404` and `ErrorType.Validation` to HTTP `400` in endpoints.

### 9. Performance Profile
Single lookup + single parameterized `UPDATE` statement within a transaction.

### 10. Common Errors
- Assuming `UpdateProductCommand` modifies stock; use `AdjustStockCommand` for inventory changes.

### 11. When to Use
When modifying catalog product name, description, or unit price.

### 12. When NOT to Use
Do not use for inventory replenishment or deductions.

---

## `EnterpriseApi.Application.Products.Commands.AdjustStockCommand` & `AdjustStockHandler`

### 1. Signature
```csharp
public sealed record AdjustStockCommand(Guid ProductId, int Quantity) : ICommand<Result>;

public sealed class AdjustStockHandler(IProductRepository repository, ITransactionManager transactionManager)
    : ICommandHandler<AdjustStockCommand, Result>
{
    public ValueTask<Result> Handle(AdjustStockCommand request, CancellationToken cancellationToken = default);
}
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `ProductId` | `Guid` | Target product identifier. | Must reference an existing `Product` (`Product.NotFound` otherwise). | None (required) |
| `Quantity` | `int` | Signed stock delta (`> 0` adds stock; `< 0` removes `Math.Abs(Quantity)`). | Cannot be `0` or `int.MinValue` (`Product.InvalidQuantity`); deductions cannot exceed `StockQuantity` (`Product.InsufficientStock`). | None (required) |
| `repository` | `IProductRepository` | Repository port. | Non-null `IProductRepository`. | None (required) |
| `transactionManager` | `ITransactionManager` | Transaction coordinator. | Non-null `ITransactionManager`. | None (required) |
| `request` | `AdjustStockCommand` | Stock adjustment command. | Non-null command record. | None (required) |
| `cancellationToken` | `CancellationToken` | Cooperative cancellation token. | Propagated to repository and transaction calls. | `default` |

### 3. Returns
`ValueTask<Result>` returning `Result.Success()`, `Product.NotFound`, `Product.InvalidQuantity`, or `Product.InsufficientStock`.

### 4. Exceptions & Failure Contracts
- **Expected Failures**: `Product.NotFound`, `Product.InvalidQuantity`, `Product.InsufficientStock`.
- **Guard Exceptions**: None.

### 5. Remarks
Guards `request.Quantity == int.MinValue` with `Product.InvalidQuantity` before invoking `Math.Abs(request.Quantity)`, then routes `Quantity > 0` to `Product.AddStock` and `Quantity <= 0` to `Product.RemoveStock(Math.Abs(Quantity))`.

### 6. Basic Example
```csharp
using System;
using System.Threading.Tasks;
using EnterpriseApi.Application.Products.Commands;
using EricksonLopez.Mediator;
using EricksonLopez.Result;

static async Task<Result> AdjustAsync(ISender sender, Guid productId)
    => await sender.Send(new AdjustStockCommand(productId, -5));
```

### 7. Advanced Example
```csharp
using System;
using System.Threading;
using System.Threading.Tasks;
using EnterpriseApi.Application.Common.Interfaces;
using EnterpriseApi.Application.Products.Commands;
using EricksonLopez.Result;
using EricksonLopez.Transaction;

static async Task<Result> AdjustDirectlyAsync(IProductRepository repo, ITransactionManager tx, Guid id, CancellationToken ct)
{
    var handler = new AdjustStockHandler(repo, tx);
    return await handler.Handle(new AdjustStockCommand(id, 25), ct);
}
```

### 8. Best Practices
- Check `result.Error.Code == "Product.InsufficientStock"` when reporting inventory shortages to callers.

### 9. Performance Profile
Single parameterized read + transactional parameterized update.

### 10. Common Errors
- Passing `Quantity = 0`, which yields `Product.InvalidQuantity` from `Product.RemoveStock(0)`.

### 11. When to Use
For all inventory increment and decrement operations.

### 12. When NOT to Use
Do not use to change price or name (use `UpdateProductCommand`).

---

## `EnterpriseApi.Application.Products.Queries.GetProductByIdQuery` & `GetProductByIdHandler` & `ProductDto`

### 1. Signature
```csharp
public sealed record GetProductByIdQuery(Guid Id) : IQuery<Result<ProductDto>>;

public sealed class GetProductByIdHandler(IProductRepository repository)
    : IQueryHandler<GetProductByIdQuery, Result<ProductDto>>
{
    public ValueTask<Result<ProductDto>> Handle(GetProductByIdQuery request, CancellationToken cancellationToken = default);
}

public sealed record ProductDto(
    Guid Id,
    string Name,
    string Description,
    decimal Price,
    int StockQuantity,
    bool IsActive,
    DateTime CreatedAt);
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `Id` | `Guid` | Identifier of the product to retrieve. | Valid `Guid`; returns `Product.NotFound` if absent. | None (required) |
| `repository` | `IProductRepository` | Read repository port. | Non-null `IProductRepository`. | None (required) |
| `request` | `GetProductByIdQuery` | Query instance. | Non-null query record. | None (required) |
| `cancellationToken` | `CancellationToken` | Cooperative cancellation token. | Propagated to `FindAsync`. | `default` |

### 3. Returns
`ValueTask<Result<ProductDto>>` containing `ProductDto` on hit or `Error.NotFound("Product.NotFound", ...)` on miss.

### 4. Exceptions & Failure Contracts
- **Expected Failures**: `Product.NotFound` (`ErrorType.NotFound`).
- **Guard Exceptions**: None.

### 5. Remarks
Projects `Product` directly to `ProductDto`, keeping domain mutation methods encapsulated away from HTTP serialization.

### 6. Basic Example
```csharp
using System;
using System.Threading.Tasks;
using EnterpriseApi.Application.Products.Queries;
using EricksonLopez.Mediator;
using EricksonLopez.Result;

static async Task<Result<ProductDto>> FetchAsync(ISender sender, Guid id)
    => await sender.Send(new GetProductByIdQuery(id));
```

### 7. Advanced Example
```csharp
using System;
using System.Threading;
using System.Threading.Tasks;
using EnterpriseApi.Application.Common.Interfaces;
using EnterpriseApi.Application.Products.Queries;
using EricksonLopez.Result;

static async Task<Result<ProductDto>> FetchDirectAsync(IProductRepository repo, Guid id, CancellationToken ct)
{
    var handler = new GetProductByIdHandler(repo);
    return await handler.Handle(new GetProductByIdQuery(id), ct);
}
```

### 8. Best Practices
- Include `ProductDto` in your `JsonSerializerContext` for Native AOT HTTP responses.

### 9. Performance Profile
Single indexed primary-key query in `ProductRepository`.

### 10. Common Errors
- Returning `Product` entity directly from endpoints instead of `ProductDto`.

### 11. When to Use
When retrieving a single product by ID (`GET /api/products/{id:guid}`).

### 12. When NOT to Use
Do not use for list/search endpoints (use `GetProductsPagedQuery`).

---

## `EnterpriseApi.Application.Products.Queries.GetProductsPagedQuery` & `GetProductsPagedHandler`

### 1. Signature
```csharp
public sealed record GetProductsPagedQuery(int Page = 1, int PageSize = 20, string? Search = null)
    : IQuery<Result<PagedList<ProductDto>>>;

public sealed class GetProductsPagedHandler(IProductRepository repository)
    : IQueryHandler<GetProductsPagedQuery, Result<PagedList<ProductDto>>>
{
    public ValueTask<Result<PagedList<ProductDto>>> Handle(GetProductsPagedQuery request, CancellationToken cancellationToken = default);
}
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `Page` | `int` | 1-based page number. | Must satisfy `PaginationParameters.Create` positive bounds. | `1` |
| `PageSize` | `int` | Maximum items per page. | Must satisfy `PaginationParameters.Create` page size bounds. | `20` |
| `Search` | `string?` | Optional search filter across name and description. | Treated as unfiltered when `null` or whitespace. | `null` |
| `repository` | `IProductRepository` | Repository port for paged queries. | Non-null `IProductRepository`. | None (required) |

### 3. Returns
`ValueTask<Result<PagedList<ProductDto>>>` wrapping projected DTOs and pagination metadata (`TotalCount`, `TotalPages`, `HasNextPage`, `HasPreviousPage`).

### 4. Exceptions & Failure Contracts
- **Expected Failures**: None under normal inputs.
- **Guard Exceptions**: `PaginationParameters.Create` guards invalid page bounds if outside library limits.

### 5. Remarks
Maps entities via `PagedList<Product>.Map(...)` without copying into intermediate untracked lists.

### 6. Basic Example
```csharp
using System.Threading.Tasks;
using EnterpriseApi.Application.Products.Queries;
using EricksonLopez.Mediator;
using EricksonLopez.Pagination;
using EricksonLopez.Result;

static async Task<Result<PagedList<ProductDto>>> ListAsync(ISender sender)
    => await sender.Send(new GetProductsPagedQuery(Page: 1, PageSize: 10, Search: "Sensor"));
```

### 7. Advanced Example
```csharp
using System.Threading;
using System.Threading.Tasks;
using EnterpriseApi.Application.Common.Interfaces;
using EnterpriseApi.Application.Products.Queries;
using EricksonLopez.Pagination;
using EricksonLopez.Result;

static async Task<Result<PagedList<ProductDto>>> ListDirectAsync(IProductRepository repo, CancellationToken ct)
{
    var handler = new GetProductsPagedHandler(repo);
    return await handler.Handle(new GetProductsPagedQuery(), ct);
}
```

### 8. Best Practices
- Convert `PagedList<ProductDto>` to HTTP responses using `ToPagedResponse(httpContext.Request)`.

### 9. Performance Profile
Two parameterized SQL commands (`COUNT(*)` + `LIMIT/OFFSET` sorted by `created_at DESC`).

### 10. Common Errors
- Passing `pageNumber` query parameter in HTTP calls instead of `page` (`GetProductsPagedQuery.Page`).

### 11. When to Use
For catalog search and paginated browsing (`GET /api/products`).

### 12. When NOT to Use
Do not use for single-record lookups by ID (use `GetProductByIdQuery`).

---

## `EnterpriseApi.Infrastructure.Auth.JwtTokenService`

### 1. Signature
```csharp
public sealed class JwtTokenService(IConfiguration configuration) : IJwtTokenService
{
    public string GenerateAccessToken(Guid userId, string email, IEnumerable<string> roles);
    public string GenerateRefreshToken();
}
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `configuration` | `IConfiguration` | Host configuration supplying JWT signing settings. | Must define non-empty `Jwt:SecretKey`, `Jwt:Issuer`, and `Jwt:Audience` (`ArgumentException` if missing). | None (required) |
| `userId` | `Guid` | User ID claim value (`NameIdentifier`). | Valid `Guid`. | None (required) |
| `email` | `string` | Email claim value (`Email`). | Non-null email string. | None (required) |
| `roles` | `IEnumerable<string>` | Role claims added to the signed JWT. | Non-null sequence of role strings. | None (required) |

### 3. Returns
Signed JWT string (`GenerateAccessToken`) or 64-byte Base64 refresh token (`GenerateRefreshToken`).

### 4. Exceptions & Failure Contracts
- **Expected Failures**: None.
- **Guard Exceptions**: `ArgumentException` when `Jwt:SecretKey` is null or empty; `FormatException` if `Jwt:ExpiresMinutes` is non-numeric.

### 5. Remarks
Uses `RandomNumberGenerator.GetBytes(64)` for CSPRNG refresh tokens and `SecurityAlgorithms.HmacSha256` for access tokens.

### 6. Basic Example
```csharp
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using EnterpriseApi.Infrastructure.Auth;
using Microsoft.Extensions.Configuration;

var cfg = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
{
    ["Jwt:SecretKey"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
    ["Jwt:Issuer"] = "https://ericksonlopez.dev",
    ["Jwt:Audience"] = "https://ericksonlopez.dev/api"
}).Build();

var service = new JwtTokenService(cfg);
string refresh = service.GenerateRefreshToken();
```

### 7. Advanced Example
```csharp
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using EnterpriseApi.Infrastructure.Auth;
using Microsoft.Extensions.Configuration;

var cfg = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
{
    ["Jwt:SecretKey"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
    ["Jwt:Issuer"] = "https://ericksonlopez.dev",
    ["Jwt:Audience"] = "https://ericksonlopez.dev/api",
    ["Jwt:ExpiresMinutes"] = "30"
}).Build();

var service = new JwtTokenService(cfg);
string jwt = service.GenerateAccessToken(Guid.NewGuid(), "admin@ericksonlopez.dev", ["Admin", "CatalogManager"]);
```

### 8. Best Practices
- Generate or inject signing keys from secret managers / environment variables; never commit real keys.

### 9. Performance Profile
Per-call HMAC-SHA256 signing and JWT string encoding.

### 10. Common Errors
- Providing a `Jwt:SecretKey` shorter than 16 bytes for HMAC-SHA256 (`ArgumentOutOfRangeException` in `IdentityModel`).

### 11. When to Use
In authentication endpoints or token issuance services implementing `IJwtTokenService`.

### 12. When NOT to Use
Do not use in `EnterpriseApi.Domain` or `EnterpriseApi.Application` directly (depend on `IJwtTokenService`).

---

## `EnterpriseApi.Infrastructure.Persistence.Repositories.ProductRepository`

### 1. Signature
```csharp
public sealed class ProductRepository(
    NpgsqlConnection connection,
    ITransactionManager? transactionManager = null) : IProductRepository
{
    public Task<Product?> FindAsync(Guid id, CancellationToken ct = default);
    public Task<IReadOnlyList<Product>> FindManyByIdsAsync(IReadOnlyList<Guid> ids, CancellationToken ct = default);
    public Task<PagedList<Product>> GetPagedAsync(PaginationParameters pagination, string? search = null, CancellationToken ct = default);
    public Task AddAsync(Product product, CancellationToken ct = default);
    public Task<int> AddBatchAsync(IReadOnlyList<Product> products, CancellationToken ct = default);
    public Task UpdateAsync(Product product, CancellationToken ct = default);
    public Task<bool> ExistsAsync(Guid id, CancellationToken ct = default);
}
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `connection` | `NpgsqlConnection` | Fallback request-scoped PostgreSQL connection when no ambient transaction is active. | Non-null scoped `NpgsqlConnection`. | None (required) |
| `transactionManager` | `ITransactionManager?` | Optional transaction manager whose active `CurrentContext` enlists Dapper commands. | When `null` or inactive, commands execute against `connection`. | `null` |
| `id`, `ids`, `pagination`, `search`, `product`, `products`, `ct` | See `IProductRepository` | Method arguments for single-row and `UNNEST` batch Dapper commands. | Parameterized `CommandDefinition` queries; soft-deleted rows (`deleted_at IS NOT NULL`) excluded on reads. | `search = null`, `ct = default` |

### 3. Returns
Asynchronous `Task` / `Task<T>` matching `IProductRepository`.

### 4. Exceptions & Failure Contracts
- **Expected Failures**: `FindAsync` returns `null` when row is missing or soft-deleted (`deleted_at IS NOT NULL`).
- **Guard Exceptions**: `NpgsqlException` on database connectivity or constraint failures.

### 5. Remarks
Enlists Dapper `CommandDefinition`s in `transactionManager?.CurrentContext` (`Connection` and `Transaction`) whenever an active ambient transaction scope exists, and uses typed `ProductRow` internal record + `Product.Reconstitute` to avoid dynamic Dapper mapping and preserve trim safety.

### 6. Basic Example
```csharp
using System;
using System.Threading;
using System.Threading.Tasks;
using EnterpriseApi.Application.Common.Interfaces;
using EnterpriseApi.Infrastructure.Persistence.Repositories;
using Npgsql;

static async Task<bool> CheckExistsAsync(string connString, Guid id, CancellationToken ct)
{
    await using var conn = new NpgsqlConnection(connString);
    IProductRepository repo = new ProductRepository(conn);
    return await repo.ExistsAsync(id, ct);
}
```

### 7. Advanced Example
```csharp
using System.Threading;
using System.Threading.Tasks;
using EnterpriseApi.Domain.Products;
using EnterpriseApi.Infrastructure.Persistence.Repositories;
using EricksonLopez.Pagination;
using EricksonLopez.Pagination.Abstractions;
using Npgsql;

static async Task<PagedList<Product>> QueryPageAsync(NpgsqlConnection conn, string? filter, CancellationToken ct)
{
    var repo = new ProductRepository(conn);
    return await repo.GetPagedAsync(PaginationParameters.Create(1, 20), filter, ct);
}
```

### 8. Best Practices
- Register `ProductRepository` and `NpgsqlConnection` as `Scoped` via `AddInfrastructure`.

### 9. Performance Profile
Two parameterized SQL commands on `GetPagedAsync`; single parameterized command on `FindAsync`, `FindManyByIdsAsync` (`UNNEST(...) WITH ORDINALITY`), `AddAsync`, `AddBatchAsync` (`UNNEST`), `UpdateAsync`, and `ExistsAsync`.

### 10. Common Errors
- Sharing a single `NpgsqlConnection` across concurrent threads.

### 11. When to Use
As the production PostgreSQL implementation of `IProductRepository`.

### 12. When NOT to Use
Do not use in unit tests or offline showcases without PostgreSQL; substitute `IProductRepository` with an in-memory implementation.

---

## `EnterpriseApi.Api.Endpoints.Products.ProductEndpoints` & Request DTOs

### 1. Signature
```csharp
public sealed record AdjustStockRequest(int Quantity);
public sealed record GetProductsByIdsRequest(IReadOnlyList<Guid> Ids);
public sealed record UpdateProductRequest(string Name, string Description, decimal Price);

public static class ProductEndpoints
{
    public static IEndpointRouteBuilder MapProductEndpoints(this IEndpointRouteBuilder app);
}
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `app` | `IEndpointRouteBuilder` | Endpoint route builder (`WebApplication`). | Must not be `null`. | None (required) |
| `Ids` | `IReadOnlyList<Guid>` | Ordered batch of product identifiers for `POST /api/products/batch/query`. | Non-null, `1 <= Ids.Count <= 1,000` (`GetProductsByIdsValidator`). | None (required) |
| `Quantity` | `int` | Signed stock delta for `POST /api/products/{id:guid}/stock`. | Non-zero and not `int.MinValue` (`Product.InvalidQuantity`). | None (required) |
| `Name` / `Description` / `Price` | `string`, `string`, `decimal` | Body payload for `PUT /api/products/{id:guid}`. | `Name` non-empty & `<= 200`; `Price > 0`. | None (required) |

### 3. Returns
`IEndpointRouteBuilder` for fluent chaining after mapping `/api/products` routes (`GetProducts`, `GetProductById`, `CreateProduct`, `CreateProductsBatch`, `GetProductsByIds`, `UpdateProduct`, `AdjustStock`).

### 4. Exceptions & Failure Contracts
- **Expected Failures**: `ErrorType.NotFound` -> 404, `ErrorType.Validation` -> 400 `ValidationProblem`, `ErrorType.Conflict` -> 409, other -> 500 `Problem`.
- **Guard Exceptions**: None during route registration when `app` is non-null.

### 5. Remarks
Requires authorization on `CreateProduct`, `CreateProductsBatch`, `UpdateProduct`, and `AdjustStock`, while `GetProducts`, `GetProductById`, and `GetProductsByIds` allow anonymous access.

### 6. Basic Example
```csharp
using EnterpriseApi.Api.Endpoints.Products;
using Microsoft.AspNetCore.Builder;

var builder = WebApplication.CreateBuilder();
var app = builder.Build();
app.MapProductEndpoints();
```

### 7. Advanced Example
```csharp
using EnterpriseApi.Api.Endpoints.Products;
using EnterpriseApi.Api.Extensions;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

var builder = WebApplication.CreateBuilder();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddAuth(builder.Configuration);
var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.MapProductEndpoints();
```

### 8. Best Practices
- Call `UseAuthentication()` and `UseAuthorization()` before `MapProductEndpoints()`.

### 9. Performance Profile
Static route registration at startup with zero assembly scanning.

### 10. Common Errors
- Mapping `ProductEndpoints` without registering `ISender` via `AddApplication()`.

### 11. When to Use
At the ASP.NET Core composition root (`Program.cs`) to expose the product catalog HTTP API.

### 12. When NOT to Use
Do not reference `ProductEndpoints` from `Domain` or `Application` layers.

---

## `EnterpriseApi.Api.Extensions.ServiceCollectionExtensions`

### 1. Signature
```csharp
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApplication(this IServiceCollection services);
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration);
    public static IServiceCollection AddAuth(this IServiceCollection services, IConfiguration configuration);
    public static IServiceCollection AddOpenTelemetryObservability(this IServiceCollection services);
    public static IHostApplicationBuilder AddSerilog(this IHostApplicationBuilder builder);
}
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `services` | `IServiceCollection` | Target DI container. | Must not be `null`. | None (required) |
| `configuration` | `IConfiguration` | Host configuration supplying `ConnectionStrings:DefaultConnection` and `Jwt:*` sections. | `Jwt:SecretKey` required when calling `AddAuth`. | None (required) |
| `builder` | `IHostApplicationBuilder` | Host builder for Serilog integration. | Must not be `null`. | None (required) |

### 3. Returns
`IServiceCollection` or `IHostApplicationBuilder` for fluent chaining.

### 4. Exceptions & Failure Contracts
- **Expected Failures**: None.
- **Guard Exceptions**: `NullReferenceException` / `ArgumentNullException` if `Jwt:SecretKey` is missing when calling `AddAuth`.

### 5. Remarks
Centralizes all Clean Architecture DI wiring, JWT Bearer security, and OpenTelemetry/Serilog setup.

### 6. Basic Example
```csharp
using EnterpriseApi.Api.Extensions;
using Microsoft.AspNetCore.Builder;

var builder = WebApplication.CreateBuilder();
builder.AddSerilog();
builder.Services.AddApplication();
```

### 7. Advanced Example
```csharp
using EnterpriseApi.Api.Extensions;
using Microsoft.AspNetCore.Builder;

var builder = WebApplication.CreateBuilder();
builder.AddSerilog();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddAuth(builder.Configuration);
builder.Services.AddOpenTelemetryObservability();
```

### 8. Best Practices
- Call `AddApplication()` before `AddInfrastructure()` or endpoint mapping.

### 9. Performance Profile
Startup-only DI registration; zero runtime overhead per request beyond registered scoped services.

### 10. Common Errors
- Omitting `Jwt:SecretKey` before invoking `AddAuth(configuration)`.

### 11. When to Use
When configuring the `EnterpriseApi.Api` host or integration test hosts.

### 12. When NOT to Use
Do not invoke `AddInfrastructure` in unit tests that swap `IProductRepository` with fakes unless overriding the registration afterward.

---

## `EnterpriseApi.Api.Middleware.RequestContextMiddleware`

### 1. Signature
```csharp
public sealed class RequestContextMiddleware(RequestDelegate next)
{
    public Task InvokeAsync(HttpContext context);
}
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `next` | `RequestDelegate` | Downstream ASP.NET Core middleware delegate. | Non-null `RequestDelegate`. | None (required) |
| `context` | `HttpContext` | Active HTTP request context. | Non-null `HttpContext`; binds/emits `X-Correlation-Id`. | None (required) |

### 3. Returns
`Task` representing completion of the downstream pipeline.

### 4. Exceptions & Failure Contracts
- **Expected Failures**: None.
- **Guard Exceptions**: Propagates downstream exceptions to `UseExceptionHandler()`.

### 5. Remarks
Extracts `X-Correlation-Id` from request headers, falling back to `Activity.Current?.Id ?? Guid.NewGuid().ToString()`, writes `X-Correlation-Id` to response headers, and assigns `context.TraceIdentifier`.

### 6. Basic Example
```csharp
using EnterpriseApi.Api.Middleware;
using Microsoft.AspNetCore.Builder;

static void Configure(WebApplication app)
{
    app.UseMiddleware<RequestContextMiddleware>();
}
```

### 7. Advanced Example
```csharp
using System.IO;
using System.Threading.Tasks;
using EnterpriseApi.Api.Middleware;
using Microsoft.AspNetCore.Http;

var middleware = new RequestContextMiddleware(_ => Task.CompletedTask);
var ctx = new DefaultHttpContext();
ctx.Response.Body = new MemoryStream();
await middleware.InvokeAsync(ctx);
```

### 8. Best Practices
- Register after `UseExceptionHandler()` and before endpoint mapping.

### 9. Performance Profile
O(1) header lookup and string assignment per HTTP request.

### 10. Common Errors
- Registering after `MapProductEndpoints()`, which prevents correlation IDs from appearing on endpoint responses.

### 11. When to Use
On all HTTP pipelines requiring correlation ID propagation and log correlation.

### 12. When NOT to Use
Not needed for non-HTTP background workers.

---

## `EricksonLopez.Hosting.Aspire.EcosystemServiceDefaultsExtensions`

### 1. Signature
```csharp
public static class EcosystemServiceDefaultsExtensions
{
    public static IHostApplicationBuilder AddEcosystemServiceDefaults(this IHostApplicationBuilder builder);
    public static IHostApplicationBuilder ConfigureOpenTelemetry(this IHostApplicationBuilder builder);
    public static IHostApplicationBuilder AddDefaultHealthChecks(this IHostApplicationBuilder builder);
    public static IEndpointRouteBuilder MapDefaultEndpoints(this IEndpointRouteBuilder app);
}
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `builder` | `IHostApplicationBuilder` | Host builder receiving OpenTelemetry and `"self"` health checks. | Must not be `null` (`ArgumentNullException`). | None (required) |
| `app` | `IEndpointRouteBuilder` | Endpoint route builder receiving `/health` and `/alive` endpoints. | Must not be `null` (`ArgumentNullException`). | None (required) |

### 3. Returns
`IHostApplicationBuilder` or `IEndpointRouteBuilder` for fluent chaining.

### 4. Exceptions & Failure Contracts
- **Expected Failures**: None.
- **Guard Exceptions**: `ArgumentNullException` when `builder` or `app` is `null`.

### 5. Remarks
`AddEcosystemServiceDefaults` composes `ConfigureOpenTelemetry()` (logging, metrics, tracing for `EricksonLopez.Outbox`, `Messaging`, `Events`, `Mediator`, `SqlBuilder`, `Processes`) and `AddDefaultHealthChecks()` (`"self"` tagged `"live"`). `MapDefaultEndpoints` maps non-cached `/health` and `/alive`.

### 6. Basic Example
```csharp
using EricksonLopez.Hosting.Aspire;
using Microsoft.AspNetCore.Builder;

var builder = WebApplication.CreateBuilder();
builder.AddEcosystemServiceDefaults();
var app = builder.Build();
app.MapDefaultEndpoints();
```

### 7. Advanced Example
```csharp
using EricksonLopez.Hosting.Aspire;
using Microsoft.AspNetCore.Builder;

var builder = WebApplication.CreateBuilder();
builder.ConfigureOpenTelemetry();
builder.AddDefaultHealthChecks();
var app = builder.Build();
app.MapDefaultEndpoints();
```

### 8. Best Practices
- Call either `AddEcosystemServiceDefaults()` OR the individual `ConfigureOpenTelemetry()` + `AddDefaultHealthChecks()` methods — never both on the same builder.

### 9. Performance Profile
Trim-compatible (`IsAotCompatible=true`, `IsTrimmable=true`); startup-only registration plus lightweight health check callbacks.

### 10. Common Errors
- Calling both `AddEcosystemServiceDefaults()` and `AddDefaultHealthChecks()` on the same `builder`, registering duplicate `"self"` health check names.

### 11. When to Use
In any .NET 10 Aspire or Kubernetes host running `EricksonLopez.*` ecosystem services.

### 12. When NOT to Use
Do not use in pure domain or application class libraries.

---

## `EnterpriseApi.Application.Products.Commands.CreateProductsBatchCommand` & `CreateProductsBatchHandler`

### 1. Signature
```csharp
public sealed record CreateProductBatchItem(string Name, string Description, decimal Price, int InitialStock);
public sealed record CreateProductsBatchCommand(IReadOnlyList<CreateProductBatchItem> Items) : ICommand<Result<IReadOnlyList<Guid>>>;
public sealed class CreateProductsBatchValidator : AbstractValidator<CreateProductsBatchCommand>;
public sealed class CreateProductsBatchHandler(IProductRepository repository, ITransactionManager transactionManager)
    : ICommandHandler<CreateProductsBatchCommand, Result<IReadOnlyList<Guid>>>;
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `Items` | `IReadOnlyList<CreateProductBatchItem>` | Bounded batch of product creation specifications. | Non-null; `1 <= Items.Count <= 1,000` (`Product.BatchEmpty`, `Product.BatchLimitExceeded`), every item non-null and valid per `Product.Create`. | None (required) |

### 3. Returns
`ValueTask<Result<IReadOnlyList<Guid>>>` containing the created product identifiers in input order on commit, or a validation `Error` (`Product.BatchEmpty`, `Product.BatchLimitExceeded`, `Product.InvalidBatchItem`, or `Product.*` invariant errors).

### 4. Exceptions & Failure Contracts
- **Expected Failures**: Returned as `Result<IReadOnlyList<Guid>>` failure without opening a database transaction.
- **Guard Exceptions**: `ArgumentNullException` when `request` is `null`.

### 5. Remarks
Validates every item via `Product.Create(...)` prior to `ITransactionManager.BeginAsync(...)` and persists all rows in a single PostgreSQL `UNNEST` statement via `IProductRepository.AddBatchAsync`.

### 6. Basic Example
```csharp
using EnterpriseApi.Application.Products.Commands;

var cmd = new CreateProductsBatchCommand([
    new CreateProductBatchItem("Sensor A", "Telemetry node A", 99.95m, 10)
]);
```

### 7. Advanced Example
```csharp
using System;
using System.Collections.Generic;
using EnterpriseApi.Application.Products.Commands;
using EricksonLopez.Mediator;
using EricksonLopez.Result;

Result<IReadOnlyList<Guid>> res = await sender.Send(
    new CreateProductsBatchCommand([
        new CreateProductBatchItem("Sensor A", "Node A", 99.95m, 10),
        new CreateProductBatchItem("Sensor B", "Node B", 149.95m, 20)
    ]),
    ct);
```

### 8. Best Practices
- Partition ingestion workloads exceeding `CreateProductsBatchValidator.MaxBatchSize` (`1,000`) into bounded chunks.

### 9. Performance Profile
Single database round-trip (`INSERT INTO products ... SELECT ... FROM UNNEST(...)`) with pre-sized columnar arrays.

### 10. Common Errors
- Submitting an empty list or `> 1,000` items returns HTTP `400 ValidationProblemDetails`.

### 11. When to Use
High-throughput catalog ingestion and multi-item seeding (`POST /api/products/batch`).

### 12. When NOT to Use
For single-item interactive creation where `201 CreatedAtRoute` (`GetProductById`) location headers are desired (`CreateProductCommand`).

---

## `EnterpriseApi.Application.Products.Queries.GetProductsByIdsQuery`, `GetProductsByIdsValidator` & `GetProductsByIdsHandler`

### 1. Signature
```csharp
public sealed record GetProductsByIdsQuery(IReadOnlyList<Guid> Ids) : IQuery<Result<IReadOnlyList<ProductDto>>>;
public sealed class GetProductsByIdsValidator : AbstractValidator<GetProductsByIdsQuery>;
public sealed class GetProductsByIdsHandler(IProductRepository repository)
    : IQueryHandler<GetProductsByIdsQuery, Result<IReadOnlyList<ProductDto>>>;
public sealed record GetProductsByIdsRequest(IReadOnlyList<Guid> Ids);
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `Ids` | `IReadOnlyList<Guid>` | Bounded ordered list of product identifiers to retrieve. | Non-null; `1 <= Ids.Count <= 1,000` (`Product.BatchEmpty`, `Product.BatchLimitExceeded`). | None (required) |

### 3. Returns
`ValueTask<Result<IReadOnlyList<ProductDto>>>` ordered by the first appearance of each matching active product ID in `Ids`.

### 4. Exceptions & Failure Contracts
- **Expected Failures**: `Product.BatchEmpty` or `Product.BatchLimitExceeded` (`ErrorType.Validation`).
- **Guard Exceptions**: `ArgumentNullException` when `request` is `null`.

### 5. Remarks
`ProductRepository.FindManyByIdsAsync` deduplicates input identifiers and joins `UNNEST(@Ids) WITH ORDINALITY AS u(id, ord)` excluding soft-deleted rows (`deleted_at IS NULL`) and sorting by `u.ord`.

### 6. Basic Example
```csharp
using System;
using EnterpriseApi.Application.Products.Queries;

var query = new GetProductsByIdsQuery([Guid.NewGuid()]);
```

### 7. Advanced Example
```csharp
using System;
using System.Collections.Generic;
using EnterpriseApi.Application.Products.Queries;
using EricksonLopez.Mediator;
using EricksonLopez.Result;

Result<IReadOnlyList<ProductDto>> res = await sender.Send(
    new GetProductsByIdsQuery([idSecond, idFirst]),
    ct);
```

### 8. Best Practices
- Use `POST /api/products/batch/query` (`GetProductsByIdsRequest`) instead of issuing $N$ parallel `GET /api/products/{id}` requests.

### 9. Performance Profile
Single database round-trip (`INNER JOIN UNNEST(@Ids) WITH ORDINALITY`) with B-Tree primary-key index lookups.

### 10. Common Errors
- Passing an empty `Ids` array returns `Product.BatchEmpty` (`400 Bad Request`); missing/deleted IDs within a non-empty batch are omitted without failing the batch.

### 11. When to Use
Batch hydration of shopping carts, order line references, or multi-ID catalog projections.

### 12. When NOT to Use
For sequential catalog browsing or text search; use `GetProductsPagedQuery` (`GET /api/products`) instead.
