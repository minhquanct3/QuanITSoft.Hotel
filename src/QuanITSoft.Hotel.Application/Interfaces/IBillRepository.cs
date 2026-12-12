using QuanITSoft.Hotel.Application.DTOs.Bills;

namespace QuanITSoft.Hotel.Application.Interfaces;

public interface IBillRepository
{
    Task<BillPaymentQueryResult> GetPaidBillsAsync(
        DateTime fromDate,
        DateTime toDate,
        string? keyword,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<BillPaymentItemDto?> GetBillByIdAsync(
        int billId,
        CancellationToken cancellationToken = default);
}
