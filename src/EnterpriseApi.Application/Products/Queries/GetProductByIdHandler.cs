// Copyright © Erickson Lopez. MIT License.
using System.Threading;
using System.Threading.Tasks;
using EnterpriseApi.Application.Common.Interfaces;
using EricksonLopez.Mediator;
using EricksonLopez.Result;

namespace EnterpriseApi.Application.Products.Queries;

/// <summary>
/// Handles execution of the <see cref="GetProductByIdQuery"/>, returning matching product details.
/// </summary>
/// <param name="repository">The product repository used to query product records.</param>
public sealed class GetProductByIdHandler(IProductRepository repository)
    : IQueryHandler<GetProductByIdQuery, Result<ProductDto>>
{
    /// <summary>
    /// Handles <see cref="GetProductByIdQuery"/> by retrieving the product and projecting it into a <see cref="ProductDto"/>.
    /// </summary>
    /// <param name="request">The query containing the unique product identifier.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests during the asynchronous operation.</param>
    /// <returns>
    /// A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation.
    /// The result contains the matching <see cref="ProductDto"/> on success, or a <c>Product.NotFound</c> <see cref="Error"/> when absent.
    /// </returns>
    public async ValueTask<Result<ProductDto>> Handle(GetProductByIdQuery request, CancellationToken cancellationToken = default)
    {
        var product = await repository.FindAsync(request.Id, cancellationToken).ConfigureAwait(false);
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
