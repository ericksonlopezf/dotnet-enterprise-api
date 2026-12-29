// Copyright © Erickson Lopez. MIT License.
using FluentValidation;

namespace EnterpriseApi.Application.Products.Commands;

/// <summary>
/// Defines validation rules for <see cref="UpdateProductCommand"/> instances.
/// </summary>
public sealed class UpdateProductValidator : AbstractValidator<UpdateProductCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateProductValidator"/> class and configures validation rules.
    /// </summary>
    public UpdateProductValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Price).GreaterThan(0);
    }
}
