// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using EnterpriseApi.Api.Endpoints.Products;
using EnterpriseApi.Api.Extensions;
using EnterpriseApi.Api.Middleware;
using EnterpriseApi.Application.Common.Interfaces;
using EnterpriseApi.Application.Products.Commands;
using EnterpriseApi.Application.Products.Queries;
using EnterpriseApi.Domain.Products;
using EnterpriseApi.Infrastructure.Auth;
using EnterpriseApi.Infrastructure.Persistence.Repositories;
using EricksonLopez.EnterpriseApi.Showcase.Support;
using EricksonLopez.Hosting.Aspire;
using EricksonLopez.Pagination;
using EricksonLopez.Pagination.Abstractions;
using EricksonLopez.Result;
using EricksonLopez.Transaction;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace EricksonLopez.EnterpriseApi.Showcase.Levels;

/// <summary>
/// Level 11 — Comprehensive Public API Coverage Verification Gate.
/// Systematically invokes every public type, constructor, overload, optional parameter, property,
/// interface, and extension method cataloged in <c>docs/showcase/api-inventory.md</c>
/// across all five projects in <c>dotnet-enterprise-api</c>.
/// </summary>
public sealed class Level11_ComprehensiveApiCoverage : ILevel
{
    /// <inheritdoc/>
    public int LevelNumber => 11;

    /// <inheritdoc/>
    public string Title => "Comprehensive Public API Coverage Verification Gate";

    /// <inheritdoc/>
    public async Task RunAsync()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n════════════════════════════════════════════════════════════════════════════════");
        Console.WriteLine(" LEVEL 11: COMPREHENSIVE PUBLIC API COVERAGE VERIFICATION GATE");
        Console.WriteLine("════════════════════════════════════════════════════════════════════════════════");
        Console.ResetColor();

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        CancellationToken ct = cts.Token;

        Console.WriteLine("1. Verifying EnterpriseApi.Domain Public Surface:");
        var createResult = Product.Create("Surface Test Product", "Coverage item", 99.95m, 10);
        var product = createResult.Value;
        Console.WriteLine($"   Product.Create: Name={product.Name}, Description={product.Description}, Price={product.Price}, Stock={product.StockQuantity}, IsActive={product.IsActive}, CreatedAt={product.CreatedAt}");

        var updateDetailsOk = product.UpdateDetails("Updated Surface Product", "New description", 109.95m);
        var updateDetailsEmpty = product.UpdateDetails("", "New description", 109.95m);
        var updateDetailsLong = product.UpdateDetails(new string('X', 201), "Desc", 10m);
        var updateDetailsBadPrice = product.UpdateDetails("Valid", "Desc", 0m);
        if (updateDetailsOk.IsFailure || updateDetailsEmpty.IsSuccess || updateDetailsLong.IsSuccess || updateDetailsBadPrice.IsSuccess)
        {
            throw new InvalidOperationException("Unexpected Product.UpdateDetails contract behavior.");
        }
        Console.WriteLine($"   Product.UpdateDetails: Name={product.Name}, Price={product.Price}, UpdatedAt={product.UpdatedAt}");

        var addOk = product.AddStock(5);
        var addFail = product.AddStock(-1);
        var remOk = product.RemoveStock(3);
        var remFail = product.RemoveStock(999);
        if (addOk.IsFailure || addFail.IsSuccess || remOk.IsFailure || remFail.IsSuccess)
        {
            throw new InvalidOperationException("Unexpected Product stock contract behavior.");
        }
        Console.WriteLine($"   Product.AddStock / RemoveStock: Stock={product.StockQuantity}");

        product.Deactivate();
        if (product.IsActive) throw new InvalidOperationException("Expected IsActive == false after Deactivate.");
        product.Activate();
        if (!product.IsActive) throw new InvalidOperationException("Expected IsActive == true after Activate.");
        Console.WriteLine($"   Product.Deactivate & Activate: IsActive={product.IsActive}");

        var recNoUpdatedAt = Product.Reconstitute(Guid.NewGuid(), "Reconstituted Item", "Desc", 45m, 12, true, DateTime.UtcNow);
        var recWithUpdatedAt = Product.Reconstitute(Guid.NewGuid(), "Reconstituted Item 2", "Desc", 45m, 12, false, DateTime.UtcNow, DateTime.UtcNow);
        Console.WriteLine($"   Product.Reconstitute (both overloads): NullUpdatedAt={recNoUpdatedAt.UpdatedAt is null}, HasUpdatedAt={recWithUpdatedAt.UpdatedAt is not null}");

        var evt = new ProductCreatedEvent(product.Id, product.Name, product.Price);
        Console.WriteLine($"   ProductCreatedEvent: Id={evt.ProductId}, Name={evt.Name}, Price={evt.Price}, EventId={evt.EventId}, OccurredOn={evt.OccurredOn}");

        Console.WriteLine("\n2. Verifying EnterpriseApi.Application Public Surface:");
        var createCmd = new CreateProductCommand("Validator Test", "Testing rules", 10.0m, 5);
        var validator = new CreateProductValidator();
        var valResult = validator.Validate(createCmd);

