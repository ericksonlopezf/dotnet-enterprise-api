// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using EnterpriseApi.Application.Common.Interfaces;
using EnterpriseApi.Domain.Products;
using EricksonLopez.Pagination;
using EricksonLopez.Pagination.Abstractions;

namespace EricksonLopez.EnterpriseApi.Showcase;

/// <summary>
/// Provides an in-memory, thread-safe implementation of <see cref="IProductRepository"/>
/// allowing standalone showcase execution without external database dependencies.
/// </summary>
public sealed class InMemoryProductRepository : IProductRepository
{
    private readonly ConcurrentDictionary<Guid, Product> _storage = new();

    /// <inheritdoc/>
    public Task<Product?> FindAsync(Guid id, CancellationToken ct = default)
    {
        _storage.TryGetValue(id, out var product);
        return Task.FromResult(product);
    }

    /// <inheritdoc/>
    public Task<IReadOnlyList<Product>> FindManyByIdsAsync(IReadOnlyList<Guid> ids, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(ids);
        if (ids.Count == 0)
        {
            return Task.FromResult<IReadOnlyList<Product>>(Array.Empty<Product>());
        }

        var seen = new HashSet<Guid>(ids.Count);
        var matched = new List<Product>(ids.Count);
        for (var i = 0; i < ids.Count; i++)
        {
            var id = ids[i];
            if (seen.Add(id) && _storage.TryGetValue(id, out var product))
            {
                matched.Add(product);
            }
        }

        return Task.FromResult<IReadOnlyList<Product>>(matched);
    }

    /// <inheritdoc/>
    public Task<PagedList<Product>> GetPagedAsync(
        PaginationParameters pagination,
        string? search = null,
        CancellationToken ct = default)
    {
        var query = _storage.Values.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(p =>
                p.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                p.Description.Contains(search, StringComparison.OrdinalIgnoreCase));
        }

        var allItems = query.OrderByDescending(p => p.CreatedAt).ToList();
        var totalCount = allItems.Count;

        var pagedItems = allItems
            .Skip((pagination.Page - 1) * pagination.PageSize)
            .Take(pagination.PageSize)
            .ToList();

        var pagedList = (PagedList<Product>)PagedList<Product>.WithCount(pagedItems, pagination, totalCount);
        return Task.FromResult(pagedList);
    }

    /// <inheritdoc/>
    public Task AddAsync(Product product, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(product);
        _storage[product.Id] = product;
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task<int> AddBatchAsync(IReadOnlyList<Product> products, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(products);
        for (var i = 0; i < products.Count; i++)
        {
            var product = products[i];
            ArgumentNullException.ThrowIfNull(product);
            _storage[product.Id] = product;
        }

        return Task.FromResult(products.Count);
    }

    /// <inheritdoc/>
    public Task UpdateAsync(Product product, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(product);
        _storage[product.Id] = product;
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task<bool> ExistsAsync(Guid id, CancellationToken ct = default)
    {
        return Task.FromResult(_storage.ContainsKey(id));
    }

    /// <summary>
    /// Clears all stored products.
    /// </summary>
    public void Clear()
    {
        _storage.Clear();
    }
}
