// Copyright © Erickson Lopez. MIT License.
using FluentValidation;

namespace EnterpriseApi.Application.Products.Commands;

/// <summary>
/// Validates <see cref="CreateProductsBatchCommand"/> payloads prior to Mediator handler execution.
/// </summary>
public sealed class CreateProductsBatchValidator : AbstractValidator<CreateProductsBatchCommand>
{
    /// <summary>
    /// The maximum number of product items permitted in a single batch write or read operation.
    /// </summary>
    public const int MaxBatchSize = 1_000;

    /// <summary>
    /// Initializes validation rules enforcing non-empty bounded batches and per-item product invariants.
    /// </summary>
    public CreateProductsBatchValidator()
    {
        RuleFor(x => x.Items)
            .NotEmpty().WithMessage("At least one product item is required.")
            .Must(items => items is null || items.Count <= MaxBatchSize)
            .WithMessage($"Batch size cannot exceed {MaxBatchSize} items.");

        RuleForEach(x => x.Items)
            .NotNull().WithMessage("Batch item cannot be null.")
            .ChildRules(item =>
            {
                item.RuleFor(i => i.Name)
                    .NotEmpty().WithMessage("Product name is required.")
                    .MaximumLength(200).WithMessage("Product name cannot exceed 200 characters.");

                item.RuleFor(i => i.Description)
                    .NotEmpty().WithMessage("Product description is required.");

                item.RuleFor(i => i.Price)
                    .GreaterThan(0).WithMessage("Price must be greater than zero.");

                item.RuleFor(i => i.InitialStock)
                    .GreaterThanOrEqualTo(0).WithMessage("Initial stock cannot be negative.");
            });
    }
}