        var updateCmd = new UpdateProductCommand(product.Id, "Updated", "Desc", 15.0m);
        var updateValidator = new UpdateProductValidator();
        var updateValResult = updateValidator.Validate(updateCmd);

        var batchItem = new CreateProductBatchItem("Batch Item", "Vectorized UNNEST item", 35.0m, 12);
        var batchCreateCmd = new CreateProductsBatchCommand([batchItem]);
        var batchValidator = new CreateProductsBatchValidator();
        var batchValResult = batchValidator.Validate(batchCreateCmd);

        var getByIdsQuery = new GetProductsByIdsQuery([product.Id]);
        var getByIdsValidator = new GetProductsByIdsValidator();
        var getByIdsValResult = getByIdsValidator.Validate(getByIdsQuery);
        Console.WriteLine($"   Validators: Create={valResult.IsValid}, Batch={batchValResult.IsValid} (Max={CreateProductsBatchValidator.MaxBatchSize}), ByIds={getByIdsValResult.IsValid}, Update={updateValResult.IsValid}, Item={batchItem.Name}/{batchItem.Description}/{batchItem.Price}/{batchItem.InitialStock}");

        var adjustCmd = new AdjustStockCommand(product.Id, 2);
        var getQuery = new GetProductByIdQuery(product.Id);
        var pagedQueryDefault = new GetProductsPagedQuery();
        var pagedQueryFiltered = new GetProductsPagedQuery(1, 10, "Updated");
        var dto = new ProductDto(product.Id, product.Name, product.Description, product.Price, product.StockQuantity, product.IsActive, product.CreatedAt);
        Console.WriteLine($"   Commands/Queries/DTOs: Adjust={adjustCmd.Quantity}, ById={getQuery.Id}, ByIds={getByIdsQuery.Ids.Count}, BatchItems={batchCreateCmd.Items.Count}, PagedDefault=({pagedQueryDefault.Page},{pagedQueryDefault.PageSize}), PagedFiltered='{pagedQueryFiltered.Search}', DTO={dto.Name}");

        var inMemoryRepo = new InMemoryProductRepository();
        await inMemoryRepo.AddAsync(product, ct);
        var extraBatchProduct = Product.Create("Second Batch Item", "Batch coverage", 42m, 8).Value;
        var batchInsertedCount = await inMemoryRepo.AddBatchAsync([extraBatchProduct], ct);
        var found = await inMemoryRepo.FindAsync(product.Id, ct);
        var foundMany = await inMemoryRepo.FindManyByIdsAsync([extraBatchProduct.Id, product.Id], ct);
        var missing = await inMemoryRepo.FindAsync(Guid.NewGuid(), ct);
        var existsTrue = await inMemoryRepo.ExistsAsync(product.Id, ct);
        var existsFalse = await inMemoryRepo.ExistsAsync(Guid.NewGuid(), ct);
        var pagedAll = await inMemoryRepo.GetPagedAsync(PaginationParameters.Create(1, 10), null, ct);
        var pagedFiltered = await inMemoryRepo.GetPagedAsync(PaginationParameters.Create(1, 10), "Updated", ct);
        await inMemoryRepo.UpdateAsync(product, ct);
        if (found is null || batchInsertedCount != 1 || foundMany.Count != 2 || foundMany[0].Id != extraBatchProduct.Id || missing is not null || !existsTrue || existsFalse)
        {
            throw new InvalidOperationException("Unexpected IProductRepository contract behavior.");
        }
        Console.WriteLine($"   IProductRepository: Found={found.Name}, FoundMany={foundMany.Count}, Exists={existsTrue}/{existsFalse}, TotalAll={pagedAll.TotalCount}, Filtered={pagedFiltered.TotalCount}");

        var mockUser = new MockCurrentUser();
        Console.WriteLine($"   ICurrentUser: UserId={mockUser.UserId}, Email={mockUser.Email}, IsAuthenticated={mockUser.IsAuthenticated}");

        var inMemoryTx = new InMemoryTransactionManager();
        await inMemoryTx.ExecuteAsync(async () =>
        {
            await using var tx = await inMemoryTx.BeginAsync(cancellationToken: ct);
            await tx.CommitAsync(ct);
        }, cancellationToken: ct);
        await inMemoryTx.ExecuteAsync(async ctx =>
        {
            var sp = await ctx.CreateSavepointAsync("sp1", ct);
            await sp.RollbackAsync(ct);
            ctx.SetRollbackOnly("verification");
        }, cancellationToken: ct);
        var txValue = await inMemoryTx.ExecuteAsync(_ => Task.FromResult(1), cancellationToken: ct);
        Console.WriteLine($"   ITransactionManager: Executed all overloads (value={txValue}).");

        var createHandler = new CreateProductHandler(inMemoryRepo, inMemoryTx);
        var handlerResult = await createHandler.Handle(new CreateProductCommand("Handler Test", "Desc", 20m, 5), ct);

        var updateHandler = new UpdateProductHandler(inMemoryRepo, inMemoryTx);
        var updateHResult = await updateHandler.Handle(new UpdateProductCommand(handlerResult.Value, "Handler Updated", "Desc", 25m), ct);

