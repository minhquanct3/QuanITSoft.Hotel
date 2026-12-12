using QuanITSoft.Hotel.Application.DTOs.Common;
using QuanITSoft.Hotel.Application.DTOs.Products;

namespace QuanITSoft.Hotel.Application.Interfaces;

public interface IProductService
{
    Task<IReadOnlyList<UnitOptionDto>> GetUnitsAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProductItemDto>> GetListAsync(string? keyword, CancellationToken cancellationToken = default);

    Task<OperationResult> AddAsync(SaveProductRequest request, CancellationToken cancellationToken = default);

    Task<OperationResult> UpdateAsync(SaveProductRequest request, CancellationToken cancellationToken = default);

    Task<OperationResult> DeleteAsync(int id, string? actorUsername, CancellationToken cancellationToken = default);
}
