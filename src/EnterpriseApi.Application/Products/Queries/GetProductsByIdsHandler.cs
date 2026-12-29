// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using EnterpriseApi.Application.Common.Interfaces;
using EnterpriseApi.Application.Products.Commands;
using EricksonLopez.Mediator;
using EricksonLopez.Result;

namespace EnterpriseApi.Application.Products.Queries;

/// <summary>
/// Handles execution of <see cref="GetProductsByIdsQuery"/>, retrieving matching products via a single vectorized <c>UNNEST</c> query and projecting them to <see cref="ProductDto"/>.
/// </summary>
/// <param name="repository">The product repository executing vectorized batch lookups.</param>
public sealed class GetProductsByIdsHandler(IProductRepository repository)
    : IQueryHandler<GetProductsByIdsQuery, Result<IReadOnlyList<ProductDto>>>
{
    /// <summary>
    /// Validates batch bounds, queries matching non-deleted products, and maps them to <see cref="ProductDto"/> preserving caller order.
    /// </summary>
    /// <param name="request">The batch lookup query containing 1 to 1,000 product identifiers.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests during the asynchronous query.</param>
    /// <returns>
    /// A <see cref="ValueTask{TResult}"/> containing the ordered list of matching <see cref="ProductDto"/> records on success,
    /// or a validation <see cref="Error"/> when the requested identifier batch is empty or exceeds <see cref="CreateProductsBatchValidator.MaxBatchSize"/>.
    /// </returns>
    public async ValueTask<Result<IReadOnlyList<ProductDto>>> Handle(
        GetProductsByIdsQuery request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.Ids is null || request.Ids.Count == 0)
        {
            return Error.Validation("Product.BatchEmpty", "At least one product identifier is required.");
        }

        if (request.Ids.Count > CreateProductsBatchValidator.MaxBatchSize)
        {
            return Error.Validation(
                "Product.BatchLimitExceeded",
                $"Batch lookup size cannot exceed {CreateProductsBatchValidator.MaxBatchSize} identifiers.");
        }

        var products = await repository.FindManyByIdsAsync(request.Ids, cancellationToken).ConfigureAwait(false);
        var dtos = new ProductDto[products.Count];

        for (var i = 0; i < products.Count; i++)
        {
            var p = products[i];
            dtos[i] = new ProductDto(
                p.Id,
                p.Name,
                p.Description,
                p.Price,
                p.StockQuantity,
                p.IsActive,
                p.CreatedAt);
        }

        return Result.Success<IReadOnlyList<ProductDto>>(dtos);
    }
}
