using QuanITSoft.Hotel.Core.Entities;

namespace QuanITSoft.Hotel.Application.Interfaces;

public interface IProductRepository
{
    Task<IReadOnlyList<Unit>> GetUnitsAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Product>> GetListAsync(string? keyword, CancellationToken cancellationToken = default);

    Task<Product?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<bool> ExistsByNameAsync(string name, int? excludeId, CancellationToken cancellationToken = default);

    Task<int> AddAsync(Product product, CancellationToken cancellationToken = default);

    Task<bool> UpdateAsync(Product product, CancellationToken cancellationToken = default);

    Task<bool> SoftDeleteAsync(int id, string? modifiedBy, CancellationToken cancellationToken = default);
}
