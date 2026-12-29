// Copyright © Erickson Lopez. MIT License.
using FluentValidation;

namespace EnterpriseApi.Application.Products.Commands;

/// <summary>
/// Defines validation rules for <see cref="CreateProductCommand"/> instances.
/// </summary>
public sealed class CreateProductValidator : AbstractValidator<CreateProductCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CreateProductValidator"/> class and configures validation rules.
    /// </summary>
    public CreateProductValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).NotEmpty();
        RuleFor(x => x.Price).GreaterThan(0).WithMessage("Price must be greater than zero.");
        RuleFor(x => x.InitialStock).GreaterThanOrEqualTo(0);
    }
}
