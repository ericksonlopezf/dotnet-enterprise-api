using EnterpriseApi.Application.Products.Commands;
using EnterpriseApi.Application.Products.Queries;
using EricksonLopez.SharedKernel.Results;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseApi.Api.Endpoints.Products;

public static class ProductEndpoints
{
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
        CancellationToken ct)
    {
        var result = await sender.Send(query, ct);
        return result.IsSuccess ? Results.Ok(result.Value) : Results.Problem(result.Error.Description);
    }

    private static async Task<IResult> GetProductById(
        Guid id,
        ISender sender,
        CancellationToken ct)
    {
        var result = await sender.Send(new GetProductByIdQuery(id), ct);
        return result.IsSuccess
            ? Results.Ok(result.Value)
            : result.Error.Type == ErrorType.NotFound
                ? Results.NotFound(result.Error.Description)
                : Results.Problem(result.Error.Description);
    }

    private static async Task<IResult> CreateProduct(
        [FromBody] CreateProductCommand command,
        ISender sender,
        CancellationToken ct)
    {
        var result = await sender.Send(command, ct);
        return result.IsSuccess
            ? Results.CreatedAtRoute("GetProductById", new { id = result.Value }, null)
            : Results.ValidationProblem(new Dictionary<string, string[]>
            {
                [result.Error.Code] = [result.Error.Description]
            });
    }

    private static async Task<IResult> UpdateProduct(
        Guid id,
        [FromBody] UpdateProductRequest request,
        ISender sender,
        CancellationToken ct)
    {
        var result = await sender.Send(
            new UpdateProductCommand(id, request.Name, request.Description, request.Price), ct);

        return result.IsSuccess ? Results.NoContent() : Results.Problem(result.Error.Description);
    }

    private static async Task<IResult> AdjustStock(
        Guid id,
        [FromBody] AdjustStockRequest request,
        ISender sender,
        CancellationToken ct)
    {
        var result = await sender.Send(new AdjustStockCommand(id, request.Quantity), ct);
        return result.IsSuccess ? Results.NoContent() : Results.Problem(result.Error.Description);
    }
}

public sealed record UpdateProductRequest(string Name, string Description, decimal Price);
public sealed record AdjustStockRequest(int Quantity);