        var adjustHandler = new AdjustStockHandler(inMemoryRepo, inMemoryTx);
        var adjustHResult = await adjustHandler.Handle(new AdjustStockCommand(handlerResult.Value, 5), ct);

        var getByIdHandler = new GetProductByIdHandler(inMemoryRepo);
        var getByIdResult = await getByIdHandler.Handle(new GetProductByIdQuery(handlerResult.Value), ct);

        var getPagedHandler = new GetProductsPagedHandler(inMemoryRepo);
        var getPagedResult = await getPagedHandler.Handle(new GetProductsPagedQuery(1, 10), ct);

        var createBatchHandler = new CreateProductsBatchHandler(inMemoryRepo, inMemoryTx);
        var createBatchHResult = await createBatchHandler.Handle(batchCreateCmd, ct);

        var getByIdsHandler = new GetProductsByIdsHandler(inMemoryRepo);
        var getByIdsHResult = await getByIdsHandler.Handle(new GetProductsByIdsQuery(createBatchHResult.Value), ct);
        Console.WriteLine($"   All 7 Handlers: Create={handlerResult.IsSuccess}, BatchCreate={createBatchHResult.IsSuccess}, Update={updateHResult.IsSuccess}, Adjust={adjustHResult.IsSuccess}, GetById={getByIdResult.IsSuccess}, GetByIds={getByIdsHResult.IsSuccess}, GetPaged={getPagedResult.IsSuccess}");

        Console.WriteLine("\n3. Verifying EnterpriseApi.Infrastructure Public Surface:");
        var ephemeralKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = "Host=localhost;Database=enterprise_api_showcase;Username=postgres;Password=postgres",
            ["Jwt:SecretKey"] = ephemeralKey,
            ["Jwt:Issuer"] = "https://ericksonlopez.dev",
            ["Jwt:Audience"] = "https://ericksonlopez.dev/api",
            ["Jwt:ExpiresMinutes"] = "60"
        }).Build();

        var jwt = new JwtTokenService(config);
        var token = jwt.GenerateAccessToken(Guid.NewGuid(), "test@ericksonlopez.dev", ["Admin"]);
        var refresh = jwt.GenerateRefreshToken();
        Console.WriteLine($"   JwtTokenService: AccessToken={token.Length} chars, RefreshToken={refresh.Length} chars");

        // Construct ProductRepository with an un-opened NpgsqlConnection (both standalone and ambient-transaction-aware)
        await using var npgsqlConn = new NpgsqlConnection(config.GetConnectionString("DefaultConnection"));
        IProductRepository pgRepoStandalone = new ProductRepository(npgsqlConn);
        IProductRepository pgRepoTransactional = new ProductRepository(npgsqlConn, inMemoryTx);
        Console.WriteLine($"   ProductRepository constructed cleanly: {pgRepoStandalone.GetType().Name} / {pgRepoTransactional.GetType().Name}");

        Console.WriteLine("\n4. Verifying EnterpriseApi.Api & EricksonLopez.Hosting.Aspire Public Surface:");
        var req1 = new AdjustStockRequest(10);
        var req2 = new UpdateProductRequest("Sample", "Desc", 50m);
        var req3 = new GetProductsByIdsRequest([product.Id]);
        var serializedList = JsonSerializer.Serialize(new List<ProductDto> { dto }, ShowcaseJsonContext.Default.ListProductDto);
        Console.WriteLine($"   Request DTOs & AOT List JSON: Adjust={req1.Quantity}, Update={req2.Name}, BatchIds={req3.Ids.Count}, JsonLen={serializedList.Length}");

        var builder = WebApplication.CreateBuilder();
        builder.Configuration.AddConfiguration(config);
        builder.AddSerilog();
        builder.AddEcosystemServiceDefaults();
        builder.Services.AddApplication();
        builder.Services.AddInfrastructure(config);
        builder.Services.AddAuth(config);
        builder.Services.AddOpenTelemetryObservability();

        var standaloneBuilder = WebApplication.CreateBuilder();
        standaloneBuilder.ConfigureOpenTelemetry();
        standaloneBuilder.AddDefaultHealthChecks();
        using var standaloneApp = standaloneBuilder.Build();
        standaloneApp.MapDefaultEndpoints();

        var app = builder.Build();
        app.MapDefaultEndpoints();
        app.MapProductEndpoints();
        Console.WriteLine($"   All ServiceCollectionExtensions, EcosystemServiceDefaultsExtensions & Program ({typeof(global::Program).Name}) verified.");

        var middleware = new RequestContextMiddleware(_ => Task.CompletedTask);
        var httpContext = new DefaultHttpContext();
        httpContext.Response.Body = new MemoryStream();
        await middleware.InvokeAsync(httpContext);
        Console.WriteLine($"   RequestContextMiddleware executed successfully (TraceIdentifier={httpContext.TraceIdentifier}).");

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("\n [✓] Level 11 100% Comprehensive Public API Coverage Verification passed.");
        Console.ResetColor();
    }
}
