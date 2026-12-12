namespace QuanITSoft.Hotel.Application.DTOs.Bills;

public sealed record BillPaymentQueryResult(
    IReadOnlyList<BillPaymentItemDto> Items,
    int TotalCount,
    decimal TotalRevenue,
    int Page,
    int PageSize)
{
    public int TotalPages => TotalCount <= 0 ? 1 : (int)Math.Ceiling((double)TotalCount / PageSize);
}
