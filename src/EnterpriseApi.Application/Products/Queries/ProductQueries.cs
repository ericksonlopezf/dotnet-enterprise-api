using EnterpriseApi.Application.Common.Interfaces;
using EricksonLopez.SharedKernel.Pagination;
using EricksonLopez.SharedKernel.Results;
using MediatR;

namespace EnterpriseApi.Application.Products.Queries;

// ─── DTOs ─────────────────────────────────────────────────────────────────────

public sealed record ProductDto(
    Guid Id,
    string Name,
    string Description,
    decimal Price,
    int StockQuantity,
    bool IsActive,
    DateTime CreatedAt);

// ─── Get Product by ID ────────────────────────────────────────────────────────

public sealed record GetProductByIdQuery(Guid Id) : IRequest<Result<ProductDto>>;

public sealed class GetProductByIdHandler(IProductRepository repository)
    : IRequestHandler<GetProductByIdQuery, Result<ProductDto>>
{
    public async Task<Result<ProductDto>> Handle(GetProductByIdQuery request, CancellationToken ct)
    {
        var product = await repository.FindAsync(request.Id, ct);
        if (product is null)
            return Error.NotFound("Product.NotFound", $"Product '{request.Id}' was not found.");

        return new ProductDto(
            product.Id,
            product.Name,
            product.Description,
            product.Price,
            product.StockQuantity,
            product.IsActive,
            product.CreatedAt);
    }
}

// ─── Get Products Paged ───────────────────────────────────────────────────────

public sealed record GetProductsPagedQuery(
    int Page = 1,
    int PageSize = 20,
    string? Search = null) : IRequest<Result<PagedList<ProductDto>>>;

public sealed class GetProductsPagedHandler(IProductRepository repository)
    : IRequestHandler<GetProductsPagedQuery, Result<PagedList<ProductDto>>>
{
    public async Task<Result<PagedList<ProductDto>>> Handle(GetProductsPagedQuery request, CancellationToken ct)
    {
        var pagination = PaginationParameters.Of(request.Page, request.PageSize);
        var products = await repository.GetPagedAsync(pagination, request.Search, ct);

        var dtos = products.Items.Select(p => new ProductDto(
            p.Id, p.Name, p.Description, p.Price, p.StockQuantity, p.IsActive, p.CreatedAt));

        return PagedList<ProductDto>.Create(dtos, products.TotalCount, pagination);
    }
}
