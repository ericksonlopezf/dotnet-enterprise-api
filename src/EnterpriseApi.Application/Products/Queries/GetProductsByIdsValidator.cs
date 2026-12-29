// Copyright © Erickson Lopez. MIT License.
using EnterpriseApi.Application.Products.Commands;
using FluentValidation;

namespace EnterpriseApi.Application.Products.Queries;

/// <summary>
/// Validates <see cref="GetProductsByIdsQuery"/> identifier batches prior to Mediator handler execution.
/// </summary>
public sealed class GetProductsByIdsValidator : AbstractValidator<GetProductsByIdsQuery>
{
    /// <summary>
    /// Initializes validation rules enforcing non-empty identifier lists bounded by <see cref="CreateProductsBatchValidator.MaxBatchSize"/>.
    /// </summary>
    public GetProductsByIdsValidator()
    {
        RuleFor(x => x.Ids)
            .NotEmpty().WithMessage("At least one product identifier is required.")
            .Must(ids => ids is null || ids.Count <= CreateProductsBatchValidator.MaxBatchSize)
            .WithMessage($"Batch lookup size cannot exceed {CreateProductsBatchValidator.MaxBatchSize} identifiers.");
    }
}
