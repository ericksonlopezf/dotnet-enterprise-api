using EnterpriseApi.Application.Common.Interfaces;
using EnterpriseApi.Domain.Products;
using EricksonLopez.SharedKernel.Results;
using FluentValidation;
using MediatR;

namespace EnterpriseApi.Application.Products.Commands;

// ─── Create Product ───────────────────────────────────────────────────────────

public sealed record CreateProductCommand(
    string Name,
    string Description,
    decimal Price,
    int InitialStock) : IRequest<Result<Guid>>;

public sealed class CreateProductValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).NotEmpty();
        RuleFor(x => x.Price).GreaterThan(0).WithMessage("Price must be greater than zero.");
        RuleFor(x => x.InitialStock).GreaterThanOrEqualTo(0);
    }
}

public sealed class CreateProductHandler(IProductRepository repository, IUnitOfWork unitOfWork)
    : IRequestHandler<CreateProductCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CreateProductCommand request, CancellationToken ct)
    {
        var productResult = Product.Create(request.Name, request.Description, request.Price, request.InitialStock);
        if (productResult.IsFailure) return productResult.Error;

        await repository.AddAsync(productResult.Value, ct);
        await unitOfWork.SaveChangesAsync(ct);

        return productResult.Value.Id;
    }
}

// ─── Update Product ───────────────────────────────────────────────────────────

public sealed record UpdateProductCommand(
    Guid Id,
    string Name,
    string Description,
    decimal Price) : IRequest<Result>;

public sealed class UpdateProductValidator : AbstractValidator<UpdateProductCommand>
{
    public UpdateProductValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Price).GreaterThan(0);
    }
}

public sealed class UpdateProductHandler(IProductRepository repository, IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateProductCommand, Result>
{
    public async Task<Result> Handle(UpdateProductCommand request, CancellationToken ct)
    {
        var product = await repository.FindAsync(request.Id, ct);
        if (product is null)
            return Error.NotFound("Product.NotFound", $"Product '{request.Id}' was not found.");

        var updateResult = product.UpdateDetails(request.Name, request.Description, request.Price);
        if (updateResult.IsFailure) return updateResult;

        await repository.UpdateAsync(product, ct);
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success();
    }
}

// ─── Adjust Stock ─────────────────────────────────────────────────────────────

public sealed record AdjustStockCommand(Guid ProductId, int Quantity) : IRequest<Result>;

public sealed class AdjustStockHandler(IProductRepository repository, IUnitOfWork unitOfWork)
    : IRequestHandler<AdjustStockCommand, Result>
{
    public async Task<Result> Handle(AdjustStockCommand request, CancellationToken ct)
    {
        var product = await repository.FindAsync(request.ProductId, ct);
        if (product is null)
            return Error.NotFound("Product.NotFound", $"Product '{request.ProductId}' was not found.");

        var result = request.Quantity > 0
            ? product.AddStock(request.Quantity)
            : product.RemoveStock(Math.Abs(request.Quantity));

        if (result.IsFailure) return result;

        await repository.UpdateAsync(product, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}
