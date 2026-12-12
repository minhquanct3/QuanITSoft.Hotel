namespace QuanITSoft.Hotel.Application.DTOs.Booking;

public sealed class OpenRoomBillDto
{
    public int Id { get; set; }

    public int RoomId { get; set; }

    public string RoomName { get; set; } = string.Empty;

    public int RoomFType { get; set; } = 1;

    public int Status { get; set; }

    public int TourId { get; set; }

    public string Tour { get; set; } = string.Empty;

    public int TypeRoomId { get; set; } = 1;

    public string TypeRoomName { get; set; } = string.Empty;

    public DateTime DateInput { get; set; }

    public string? MotoNumber { get; set; }

    public decimal Total { get; set; }

    public decimal PhuThu { get; set; }

    public decimal SaleOff { get; set; }

    public decimal Paymen { get; set; }

    public decimal PrePaymen { get; set; }

    public decimal HasPaymen { get; set; }

    public string? Note { get; set; }

    public List<BookingBillDetailDraftDto> Details { get; set; } = new();
}
