using QuanITSoft.Hotel.Application.DTOs.Costs;
using QuanITSoft.Hotel.Core.Entities;

namespace QuanITSoft.Hotel.Application.Interfaces;

public interface ICostRepository
{
    Task<CostQueryResult> GetListAsync(
        DateTime fromDate,
        DateTime toDate,
        int typeId,
        string? keyword,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<Cost?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<int> AddAsync(Cost cost, CancellationToken cancellationToken = default);

    Task<bool> UpdateAsync(Cost cost, CancellationToken cancellationToken = default);

    Task<bool> SoftDeleteAsync(int id, string? modifiedBy, CancellationToken cancellationToken = default);
}
