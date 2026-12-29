// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using EnterpriseApi.Domain.Products;
using EricksonLopez.Pagination;
using EricksonLopez.Pagination.Abstractions;

namespace EnterpriseApi.Application.Common.Interfaces;

/// <summary>
/// Defines persistence operations for managing product domain entities.
/// </summary>
public interface IProductRepository
{
    /// <summary>
    /// Retrieves a product entity matching the specified unique identifier.
    /// </summary>
    /// <param name="id">The unique identifier of the product to find.</param>
    /// <param name="ct">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation, containing the matching product entity, or <see langword="null"/> if not found.</returns>
    Task<Product?> FindAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Retrieves all non-deleted product entities matching the specified batch of identifiers in a single vectorized query.
    /// </summary>
    /// <param name="ids">The ordered list of product identifiers to look up.</param>
    /// <param name="ct">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation, containing the matching product entities ordered by their first appearance in <paramref name="ids"/>.</returns>
    Task<IReadOnlyList<Product>> FindManyByIdsAsync(IReadOnlyList<Guid> ids, CancellationToken ct = default);

    /// <summary>
    /// Retrieves a paginated list of products matching the optional search filter.
    /// </summary>
    /// <param name="pagination">The pagination parameters specifying page number and page size.</param>
    /// <param name="search">The optional search term to filter products by name or description.</param>
    /// <param name="ct">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation, containing the requested page of products.</returns>
    Task<PagedList<Product>> GetPagedAsync(PaginationParameters pagination, string? search = null, CancellationToken ct = default);

    /// <summary>
    /// Persists a new product entity in the underlying data store.
    /// </summary>
    /// <param name="product">The product entity to add.</param>
    /// <param name="ct">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous save operation.</returns>
    Task AddAsync(Product product, CancellationToken ct = default);

    /// <summary>
    /// Persists a batch of new product entities in a single vectorized database round-trip.
    /// </summary>
    /// <param name="products">The validated product entities to insert.</param>
    /// <param name="ct">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous batch insert operation, containing the number of inserted rows.</returns>
    Task<int> AddBatchAsync(IReadOnlyList<Product> products, CancellationToken ct = default);

    /// <summary>
    /// Updates an existing product entity in the underlying data store.
    /// </summary>
    /// <param name="product">The product entity containing updated values.</param>
    /// <param name="ct">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous update operation.</returns>
    Task UpdateAsync(Product product, CancellationToken ct = default);

    /// <summary>
    /// Determines whether a product with the specified identifier exists in the data store.
    /// </summary>
    /// <param name="id">The unique identifier of the product to check.</param>
    /// <param name="ct">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation, containing <see langword="true"/> if the product exists; otherwise, <see langword="false"/>.</returns>
    Task<bool> ExistsAsync(Guid id, CancellationToken ct = default);
}
