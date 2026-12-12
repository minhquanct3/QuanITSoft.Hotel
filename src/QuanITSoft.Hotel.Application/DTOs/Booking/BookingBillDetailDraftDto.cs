namespace QuanITSoft.Hotel.Application.DTOs.Booking;

public sealed class BookingBillDetailDraftDto
{
    public int? ProductId { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public string? UnitName { get; set; }

    public decimal PriceOutput { get; set; }

    public decimal Qty { get; set; }

    public decimal Total { get; set; }

    public string? Note { get; set; }

    /// <summary>0 = tiền giờ/đêm ngày đầu hoặc dịch vụ, 1 = tiền ngày thêm.</summary>
    public int FType { get; set; }
}
