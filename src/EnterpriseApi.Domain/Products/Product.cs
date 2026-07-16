using EricksonLopez.SharedKernel.Domain;
using EricksonLopez.SharedKernel.Results;

namespace EnterpriseApi.Domain.Products;

public sealed class Product : Entity<Guid>
{
    public string Name { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public decimal Price { get; private set; }
    public int StockQuantity { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private init; }
    public DateTime? UpdatedAt { get; private set; }

    private Product() { }

    public static Result<Product> Create(string name, string description, decimal price, int initialStock)
    {
        if (string.IsNullOrWhiteSpace(name))
            return Error.Validation("Product.NameRequired", "Product name is required.");
        if (name.Length > 200)
            return Error.Validation("Product.NameTooLong", "Product name cannot exceed 200 characters.");
        if (price <= 0)
            return Error.Validation("Product.InvalidPrice", "Price must be greater than zero.");
        if (initialStock < 0)
            return Error.Validation("Product.InvalidStock", "Initial stock cannot be negative.");

        var product = new Product
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            Description = description.Trim(),
            Price = price,
            StockQuantity = initialStock,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        product.RaiseDomainEvent(new ProductCreatedEvent(product.Id, product.Name, product.Price));
        return product;
    }

    public Result UpdateDetails(string name, string description, decimal price)
    {
        if (string.IsNullOrWhiteSpace(name))
            return Error.Validation("Product.NameRequired", "Product name is required.");
        if (price <= 0)
            return Error.Validation("Product.InvalidPrice", "Price must be greater than zero.");

        Name = name.Trim();
        Description = description.Trim();
        Price = price;
        UpdatedAt = DateTime.UtcNow;
        return Result.Success();
    }

    public Result AddStock(int quantity)
    {
        if (quantity <= 0)
            return Error.Validation("Product.InvalidQuantity", "Quantity must be positive.");
        StockQuantity += quantity;
        return Result.Success();
    }

    public Result RemoveStock(int quantity)
    {
        if (quantity <= 0)
            return Error.Validation("Product.InvalidQuantity", "Quantity must be positive.");
        if (quantity > StockQuantity)
            return Error.Validation("Product.InsufficientStock",
                $"Cannot remove {quantity} units. Only {StockQuantity} in stock.");
        StockQuantity -= quantity;
        return Result.Success();
    }

    public void Deactivate() => IsActive = false;
    public void Activate() => IsActive = true;
}

public sealed record ProductCreatedEvent(Guid ProductId, string Name, decimal Price) : IDomainEvent;
