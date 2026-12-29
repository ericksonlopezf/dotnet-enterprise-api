// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using EnterpriseApi.Application.Common.Interfaces;
using EnterpriseApi.Domain.Products;
using EricksonLopez.Mediator;
using EricksonLopez.Result;
using EricksonLopez.Transaction;

namespace EnterpriseApi.Application.Products.Commands;

/// <summary>
/// Handles execution of <see cref="CreateProductsBatchCommand"/>, validating all domain aggregates before persisting them atomically via PostgreSQL <c>UNNEST</c>.
/// </summary>
/// <param name="repository">The product repository executing vectorized batch persistence.</param>
/// <param name="transactionManager">The transaction manager coordinating atomic commits.</param>
public sealed class CreateProductsBatchHandler(
    IProductRepository repository,
    ITransactionManager transactionManager)
    : ICommandHandler<CreateProductsBatchCommand, Result<IReadOnlyList<Guid>>>
{
    /// <summary>
    /// Validates every item in <paramref name="request"/> through <see cref="Product.Create"/> and persists the batch within a transaction.
    /// </summary>
    /// <param name="request">The batch creation command containing 1 to 1,000 product specifications.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests during asynchronous persistence.</param>
    /// <returns>
    /// A <see cref="ValueTask{TResult}"/> containing the created product identifiers in input order on success,
    /// or a validation <see cref="Error"/> without opening a database transaction if any batch or domain invariant fails.
    /// </returns>
    public async ValueTask<Result<IReadOnlyList<Guid>>> Handle(
        CreateProductsBatchCommand request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.Items is null || request.Items.Count == 0)
        {
            return Error.Validation("Product.BatchEmpty", "At least one product item is required.");
        }

        if (request.Items.Count > CreateProductsBatchValidator.MaxBatchSize)
        {
            return Error.Validation(
                "Product.BatchLimitExceeded",
                $"Batch size cannot exceed {CreateProductsBatchValidator.MaxBatchSize} items.");
        }

        var count = request.Items.Count;
        var products = new Product[count];
        var ids = new Guid[count];

        for (var i = 0; i < count; i++)
        {
            var item = request.Items[i];
            if (item is null)
            {
                return Error.Validation("Product.InvalidBatchItem", $"Batch item at index {i} cannot be null.");
            }

            var productResult = Product.Create(item.Name, item.Description, item.Price, item.InitialStock);
            if (productResult.IsFailure)
            {
                return productResult.Error;
            }

            products[i] = productResult.Value;
            ids[i] = productResult.Value.Id;
        }

        await using var tx = await transactionManager.BeginAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
        await repository.AddBatchAsync(products, cancellationToken).ConfigureAwait(false);
        await tx.CommitAsync(cancellationToken).ConfigureAwait(false);

        return Result.Success<IReadOnlyList<Guid>>(ids);
    }
}
