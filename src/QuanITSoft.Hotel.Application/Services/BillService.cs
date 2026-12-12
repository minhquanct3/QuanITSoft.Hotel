using QuanITSoft.Hotel.Application.DTOs.Bills;
using QuanITSoft.Hotel.Application.Interfaces;

namespace QuanITSoft.Hotel.Application.Services;

public sealed class BillService : IBillService
{
    private readonly IBillRepository _billRepository;

    public BillService(IBillRepository billRepository)
    {
        ArgumentNullException.ThrowIfNull(billRepository);
        _billRepository = billRepository;
    }

    public Task<BillPaymentQueryResult> GetPaidBillsAsync(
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
        var trimmedKeyword = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim();

        return _billRepository.GetPaidBillsAsync(
            normalizedFrom,
            normalizedTo,
            trimmedKeyword,
            safePage,
            safePageSize,
            cancellationToken);
    }

    public Task<BillPaymentItemDto?> GetBillByIdAsync(
        int billId,
        CancellationToken cancellationToken = default)
    {
        if (billId <= 0)
        {
            return Task.FromResult<BillPaymentItemDto?>(null);
        }

        return _billRepository.GetBillByIdAsync(billId, cancellationToken);
    }
}
