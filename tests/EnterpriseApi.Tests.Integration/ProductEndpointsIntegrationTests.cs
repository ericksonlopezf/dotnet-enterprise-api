// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Threading.Tasks;
using AwesomeAssertions;
using EnterpriseApi.Api.Endpoints.Products;
using EnterpriseApi.Application.Common.Interfaces;
using EnterpriseApi.Application.Products.Commands;
using EnterpriseApi.Application.Products.Queries;
using EnterpriseApi.Domain.Products;
using EricksonLopez.Pagination.AspNetCore;
using EricksonLopez.Transaction;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace EnterpriseApi.Tests.Integration;

public sealed class ProductEndpointsIntegrationTests(PostgreSqlApiFixture fixture)
    : IClassFixture<PostgreSqlApiFixture>
{
    private HttpClient CreateAuthenticatedClient()
    {
        var client = fixture.Factory.CreateClient();
        using var scope = fixture.Factory.Services.CreateScope();
        var jwtService = scope.ServiceProvider.GetRequiredService<IJwtTokenService>();
        var token = jwtService.GenerateAccessToken(Guid.NewGuid(), "tester@ericksonlopez.dev", ["Admin"]);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    [Fact]
    public async Task GetHealth_WhenDatabaseReady_ReturnsHealthy()
    {
        using var client = fixture.Factory.CreateClient();

        var response = await client.GetAsync("/health");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task CreateProduct_WithoutAuthorization_ReturnsUnauthorized()
    {
        using var client = fixture.Factory.CreateClient();
        var command = new CreateProductCommand("Unauth Widget", "Should fail auth", 19.99m, 10);

        var response = await client.PostAsJsonAsync("/api/products", command);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CreateProduct_WithInvalidCommand_ReturnsValidationProblem()
    {
        using var client = CreateAuthenticatedClient();
        var command = new CreateProductCommand("", "Desc", -5m, -1);

        var response = await client.PostAsJsonAsync("/api/products", command);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ProductLifecycle_CreateGetUpdateAdjustStock_PersistsInPostgreSql()
    {
        using var client = CreateAuthenticatedClient();
        var createCmd = new CreateProductCommand("PostgreSQL Widget", "Stored in Testcontainers", 49.95m, 25);

        var createResp = await client.PostAsJsonAsync("/api/products", createCmd);
        createResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var createdId = await createResp.Content.ReadFromJsonAsync<Guid>();
        createdId.Should().NotBeEmpty();

        var getResp = await client.GetAsync($"/api/products/{createdId}");
        getResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var fetched = await getResp.Content.ReadFromJsonAsync<ProductDto>();
        fetched.Should().NotBeNull();
        fetched!.Name.Should().Be("PostgreSQL Widget");
        fetched.StockQuantity.Should().Be(25);

        var updateResp = await client.PutAsJsonAsync(
            $"/api/products/{createdId}",
            new UpdateProductRequest("Updated PG Widget", "Updated desc", 59.95m));
        updateResp.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var adjustResp = await client.PostAsJsonAsync(
            $"/api/products/{createdId}/stock",
            new AdjustStockRequest(15));
        adjustResp.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var pagedResp = await client.GetAsync("/api/products?page=1&pageSize=10&search=Updated%20PG");
        pagedResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var page = await pagedResp.Content.ReadFromJsonAsync<PagedResponse<ProductDto>>();
        page.Should().NotBeNull();
        page!.Items.Should().ContainSingle(p => p.Id == createdId && p.StockQuantity == 40 && p.Price == 59.95m);
    }

    [Fact]
    public async Task GetProductById_WhenMissing_ReturnsNotFound()
    {
        using var client = fixture.Factory.CreateClient();

        var response = await client.GetAsync($"/api/products/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task CreateProductsBatch_WithoutAuthorization_ReturnsUnauthorized()
    {
        using var client = fixture.Factory.CreateClient();
        var command = new CreateProductsBatchCommand([
            new CreateProductBatchItem("Unauth Batch Item", "Should fail auth", 19.99m, 5)
        ]);

        var response = await client.PostAsJsonAsync("/api/products/batch", command);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CreateProductsBatch_WithInvalidPayload_ReturnsValidationProblem()
    {
        using var client = CreateAuthenticatedClient();
        var command = new CreateProductsBatchCommand([
            new CreateProductBatchItem("Valid Item", "Valid description", 25.00m, 10),
            new CreateProductBatchItem("", "Invalid empty name", -10.00m, -1)
        ]);

        var response = await client.PostAsJsonAsync("/api/products/batch", command);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task BulkUnnestLifecycle_CreateBatchAndQueryByIds_PersistsAndPreservesOrderInPostgreSql()
    {
        using var client = CreateAuthenticatedClient();
        var batchCommand = new CreateProductsBatchCommand([
            new CreateProductBatchItem("UNNEST Sensor A", "First vectorized row", 10.50m, 100),
            new CreateProductBatchItem("UNNEST Sensor B", "Second vectorized row", 20.75m, 200),
            new CreateProductBatchItem("UNNEST Sensor C", "Third vectorized row", 30.25m, 300)
        ]);

        var createResp = await client.PostAsJsonAsync("/api/products/batch", batchCommand);
        createResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var createdIds = await createResp.Content.ReadFromJsonAsync<Guid[]>();
        createdIds.Should().NotBeNull();
        createdIds!.Should().HaveCount(3);
        createdIds.Should().OnlyHaveUniqueItems();

        // Request in reverse order with a duplicate ID and a non-existent ID to verify WITH ORDINALITY deduplicated ordering
        var missingId = Guid.NewGuid();
        var queryReq = new GetProductsByIdsRequest([
            createdIds[2],
            missingId,
            createdIds[0],
            createdIds[2],
            createdIds[1]
        ]);

        using var anonClient = fixture.Factory.CreateClient();
        var queryResp = await anonClient.PostAsJsonAsync("/api/products/batch/query", queryReq);
        queryResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var fetched = await queryResp.Content.ReadFromJsonAsync<ProductDto[]>();
        fetched.Should().NotBeNull();
        fetched!.Should().HaveCount(3);
        fetched[0].Id.Should().Be(createdIds[2]);
        fetched[0].Name.Should().Be("UNNEST Sensor C");
        fetched[0].Price.Should().Be(30.25m);
        fetched[1].Id.Should().Be(createdIds[0]);
        fetched[1].Name.Should().Be("UNNEST Sensor A");
        fetched[2].Id.Should().Be(createdIds[1]);
        fetched[2].Name.Should().Be("UNNEST Sensor B");

        var emptyQueryResp = await anonClient.PostAsJsonAsync(
            "/api/products/batch/query",
            new GetProductsByIdsRequest([]));
        emptyQueryResp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task AddBatchAsync_WhenTransactionRolledBack_PersistsZeroRowsInPostgreSql()
    {
        var p1 = Product.Create("Rollback Probe A", "Must vanish on rollback", 11.11m, 5).Value;
        var p2 = Product.Create("Rollback Probe B", "Must vanish on rollback", 22.22m, 8).Value;
        IReadOnlyList<Guid> ids = [p1.Id, p2.Id];

        await using (var scope = fixture.Factory.Services.CreateAsyncScope())
        {
            var txManager = scope.ServiceProvider.GetRequiredService<ITransactionManager>();
            var repository = scope.ServiceProvider.GetRequiredService<IProductRepository>();

            await using var tx = await txManager.BeginAsync();
            var inserted = await repository.AddBatchAsync([p1, p2]);
            inserted.Should().Be(2);

            // Within the active transaction, uncommitted rows must be readable (Read-Your-Own-Writes)
            var visibleInsideTx = await repository.FindManyByIdsAsync(ids);
            visibleInsideTx.Should().HaveCount(2);

            await tx.RollbackAsync();
        }

        // Outside the rolled-back transaction, zero rows must exist in PostgreSQL
        using var verifyClient = fixture.Factory.CreateClient();
        var queryResp = await verifyClient.PostAsJsonAsync(
            "/api/products/batch/query",
            new GetProductsByIdsRequest(ids));
        queryResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var persisted = await queryResp.Content.ReadFromJsonAsync<ProductDto[]>();
        persisted.Should().NotBeNull();
        persisted!.Should().BeEmpty();
    }

    [Fact]
    public async Task CreateProductsBatchAndQueryByIds_AtExactMaxBatchBoundaryWithDuplicatesAndConcurrency_EnforcesBoundsAndPreservesOrder()
    {
        using var authClient = CreateAuthenticatedClient();
        using var anonClient = fixture.Factory.CreateClient();

        // 1. Null element inside JSON batch array must return 400 BadRequest (never 500)
        using var nullItemJson = new StringContent("""{"items":[null]}""", Encoding.UTF8, "application/json");
        var nullItemResp = await authClient.PostAsync("/api/products/batch", nullItemJson);
        nullItemResp.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // 2. Oversized write (1,001 items) and oversized read (1,001 IDs) must return 400 BadRequest
        var oversizedWrite = Enumerable.Range(0, CreateProductsBatchValidator.MaxBatchSize + 1)
            .Select(i => new CreateProductBatchItem($"Oversized #{i}", "Exceeds limit", 9.99m, 1))
            .ToArray();
        var oversizedWriteResp = await authClient.PostAsJsonAsync(
            "/api/products/batch",
            new CreateProductsBatchCommand(oversizedWrite));
        oversizedWriteResp.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var oversizedRead = Enumerable.Range(0, CreateProductsBatchValidator.MaxBatchSize + 1)
            .Select(_ => Guid.NewGuid())
            .ToArray();
        var oversizedReadResp = await anonClient.PostAsJsonAsync(
            "/api/products/batch/query",
            new GetProductsByIdsRequest(oversizedRead));
        oversizedReadResp.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // 3. Exact MaxBatchSize = 1,000 items inserted in a single UNNEST round-trip
        var exactMaxItems = Enumerable.Range(0, CreateProductsBatchValidator.MaxBatchSize)
            .Select(i => new CreateProductBatchItem($"Boundary Node #{i:D4}", $"Telemetry boundary row {i}", 10.00m + i, i % 50))
            .ToArray();
        var maxCreateResp = await authClient.PostAsJsonAsync(
            "/api/products/batch",
            new CreateProductsBatchCommand(exactMaxItems));
        maxCreateResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var createdIds = await maxCreateResp.Content.ReadFromJsonAsync<Guid[]>();
        createdIds.Should().NotBeNull();
        createdIds!.Should().HaveCount(CreateProductsBatchValidator.MaxBatchSize);

        // 4. Concurrent order-preserving queries with interleaved duplicate IDs and exact 1,000-ID boundary
        var interleavedRequestIds = new List<Guid>(CreateProductsBatchValidator.MaxBatchSize)
        {
            createdIds[999],
            createdIds[500],
            createdIds[999], // duplicate — must appear at index 0, not duplicated
            createdIds[0],
            createdIds[500], // duplicate — must appear at index 1, not duplicated
            createdIds[250],
            Guid.NewGuid()   // non-existent — must be omitted without shifting relative order
        };
        while (interleavedRequestIds.Count < CreateProductsBatchValidator.MaxBatchSize)
        {
            interleavedRequestIds.Add(createdIds[interleavedRequestIds.Count % 200]);
        }

        var expectedOrder = interleavedRequestIds
            .Where(id => createdIds.Contains(id))
            .Distinct()
            .ToArray();

        var concurrentQueries = Enumerable.Range(0, 6).Select(async _ =>
        {
            using var c = fixture.Factory.CreateClient();
            var resp = await c.PostAsJsonAsync(
                "/api/products/batch/query",
                new GetProductsByIdsRequest(interleavedRequestIds));
            resp.StatusCode.Should().Be(HttpStatusCode.OK);
            var rows = await resp.Content.ReadFromJsonAsync<ProductDto[]>();
            rows.Should().NotBeNull();
            rows!.Select(r => r.Id).Should().Equal(expectedOrder);
        });

        await Task.WhenAll(concurrentQueries);
    }
}
