// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading;
using System.Threading.Tasks;
using EnterpriseApi.Application.Common.Interfaces;
using EricksonLopez.Mediator;
using EricksonLopez.Result;
using EricksonLopez.Transaction;

namespace EnterpriseApi.Application.Products.Commands;

/// <summary>
/// Handles execution of the <see cref="AdjustStockCommand"/>, modifying stock levels on the target product.
/// </summary>
/// <param name="repository">The product repository used to locate and save the product.</param>
/// <param name="transactionManager">The transaction manager coordinating transactional commits.</param>
public sealed class AdjustStockHandler(IProductRepository repository, ITransactionManager transactionManager)
    : ICommandHandler<AdjustStockCommand, Result>
{
    /// <summary>
    /// Handles <see cref="AdjustStockCommand"/> by locating the product, applying the stock delta, and committing the update transaction.
    /// </summary>
    /// <param name="request">The stock adjustment command containing the product identifier and quantity delta.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests during the asynchronous operation.</param>
    /// <returns>
    /// A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation.
    /// The result contains <see cref="Result.Success()"/> on success, <c>Product.NotFound</c> if the product does not exist,
    /// or a domain validation <see cref="Error"/> when the stock adjustment violates product invariants.
    /// </returns>
    public async ValueTask<Result> Handle(AdjustStockCommand request, CancellationToken cancellationToken = default)
    {
        var product = await repository.FindAsync(request.ProductId, cancellationToken).ConfigureAwait(false);
        if (product is null)
            return Error.NotFound("Product.NotFound", $"Product '{request.ProductId}' was not found.");

        if (request.Quantity == int.MinValue)
            return Result.Failure(Error.Validation("Product.InvalidQuantity", "Adjustment quantity cannot be Int32.MinValue."));

        var result = request.Quantity > 0
            ? product.AddStock(request.Quantity)
            : product.RemoveStock(Math.Abs(request.Quantity));

        if (result.IsFailure) return result;

        await using var tx = await transactionManager.BeginAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
        await repository.UpdateAsync(product, cancellationToken).ConfigureAwait(false);
        await tx.CommitAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }
}
