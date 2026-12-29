// Copyright © Erickson Lopez. MIT License.
using System.Threading;
using System.Threading.Tasks;
using EnterpriseApi.Application.Common.Interfaces;
using EricksonLopez.Mediator;
using EricksonLopez.Result;
using EricksonLopez.Transaction;

namespace EnterpriseApi.Application.Products.Commands;

/// <summary>
/// Handles execution of the <see cref="UpdateProductCommand"/>, updating the persisted product details.
/// </summary>
/// <param name="repository">The product repository used to locate and save the product.</param>
/// <param name="transactionManager">The transaction manager coordinating transactional commits.</param>
public sealed class UpdateProductHandler(IProductRepository repository, ITransactionManager transactionManager)
    : ICommandHandler<UpdateProductCommand, Result>
{
    /// <summary>
    /// Handles <see cref="UpdateProductCommand"/> by locating the product, applying updated details, and committing the transaction.
    /// </summary>
    /// <param name="request">The command containing the target product identifier and updated attributes.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests during the asynchronous operation.</param>
    /// <returns>
    /// A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation.
    /// The result contains <see cref="Result.Success()"/> on success, <c>Product.NotFound</c> if the product does not exist,
    /// or a domain validation <see cref="Error"/> when the updated values violate product invariants.
    /// </returns>
    public async ValueTask<Result> Handle(UpdateProductCommand request, CancellationToken cancellationToken = default)
    {
        var product = await repository.FindAsync(request.Id, cancellationToken).ConfigureAwait(false);
        if (product is null)
            return Error.NotFound("Product.NotFound", $"Product '{request.Id}' was not found.");

        var updateResult = product.UpdateDetails(request.Name, request.Description, request.Price);
        if (updateResult.IsFailure) return updateResult;

        await using var tx = await transactionManager.BeginAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
        await repository.UpdateAsync(product, cancellationToken).ConfigureAwait(false);
        await tx.CommitAsync(cancellationToken).ConfigureAwait(false);

        return Result.Success();
    }
}
