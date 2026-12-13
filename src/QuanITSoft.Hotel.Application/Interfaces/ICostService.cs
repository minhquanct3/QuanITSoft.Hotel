using QuanITSoft.Hotel.Application.DTOs.Common;
using QuanITSoft.Hotel.Application.DTOs.Costs;

namespace QuanITSoft.Hotel.Application.Interfaces;

public interface ICostService
{
    Task<CostQueryResult> GetListAsync(
        DateTime fromDate,
        DateTime toDate,
        int typeId,
        string? keyword,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<CostItemDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<OperationResult> AddAsync(SaveCostRequest request, CancellationToken cancellationToken = default);

    Task<OperationResult> UpdateAsync(SaveCostRequest request, CancellationToken cancellationToken = default);

    Task<OperationResult> DeleteAsync(int id, string? actorUsername, CancellationToken cancellationToken = default);
}
