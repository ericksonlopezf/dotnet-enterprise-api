// Copyright © Erickson Lopez. MIT License.
namespace EnterpriseApi.Application.Products.Commands;

/// <summary>
/// Represents an individual product specification within a vectorized batch creation command.
/// </summary>
/// <param name="Name">The display name of the product (non-empty, maximum 200 characters).</param>
/// <param name="Description">The textual description of the product.</param>
/// <param name="Price">The retail unit price of the product (strictly greater than zero).</param>
/// <param name="InitialStock">The opening inventory stock quantity (zero or greater).</param>
public sealed record CreateProductBatchItem(
    string Name,
    string Description,
    decimal Price,
    int InitialStock);
