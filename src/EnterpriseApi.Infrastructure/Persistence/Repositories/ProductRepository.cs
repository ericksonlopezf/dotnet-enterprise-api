// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Dapper;
using EnterpriseApi.Application.Common.Interfaces;
using EnterpriseApi.Domain.Products;
using EricksonLopez.Pagination;
using EricksonLopez.Pagination.Abstractions;
using EricksonLopez.Transaction;
using Npgsql;

namespace EnterpriseApi.Infrastructure.Persistence.Repositories;

/// <summary>
/// Provides a PostgreSQL-backed repository for persisting and querying <see cref="Product"/> domain entities using Dapper.
/// </summary>
/// <remarks>
/// Automatically enlists commands in the ambient <see cref="ITransactionContext"/> managed by <see cref="ITransactionManager"/>
/// when an active transaction is present, falling back to the request-scoped <see cref="NpgsqlConnection"/> for non-transactional reads.
/// Read queries automatically exclude soft-deleted rows where <c>deleted_at</c> is not <see langword="null"/>.
/// Batch operations leverage PostgreSQL <c>UNNEST</c> array parameters to eliminate N+1 round-trips and dynamic SQL string concatenation.
/// </remarks>
/// <param name="connection">The fallback request-scoped PostgreSQL connection used when no ambient transaction is active.</param>
/// <param name="transactionManager">The optional transaction manager providing ambient <see cref="ITransactionContext"/> enlistment.</param>
public sealed class ProductRepository(
    NpgsqlConnection connection,
    ITransactionManager? transactionManager = null) : IProductRepository
{
    /// <summary>
    /// Queries PostgreSQL for a non-deleted product matching <paramref name="id"/> and reconstitutes the domain aggregate.
    /// </summary>
    /// <param name="id">The unique identifier of the product to retrieve.</param>
    /// <param name="ct">A token to monitor for cancellation requests during the asynchronous database query.</param>
    /// <returns>
    /// A <see cref="Task{TResult}"/> representing the asynchronous query. The result contains the reconstituted
    /// <see cref="Product"/> if a non-deleted row exists; otherwise, <see langword="null"/>.
    /// </returns>
    public async Task<Product?> FindAsync(Guid id, CancellationToken ct = default)
    {
        var (activeConnection, activeTransaction) = ResolveExecutionContext();
        var row = await activeConnection.QuerySingleOrDefaultAsync<ProductRow>(
            new CommandDefinition(
                "SELECT id, name, description, price, stock_quantity, is_active, created_at, updated_at FROM products WHERE id = @Id AND deleted_at IS NULL",
                new { Id = id },
                transaction: activeTransaction,
                cancellationToken: ct)).ConfigureAwait(false);

        return row is null ? null : MapToProduct(row);
    }

    /// <summary>
    /// Queries PostgreSQL for all non-deleted products matching <paramref name="ids"/> in a single vectorized <c>UNNEST</c> join, preserving first-seen caller order via <c>WITH ORDINALITY</c>.
    /// </summary>
    /// <param name="ids">The ordered list of product identifiers to retrieve.</param>
    /// <param name="ct">A token to monitor for cancellation requests during the asynchronous database query.</param>
    /// <returns>
    /// A <see cref="Task{TResult}"/> containing the reconstituted <see cref="Product"/> aggregates ordered by their first appearance in <paramref name="ids"/>.
    /// </returns>
    public async Task<IReadOnlyList<Product>> FindManyByIdsAsync(IReadOnlyList<Guid> ids, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(ids);
        if (ids.Count == 0)
        {
            return Array.Empty<Product>();
        }

        var seen = new HashSet<Guid>(ids.Count);
        var uniqueOrderedIds = new List<Guid>(ids.Count);
        for (var i = 0; i < ids.Count; i++)
        {
            var id = ids[i];
            if (seen.Add(id))
            {
                uniqueOrderedIds.Add(id);
            }
        }

        const string sql = """
            SELECT p.id, p.name, p.description, p.price, p.stock_quantity, p.is_active, p.created_at, p.updated_at
            FROM products AS p
            INNER JOIN UNNEST(@Ids) WITH ORDINALITY AS u(id, ord) ON p.id = u.id
            WHERE p.deleted_at IS NULL
            ORDER BY u.ord
            """;

        var (activeConnection, activeTransaction) = ResolveExecutionContext();
        var rows = await activeConnection.QueryAsync<ProductRow>(
            new CommandDefinition(
                sql,
                new { Ids = uniqueOrderedIds.ToArray() },
                transaction: activeTransaction,
                cancellationToken: ct)).ConfigureAwait(false);

        return rows.Select(MapToProduct).ToList();
    }

    /// <summary>
    /// Queries PostgreSQL for a paginated list of non-deleted products ordered by descending creation timestamp.
    /// </summary>
    /// <param name="pagination">The 1-based page number and page size bounds used for <c>LIMIT</c> and <c>OFFSET</c>.</param>
    /// <param name="search">
    /// An optional substring filter matched case-insensitively (<c>ILIKE</c>) against product <c>name</c> and <c>description</c>.
    /// </param>
    /// <param name="ct">A token to monitor for cancellation requests during the asynchronous database queries.</param>
    /// <returns>
    /// A <see cref="Task{TResult}"/> representing the asynchronous query. The result contains a <see cref="PagedList{T}"/>
    /// of reconstituted <see cref="Product"/> entities along with the total matching row count.
    /// </returns>
    public async Task<PagedList<Product>> GetPagedAsync(
        PaginationParameters pagination,
        string? search = null,
        CancellationToken ct = default)
    {
        var whereClause = search is not null
            ? "WHERE (name ILIKE @Search OR description ILIKE @Search) AND deleted_at IS NULL"
            : "WHERE deleted_at IS NULL";

        var offset = (pagination.Page - 1) * pagination.PageSize;
        var param = new { Search = search is not null ? $"%{search}%" : null, Offset = offset, Limit = pagination.PageSize };

        var (activeConnection, activeTransaction) = ResolveExecutionContext();
        var count = await activeConnection.ExecuteScalarAsync<int>(
            new CommandDefinition($"SELECT COUNT(*) FROM products {whereClause}", param, transaction: activeTransaction, cancellationToken: ct)).ConfigureAwait(false);

        var rows = await activeConnection.QueryAsync<ProductRow>(
            new CommandDefinition(
                $"SELECT id, name, description, price, stock_quantity, is_active, created_at, updated_at FROM products {whereClause} ORDER BY created_at DESC LIMIT @Limit OFFSET @Offset",
                param,
                transaction: activeTransaction,
                cancellationToken: ct)).ConfigureAwait(false);

        var products = rows.Select(MapToProduct).ToList();
        return PagedList<Product>.WithCount(products, pagination, count);
    }

    /// <summary>
    /// Inserts a new <see cref="Product"/> record into the PostgreSQL <c>products</c> table.
    /// </summary>
    /// <param name="product">The product entity whose state is persisted.</param>
    /// <param name="ct">A token to monitor for cancellation requests during the asynchronous command.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous insert operation.</returns>
    public async Task AddAsync(Product product, CancellationToken ct = default)
    {
        var (activeConnection, activeTransaction) = ResolveExecutionContext();
        await activeConnection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO products (id, name, description, price, stock_quantity, is_active, created_at)
            VALUES (@Id, @Name, @Description, @Price, @StockQuantity, @IsActive, @CreatedAt)
            """,
            new
            {
                product.Id,
                product.Name,
                product.Description,
                product.Price,
                product.StockQuantity,
                product.IsActive,
                product.CreatedAt
            },
            transaction: activeTransaction,
            cancellationToken: ct)).ConfigureAwait(false);
    }

    /// <summary>
    /// Inserts a batch of <see cref="Product"/> aggregates into PostgreSQL in a single round-trip using vectorized <c>UNNEST</c> array parameters.
    /// </summary>
    /// <param name="products">The validated product aggregates to persist.</param>
    /// <param name="ct">A token to monitor for cancellation requests during the asynchronous command.</param>
    /// <returns>A <see cref="Task{TResult}"/> containing the number of inserted rows.</returns>
    public async Task<int> AddBatchAsync(IReadOnlyList<Product> products, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(products);
        if (products.Count == 0)
        {
            return 0;
        }

        var count = products.Count;
        var ids = new Guid[count];
        var names = new string[count];
        var descriptions = new string[count];
        var prices = new decimal[count];
        var stockQuantities = new int[count];
        var isActives = new bool[count];
        var createdAts = new DateTime[count];

        for (var i = 0; i < count; i++)
        {
            var product = products[i];
            ArgumentNullException.ThrowIfNull(product);

            ids[i] = product.Id;
            names[i] = product.Name;
            descriptions[i] = product.Description;
            prices[i] = product.Price;
            stockQuantities[i] = product.StockQuantity;
            isActives[i] = product.IsActive;
            createdAts[i] = product.CreatedAt.Kind switch
            {
                DateTimeKind.Utc => product.CreatedAt,
                DateTimeKind.Local => product.CreatedAt.ToUniversalTime(),
                _ => DateTime.SpecifyKind(product.CreatedAt, DateTimeKind.Utc)
            };
        }

        const string sql = """
            INSERT INTO products (id, name, description, price, stock_quantity, is_active, created_at)
            SELECT u.id, u.name, u.description, u.price, u.stock_quantity, u.is_active, u.created_at
            FROM UNNEST(@Ids, @Names, @Descriptions, @Prices, @StockQuantities, @IsActives, @CreatedAts)
                AS u(id, name, description, price, stock_quantity, is_active, created_at)
            """;

        var (activeConnection, activeTransaction) = ResolveExecutionContext();
        return await activeConnection.ExecuteAsync(new CommandDefinition(
            sql,
            new
            {
                Ids = ids,
                Names = names,
                Descriptions = descriptions,
                Prices = prices,
                StockQuantities = stockQuantities,
                IsActives = isActives,
                CreatedAts = createdAts
            },
            transaction: activeTransaction,
            cancellationToken: ct)).ConfigureAwait(false);
    }

    /// <summary>
    /// Updates mutable fields of an existing <see cref="Product"/> record in PostgreSQL and stamps <c>updated_at</c> with the current UTC time.
    /// </summary>
    /// <param name="product">The product entity containing updated values.</param>
    /// <param name="ct">A token to monitor for cancellation requests during the asynchronous command.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous update operation.</returns>
    public async Task UpdateAsync(Product product, CancellationToken ct = default)
    {
        var (activeConnection, activeTransaction) = ResolveExecutionContext();
        await activeConnection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE products
            SET name = @Name, description = @Description, price = @Price,
                stock_quantity = @StockQuantity, is_active = @IsActive, updated_at = @UpdatedAt
            WHERE id = @Id
            """,
            new
            {
                product.Id,
                product.Name,
                product.Description,
                product.Price,
                product.StockQuantity,
                product.IsActive,
                UpdatedAt = DateTime.UtcNow
            },
            transaction: activeTransaction,
            cancellationToken: ct)).ConfigureAwait(false);
    }

    /// <summary>
    /// Determines whether a non-deleted product record with the specified identifier exists in PostgreSQL.
    /// </summary>
    /// <param name="id">The unique identifier of the product to check.</param>
    /// <param name="ct">A token to monitor for cancellation requests during the asynchronous query.</param>
    /// <returns>
    /// A <see cref="Task{TResult}"/> representing the asynchronous query. The result is <see langword="true"/>
    /// if a matching non-deleted row exists; otherwise, <see langword="false"/>.
    /// </returns>
    public async Task<bool> ExistsAsync(Guid id, CancellationToken ct = default)
    {
        var (activeConnection, activeTransaction) = ResolveExecutionContext();
        var count = await activeConnection.ExecuteScalarAsync<int>(
            new CommandDefinition(
                "SELECT COUNT(1) FROM products WHERE id = @Id AND deleted_at IS NULL",
                new { Id = id },
                transaction: activeTransaction,
                cancellationToken: ct)).ConfigureAwait(false);
        return count > 0;
    }

    private (DbConnection Connection, DbTransaction? Transaction) ResolveExecutionContext()
    {
        var ambient = transactionManager?.CurrentContext;
        if (ambient is not null && ambient.State == TransactionState.Active)
        {
            return (ambient.Connection, ambient.Transaction);
        }

        return (connection, null);
    }

    private static Product MapToProduct(ProductRow row)
    {
        return Product.Reconstitute(
            row.id,
            row.name,
            row.description,
            row.price,
            row.stock_quantity,
            row.is_active,
            row.created_at,
            row.updated_at);
    }

    private sealed record ProductRow(
        Guid id,
        string name,
        string description,
        decimal price,
        int stock_quantity,
        bool is_active,
        DateTime created_at,
        DateTime? updated_at);
}
