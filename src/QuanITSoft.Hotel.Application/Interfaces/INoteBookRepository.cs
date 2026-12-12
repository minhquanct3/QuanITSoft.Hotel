using QuanITSoft.Hotel.Application.DTOs.StayBook;

namespace QuanITSoft.Hotel.Application.Interfaces;

public interface INoteBookRepository
{
    Task<StayBookQueryResult> GetListAsync(
        DateTime fromDate,
        DateTime toDate,
        string? keyword,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<StayBookItemDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<bool> UpdateAsync(UpdateStayBookRequest request, CancellationToken cancellationToken = default);
}
