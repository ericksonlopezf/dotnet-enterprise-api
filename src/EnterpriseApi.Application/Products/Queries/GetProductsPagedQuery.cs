// Copyright © Erickson Lopez. MIT License.
using EricksonLopez.Mediator;
using EricksonLopez.Pagination;
using EricksonLopez.Result;

namespace EnterpriseApi.Application.Products.Queries;

/// <summary>
/// Represents a query to retrieve a paginated collection of products.
/// </summary>
/// <param name="Page">The one-based page number to retrieve. Defaults to 1.</param>
/// <param name="PageSize">The maximum number of products to include per page. Defaults to 20.</param>
/// <param name="Search">The optional search term to filter product names or descriptions.</param>
public sealed record GetProductsPagedQuery(
    int Page = 1,
    int PageSize = 20,
    string? Search = null) : IQuery<Result<PagedList<ProductDto>>>;
