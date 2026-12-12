using QuanITSoft.Hotel.Core.Enums;

namespace QuanITSoft.Hotel.Application.DTOs.Bills;

public sealed class BillPaymentItemDto
{
    public int Stt { get; set; }

    public int Id { get; set; }

    public int RoomId { get; set; }

    public string RoomName { get; set; } = string.Empty;

    public string? MotoNumber { get; set; }

    public DateTime? DateInput { get; set; }

    public DateTime? DateOutput { get; set; }

    public string? RealTime { get; set; }

    public int TotalTime { get; set; }

    public decimal Total { get; set; }

    public decimal PhuThu { get; set; }

    public decimal SaleOff { get; set; }

    public decimal Paymen { get; set; }

    public decimal PrePaymen { get; set; }

    public decimal HasPaymen { get; set; }

    public string? Note { get; set; }

    public int TourId { get; set; }

    public string Tour { get; set; } = string.Empty;

    public int TypeRoomId { get; set; }

    public string TypeRoomName { get; set; } = string.Empty;

    public BillStatus Status { get; set; }

    public List<BillDetailItemDto> Details { get; set; } = new();

    public bool HasMotoNumber => !string.IsNullOrWhiteSpace(MotoNumber);

    public bool HasRealTime => !string.IsNullOrWhiteSpace(RealTime);

    public bool HasNote => !string.IsNullOrWhiteSpace(Note);

    public bool IsPaid => Status == BillStatus.Paid;

    public string DateInputText => DateInput?.ToString("dd/MM/yyyy HH:mm") ?? "-";

    public string DateOutputText => DateOutput?.ToString("dd/MM/yyyy HH:mm") ?? "-";

    public string TotalText => $"{Total:N0} đ";

    public string PhuThuText => $"{PhuThu:N0} đ";

    public string SaleOffText => $"{SaleOff:N0} đ";

    public string PaymenText => $"{Paymen:N0} đ";

    public string PrePaymenText => $"{PrePaymen:N0} đ";

    public string HasPaymenText => $"{HasPaymen:N0} đ";
}
