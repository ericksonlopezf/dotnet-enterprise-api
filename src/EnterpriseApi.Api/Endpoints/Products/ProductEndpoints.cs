// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using EnterpriseApi.Application.Products.Commands;
using EnterpriseApi.Application.Products.Queries;
using EricksonLopez.Mediator;
using EricksonLopez.Pagination.AspNetCore;
using EricksonLopez.Result;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace EnterpriseApi.Api.Endpoints.Products;

/// <summary>
/// Provides endpoint route definitions for managing products in the HTTP API.
/// </summary>
public static class ProductEndpoints
{
    /// <summary>
    /// Registers product catalog Minimal API endpoints under the <c>/api/products</c> route group.
    /// </summary>
    /// <remarks>
    /// Maps <c>GET /api/products</c>, <c>GET /api/products/{id}</c>, and <c>POST /api/products/batch/query</c> as anonymous read endpoints, and
    /// <c>POST /api/products</c>, <c>POST /api/products/batch</c>, <c>PUT /api/products/{id}</c>, and <c>POST /api/products/{id}/stock</c>
    /// with authorization required, all grouped under the OpenAPI tag <c>Products</c>.
    /// Domain <see cref="Error"/> failures map to HTTP <c>404 Not Found</c>, <c>400 ValidationProblemDetails</c>,
    /// <c>409 Conflict</c>, or <c>500 ProblemDetails</c>.
    /// </remarks>
    /// <param name="app">The <see cref="IEndpointRouteBuilder"/> to which product routes are added.</param>
    /// <returns>The same <paramref name="app"/> instance for method chaining.</returns>
    public static IEndpointRouteBuilder MapProductEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/products")
            .WithTags("Products");

        group.MapGet("/", GetProducts)
            .WithName("GetProducts")
            .WithSummary("Get paginated list of products");

        group.MapGet("/{id:guid}", GetProductById)
            .WithName("GetProductById")
            .WithSummary("Get a product by ID");

        group.MapPost("/", CreateProduct)
            .WithName("CreateProduct")
            .WithSummary("Create a new product")
            .RequireAuthorization();

        group.MapPost("/batch", CreateProductsBatch)
            .WithName("CreateProductsBatch")
            .WithSummary("Create a batch of products atomically via PostgreSQL UNNEST")
            .RequireAuthorization();

        group.MapPost("/batch/query", GetProductsByIds)
            .WithName("GetProductsByIds")
            .WithSummary("Retrieve multiple products by IDs in caller order via PostgreSQL UNNEST");

        group.MapPut("/{id:guid}", UpdateProduct)
            .WithName("UpdateProduct")
            .WithSummary("Update product details")
            .RequireAuthorization();

        group.MapPost("/{id:guid}/stock", AdjustStock)
            .WithName("AdjustStock")
            .WithSummary("Adjust product stock quantity")
            .RequireAuthorization();

        return app;
    }

    private static async Task<IResult> GetProducts(
        [AsParameters] GetProductsPagedQuery query,
        ISender sender,
        HttpContext httpContext,
        CancellationToken ct)
    {
        var result = await sender.Send(query, ct);
        return result.IsSuccess
            ? Results.Ok(result.Value.ToPagedResponse(httpContext.Request))
            : MapFailure(result.Error);
    }

    private static async Task<IResult> GetProductById(
        Guid id,
        ISender sender,
        CancellationToken ct)
    {
        var result = await sender.Send(new GetProductByIdQuery(id), ct);
        return result.IsSuccess
            ? Results.Ok(result.Value)
            : MapFailure(result.Error);
    }

    private static async Task<IResult> CreateProduct(
        [FromBody] CreateProductCommand command,
        ISender sender,
        CancellationToken ct)
    {
        var result = await sender.Send(command, ct);
        return result.IsSuccess
            ? Results.CreatedAtRoute(
                "GetProductById",
                new RouteValueDictionary { ["id"] = result.Value },
                result.Value)
            : MapFailure(result.Error);
    }

    private static async Task<IResult> CreateProductsBatch(
        [FromBody] CreateProductsBatchCommand? command,
        ISender sender,
        CancellationToken ct)
    {
        var result = await sender.Send(command ?? new CreateProductsBatchCommand([]), ct);
        return result.IsSuccess
            ? Results.Created("/api/products/batch", result.Value)
            : MapFailure(result.Error);
    }

    private static async Task<IResult> GetProductsByIds(
        [FromBody] GetProductsByIdsRequest? request,
        ISender sender,
        CancellationToken ct)
    {
        var result = await sender.Send(new GetProductsByIdsQuery(request?.Ids ?? []), ct);
        return result.IsSuccess
            ? Results.Ok(result.Value)
            : MapFailure(result.Error);
    }

    private static async Task<IResult> UpdateProduct(
        Guid id,
        [FromBody] UpdateProductRequest request,
        ISender sender,
        CancellationToken ct)
    {
        var result = await sender.Send(
            new UpdateProductCommand(id, request.Name, request.Description, request.Price), ct);

        return result.IsSuccess ? Results.NoContent() : MapFailure(result.Error);
    }

    private static async Task<IResult> AdjustStock(
        Guid id,
        [FromBody] AdjustStockRequest request,
        ISender sender,
        CancellationToken ct)
    {
        var result = await sender.Send(new AdjustStockCommand(id, request.Quantity), ct);
        return result.IsSuccess ? Results.NoContent() : MapFailure(result.Error);
    }

    private static IResult MapFailure(Error error) => error.Type switch
    {
        ErrorType.NotFound => Results.NotFound(error.Description),
        ErrorType.Validation => Results.ValidationProblem(BuildValidationErrors(error)),
        ErrorType.Conflict => Results.Conflict(error.Description),
        _ => Results.Problem(error.Description)
    };

    private static Dictionary<string, string[]> BuildValidationErrors(Error error)
    {
        if (!error.HasInnerErrors)
        {
            return new Dictionary<string, string[]>
            {
                [error.Code] = [error.Description]
            };
        }

        var errors = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var inner in error.InnerErrors)
        {
            var key = inner.TryGetMetadata<string>("propertyName", out var prop) && !string.IsNullOrWhiteSpace(prop)
                ? prop
                : inner.Code;

            if (!errors.TryGetValue(key, out var list))
            {
                list = [];
                errors[key] = list;
            }

            list.Add(inner.Description);
        }

        var result = new Dictionary<string, string[]>(errors.Count, StringComparer.Ordinal);
        foreach (var kvp in errors)
        {
            result[kvp.Key] = [.. kvp.Value];
        }

        return result;
    }
}
