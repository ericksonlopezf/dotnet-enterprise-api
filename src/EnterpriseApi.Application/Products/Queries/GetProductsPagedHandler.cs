// Copyright © Erickson Lopez. MIT License.
using System.Threading;
using System.Threading.Tasks;
using EnterpriseApi.Application.Common.Interfaces;
using EricksonLopez.Mediator;
using EricksonLopez.Pagination;
using EricksonLopez.Pagination.Abstractions;
using EricksonLopez.Result;

namespace EnterpriseApi.Application.Products.Queries;

/// <summary>
/// Handles execution of the <see cref="GetProductsPagedQuery"/>, returning paginated product results.
/// </summary>
/// <param name="repository">The product repository used to query product records.</param>
public sealed class GetProductsPagedHandler(IProductRepository repository)
    : IQueryHandler<GetProductsPagedQuery, Result<PagedList<ProductDto>>>
{
    /// <summary>
    /// Handles <see cref="GetProductsPagedQuery"/> by querying a page of products and projecting each entity to a <see cref="ProductDto"/>.
    /// </summary>
    /// <param name="request">The query specifying the one-based page index, page size, and optional search filter.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests during the asynchronous operation.</param>
    /// <returns>
    /// A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation.
    /// The result contains a <see cref="PagedList{T}"/> of <see cref="ProductDto"/> items for the requested page.
    /// </returns>
    public async ValueTask<Result<PagedList<ProductDto>>> Handle(GetProductsPagedQuery request, CancellationToken cancellationToken = default)
    {
        var pagination = PaginationParameters.Create(request.Page, request.PageSize);
        var products = await repository.GetPagedAsync(pagination, request.Search, cancellationToken).ConfigureAwait(false);

        return products.Map(p => new ProductDto(
            p.Id, p.Name, p.Description, p.Price, p.StockQuantity, p.IsActive, p.CreatedAt));
    }
}
