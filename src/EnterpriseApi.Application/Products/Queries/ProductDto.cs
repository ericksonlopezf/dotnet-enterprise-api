// Copyright © Erickson Lopez. MIT License.
using System;

namespace EnterpriseApi.Application.Products.Queries;

/// <summary>
/// Represents a product data transfer object containing catalog and inventory state.
/// </summary>
/// <param name="Id">The unique identifier of the product.</param>
/// <param name="Name">The display name of the product.</param>
/// <param name="Description">The textual description of the product.</param>
/// <param name="Price">The retail unit price of the product.</param>
/// <param name="StockQuantity">The current available inventory count.</param>
/// <param name="IsActive">A value indicating whether the product is active in the catalog.</param>
/// <param name="CreatedAt">The UTC timestamp when the product was created.</param>
public sealed record ProductDto(
    Guid Id,
    string Name,
    string Description,
    decimal Price,
    int StockQuantity,
    bool IsActive,
    DateTime CreatedAt);
