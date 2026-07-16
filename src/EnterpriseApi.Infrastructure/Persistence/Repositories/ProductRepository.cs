using Dapper;
using EnterpriseApi.Application.Common.Interfaces;
using EnterpriseApi.Domain.Products;
using EricksonLopez.DapperExtensions.PostgreSQL.Pagination;
using EricksonLopez.SharedKernel.Pagination;
using Npgsql;

namespace EnterpriseApi.Infrastructure.Persistence.Repositories;

public sealed class ProductRepository(NpgsqlConnection connection) : IProductRepository
{
    public async Task<Product?> FindAsync(Guid id, CancellationToken ct = default)
    {
        var row = await connection.QuerySingleOrDefaultAsync(
            "SELECT * FROM products WHERE id = @Id AND deleted_at IS NULL",
            new { Id = id });

        return row is null ? null : MapToProduct(row);
    }

    public async Task<PagedList<Product>> GetPagedAsync(
        PaginationParameters pagination,
        string? search = null,
        CancellationToken ct = default)
    {
        var whereClause = search is not null
            ? "WHERE (name ILIKE @Search OR description ILIKE @Search) AND deleted_at IS NULL"
            : "WHERE deleted_at IS NULL";

        var param = new { Search = search is not null ? $"%{search}%" : null };

        return await connection.QueryPagedAsync<Product>(
            sql: $"SELECT * FROM products {whereClause} ORDER BY created_at DESC",
            countSql: $"SELECT COUNT(*) FROM products {whereClause}",
            pagination: pagination,
            param: param);
    }

    public async Task AddAsync(Product product, CancellationToken ct = default)
    {
        await connection.ExecuteAsync("""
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
            });
    }

    public async Task UpdateAsync(Product product, CancellationToken ct = default)
    {
        await connection.ExecuteAsync("""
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
            });
    }

    public async Task<bool> ExistsAsync(Guid id, CancellationToken ct = default)
    {
        var count = await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(1) FROM products WHERE id = @Id AND deleted_at IS NULL",
            new { Id = id });
        return count > 0;
    }

    private static Product MapToProduct(dynamic row)
    {
        // Dapper maps snake_case columns → use dynamic + explicit mapping
        var product = Product.Create(
            (string)row.name,
            (string)row.description,
            (decimal)row.price,
            (int)row.stock_quantity).Value;

        // Reflection-set for read-only properties populated from DB
        typeof(Product).GetProperty(nameof(Product.Id))!
            .SetValue(product, (Guid)row.id);
        typeof(Product).GetProperty(nameof(Product.IsActive))!
            .SetValue(product, (bool)row.is_active);
        return product;
    }
}
