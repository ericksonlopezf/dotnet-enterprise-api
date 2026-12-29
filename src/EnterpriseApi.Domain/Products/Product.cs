// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Result;
using EricksonLopez.SharedKernel;

namespace EnterpriseApi.Domain.Products;

/// <summary>
/// Represents a product entity and aggregate root within the product catalog.
/// </summary>
/// <remarks>
/// Instances are mutable and are not thread-safe for concurrent modifications. New aggregates should
/// be created through <see cref="Create"/> to enforce domain invariants and raise <see cref="ProductCreatedEvent"/>,
/// whereas <see cref="Reconstitute"/> hydrates persisted state without validation or domain events.
/// </remarks>
public sealed class Product : AggregateRoot<Guid>
{
    /// <summary>
    /// Gets the display name of the product.
    /// </summary>
    public string Name { get; private set; }

    /// <summary>
    /// Gets the textual description of the product.
    /// </summary>
    public string Description { get; private set; }

    /// <summary>
    /// Gets the unit price of the product.
    /// </summary>
    public decimal Price { get; private set; }

    /// <summary>
    /// Gets the current inventory quantity available for purchase.
    /// </summary>
    public int StockQuantity { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the product is currently active in the catalog.
    /// </summary>
    public bool IsActive { get; private set; }

    /// <summary>
    /// Gets the UTC timestamp when the product was created.
    /// </summary>
    public DateTime CreatedAt { get; private init; }

    /// <summary>
    /// Gets the UTC timestamp when the product was last updated, or <see langword="null"/> if never modified.
    /// </summary>
    public DateTime? UpdatedAt { get; private set; }

    private Product(
        Guid id,
        string name,
        string description,
        decimal price,
        int stockQuantity,
        bool isActive,
        DateTime createdAt)
        : base(id)
    {
        Name = name;
        Description = description;
        Price = price;
        StockQuantity = stockQuantity;
        IsActive = isActive;
        CreatedAt = createdAt;
    }

    /// <summary>
    /// Creates a new <see cref="Product"/> aggregate root after validating business invariants.
    /// </summary>
    /// <remarks>
    /// Trims leading and trailing whitespace from <paramref name="name"/> and <paramref name="description"/>,
    /// initializes <see cref="IsActive"/> to <see langword="true"/>, sets <see cref="CreatedAt"/> to the current UTC time,
    /// and raises a <see cref="ProductCreatedEvent"/> on success.
    /// </remarks>
    /// <param name="name">The display name of the product. Must be non-whitespace and at most 200 characters before trimming.</param>
    /// <param name="description">The textual description of the product.</param>
    /// <param name="price">The retail unit price, which must be strictly greater than zero.</param>
    /// <param name="initialStock">The initial stock quantity, which must be non-negative.</param>
    /// <returns>
    /// A successful <see cref="Result{TValue}"/> containing the new <see cref="Product"/>, or a validation
    /// <see cref="Error"/> (<c>Product.NameRequired</c>, <c>Product.NameTooLong</c>, <c>Product.InvalidPrice</c>,
    /// or <c>Product.InvalidStock</c>) when invariants fail.
    /// </returns>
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

        var product = new Product(
            Guid.NewGuid(),
            name.Trim(),
            description.Trim(),
            price,
            initialStock,
            true,
            DateTime.UtcNow);

        product.RaiseDomainEvent(new ProductCreatedEvent(product.Id, product.Name, product.Price));
        return product;
    }

    /// <summary>
    /// Reconstitutes an existing <see cref="Product"/> aggregate root from persistent storage without raising domain events.
    /// </summary>
    /// <param name="id">The unique identifier of the product.</param>
    /// <param name="name">The display name of the product.</param>
    /// <param name="description">The textual description of the product.</param>
    /// <param name="price">The unit price of the product.</param>
    /// <param name="stockQuantity">The current available stock count.</param>
    /// <param name="isActive">A value indicating whether the product is active.</param>
    /// <param name="createdAt">The UTC timestamp when the product was created.</param>
    /// <param name="updatedAt">The optional UTC timestamp when the product was last modified.</param>
    /// <returns>A reconstituted <see cref="Product"/> instance.</returns>
    public static Product Reconstitute(
        Guid id,
        string name,
        string description,
        decimal price,
        int stockQuantity,
        bool isActive,
        DateTime createdAt,
        DateTime? updatedAt = null)
    {
        return new Product(id, name, description, price, stockQuantity, isActive, createdAt)
        {
            UpdatedAt = updatedAt
        };
    }

    /// <summary>
    /// Updates the details of the product aggregate root after validating business invariants.
    /// </summary>
    /// <remarks>
    /// On success, trims <paramref name="name"/> and <paramref name="description"/> and sets <see cref="UpdatedAt"/>
    /// to the current UTC timestamp.
    /// </remarks>
    /// <param name="name">The updated display name of the product. Must be non-whitespace and at most 200 characters before trimming.</param>
    /// <param name="description">The updated textual description of the product.</param>
    /// <param name="price">The updated retail unit price, which must be strictly greater than zero.</param>
    /// <returns>
    /// <see cref="Result.Success()"/> if the update succeeded; otherwise, a validation <see cref="Error"/>
    /// (<c>Product.NameRequired</c>, <c>Product.NameTooLong</c>, or <c>Product.InvalidPrice</c>).
    /// </returns>
    public Result UpdateDetails(string name, string description, decimal price)
    {
        if (string.IsNullOrWhiteSpace(name))
            return Error.Validation("Product.NameRequired", "Product name is required.");
        if (name.Length > 200)
            return Error.Validation("Product.NameTooLong", "Product name cannot exceed 200 characters.");
        if (price <= 0)
            return Error.Validation("Product.InvalidPrice", "Price must be greater than zero.");

        Name = name.Trim();
        Description = description.Trim();
        Price = price;
        UpdatedAt = DateTime.UtcNow;

        return Result.Success();
    }

    /// <summary>
    /// Adds inventory quantity to the product stock.
    /// </summary>
    /// <param name="quantity">The positive quantity to add to current stock.</param>
    /// <returns>A successful <see cref="Result"/>, or a validation failure if <paramref name="quantity"/> is not positive.</returns>
    public Result AddStock(int quantity)
    {
        if (quantity <= 0)
            return Error.Validation("Product.InvalidQuantity", "Quantity to add must be positive.");
        StockQuantity += quantity;
        return Result.Success();
    }

    /// <summary>
    /// Deducts inventory quantity from the product stock.
    /// </summary>
    /// <param name="quantity">The positive quantity to remove from current stock.</param>
    /// <returns>A successful <see cref="Result"/>, or an error if <paramref name="quantity"/> is invalid or exceeds available stock.</returns>
    public Result RemoveStock(int quantity)
    {
        if (quantity <= 0)
            return Error.Validation("Product.InvalidQuantity", "Quantity to remove must be positive.");
        if (quantity > StockQuantity)
            return Error.Validation("Product.InsufficientStock",
                $"Cannot remove {quantity} units. Only {StockQuantity} in stock.");
        StockQuantity -= quantity;
        return Result.Success();
    }

    /// <summary>
    /// Marks the product as inactive by setting <see cref="IsActive"/> to <see langword="false"/>.
    /// </summary>
    public void Deactivate() => IsActive = false;

    /// <summary>
    /// Marks the product as active by setting <see cref="IsActive"/> to <see langword="true"/>.
    /// </summary>
    public void Activate() => IsActive = true;
}
