namespace QuanITSoft.Hotel.Application.DTOs.Bills;

public sealed record BillDetailItemDto(
    long Id,
    int BillId,
    int? ProductId,
    string ProductName,
    string? UnitName,
    decimal PriceOutput,
    decimal Qty,
    decimal Total,
    string? Note)
{
    public string QtyText => Qty % 1 == 0 ? ((long)Qty).ToString("N0") : Qty.ToString("N2");

    public string PriceOutputText => PriceOutput.ToString("N0");

    public string TotalText => Total.ToString("N0");
}
