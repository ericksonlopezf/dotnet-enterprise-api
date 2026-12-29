// Copyright © Erickson Lopez. MIT License.
namespace EnterpriseApi.Api.Endpoints.Products;

/// <summary>
/// Represents an HTTP request payload to update product details.
/// </summary>
/// <param name="Name">The updated display name of the product.</param>
/// <param name="Description">The updated textual description of the product.</param>
/// <param name="Price">The updated unit price of the product.</param>
public sealed record UpdateProductRequest(string Name, string Description, decimal Price);
