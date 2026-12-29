// Copyright © Erickson Lopez. MIT License.
namespace EnterpriseApi.Api.Endpoints.Products;

/// <summary>
/// Represents an HTTP request payload to adjust product stock levels.
/// </summary>
/// <param name="Quantity">The non-zero quantity delta to apply to product stock (positive to add, negative to deduct).</param>
public sealed record AdjustStockRequest(int Quantity);
