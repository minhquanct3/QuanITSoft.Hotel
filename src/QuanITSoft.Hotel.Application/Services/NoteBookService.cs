using QuanITSoft.Hotel.Application.DTOs.Common;
using QuanITSoft.Hotel.Application.DTOs.StayBook;
using QuanITSoft.Hotel.Application.Interfaces;

namespace QuanITSoft.Hotel.Application.Services;

public sealed class NoteBookService : INoteBookService
{
    private readonly INoteBookRepository _repository;

    public NoteBookService(INoteBookRepository repository)
    {
        ArgumentNullException.ThrowIfNull(repository);
        _repository = repository;
    }

    public Task<StayBookQueryResult> GetListAsync(
        DateTime fromDate,
        DateTime toDate,
        string? keyword,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var normalizedFrom = fromDate.Date;
        var normalizedTo = toDate.Date;

        if (normalizedFrom > normalizedTo)
        {
            (normalizedFrom, normalizedTo) = (normalizedTo, normalizedFrom);
        }

        var safePage = page < 1 ? 1 : page;
        var safePageSize = pageSize is < 1 or > 200 ? 10 : pageSize;
        var trimmed = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim();

        return _repository.GetListAsync(
            normalizedFrom,
            normalizedTo,
            trimmed,
            safePage,
            safePageSize,
            cancellationToken);
    }

    public Task<StayBookItemDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            return Task.FromResult<StayBookItemDto?>(null);
        }

        return _repository.GetByIdAsync(id, cancellationToken);
    }

    public async Task<OperationResult> UpdateAsync(
        UpdateStayBookRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.Id <= 0)
        {
            return OperationResult.Fail("Bản ghi sổ lưu trú không hợp lệ.");
        }

        var cleaned = request with
        {
            CusName = TrimOrNull(request.CusName),
            Sex = TrimOrNull(request.Sex),
            Born = TrimOrNull(request.Born),
            Nationality = TrimOrNull(request.Nationality),
            CardNumber = TrimOrNull(request.CardNumber),
            Address = TrimOrNull(request.Address),
            Note = TrimOrNull(request.Note)
        };

        var updated = await _repository.UpdateAsync(cleaned, cancellationToken).ConfigureAwait(false);
        return updated
            ? OperationResult.Success("Cập nhật thông tin sổ lưu trú thành công.")
            : OperationResult.Fail("Cập nhật thông tin sổ lưu trú thất bại.");
    }

    private static string? TrimOrNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
