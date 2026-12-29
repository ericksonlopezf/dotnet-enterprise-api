// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading;
using System.Threading.Tasks;
using EnterpriseApi.Application.Common.Interfaces;
using EnterpriseApi.Domain.Products;
using EricksonLopez.Mediator;
using EricksonLopez.Result;
using EricksonLopez.Transaction;

namespace EnterpriseApi.Application.Products.Commands;

/// <summary>
/// Handles execution of the <see cref="CreateProductCommand"/>, creating and persisting the new product.
/// </summary>
/// <param name="repository">The product repository used to persist product records.</param>
/// <param name="transactionManager">The transaction manager coordinating transactional commits.</param>
public sealed class CreateProductHandler(IProductRepository repository, ITransactionManager transactionManager)
    : ICommandHandler<CreateProductCommand, Result<Guid>>
{
    /// <summary>
    /// Handles <see cref="CreateProductCommand"/> by validating domain invariants, persisting the new product, and committing the transaction.
    /// </summary>
    /// <param name="request">The command containing the product details and initial stock.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests during the asynchronous operation.</param>
    /// <returns>
    /// A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation.
    /// The result contains the newly created product's <see cref="Guid"/> on success, or a domain validation <see cref="Error"/>
    /// without starting a database transaction when creation fails.
    /// </returns>
    public async ValueTask<Result<Guid>> Handle(CreateProductCommand request, CancellationToken cancellationToken = default)
    {
        var productResult = Product.Create(request.Name, request.Description, request.Price, request.InitialStock);
        if (productResult.IsFailure) return productResult.Error;

        await using var tx = await transactionManager.BeginAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
        await repository.AddAsync(productResult.Value, cancellationToken).ConfigureAwait(false);
        await tx.CommitAsync(cancellationToken).ConfigureAwait(false);

        return productResult.Value.Id;
    }
}
