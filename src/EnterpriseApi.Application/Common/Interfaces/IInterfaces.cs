using EnterpriseApi.Domain.Products;
using EricksonLopez.SharedKernel.Pagination;
using EricksonLopez.SharedKernel.Results;

namespace EnterpriseApi.Application.Common.Interfaces;

public interface IProductRepository
{
    Task<Product?> FindAsync(Guid id, CancellationToken ct = default);
    Task<PagedList<Product>> GetPagedAsync(PaginationParameters pagination, string? search = null, CancellationToken ct = default);
    Task AddAsync(Product product, CancellationToken ct = default);
    Task UpdateAsync(Product product, CancellationToken ct = default);
    Task<bool> ExistsAsync(Guid id, CancellationToken ct = default);
}

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}

public interface ICurrentUser
{
    Guid? UserId { get; }
    string? Email { get; }
    bool IsAuthenticated { get; }
}

public interface IJwtTokenService
{
    string GenerateAccessToken(Guid userId, string email, IEnumerable<string> roles);
    string GenerateRefreshToken();
}
