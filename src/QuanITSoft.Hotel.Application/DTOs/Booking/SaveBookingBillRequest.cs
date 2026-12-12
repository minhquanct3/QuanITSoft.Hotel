namespace QuanITSoft.Hotel.Application.DTOs.Booking;

public sealed class SaveBookingBillRequest
{
    public int BillId { get; set; }

    public int RoomId { get; set; }

    public DateTime DateInput { get; set; }

    public int TourId { get; set; }

    public int TypeRoomId { get; set; }

    public string? MotoNumber { get; set; }

    public decimal Total { get; set; }

    public decimal PhuThu { get; set; }

    public decimal SaleOff { get; set; }

    public decimal Paymen { get; set; }

    public decimal PrePaymen { get; set; }

    public decimal HasPaymen { get; set; }

    public string? Note { get; set; }

    public string? ActorUsername { get; set; }

    public List<BookingBillDetailDraftDto> Details { get; set; } = new();
}

public sealed record BookingOperationResult(
    bool Succeeded,
    string Message,
    int? BillId = null)
{
    public static BookingOperationResult Success(string message, int? billId = null) =>
        new(true, message, billId);

    public static BookingOperationResult Fail(string message) =>
        new(false, message, null);
}
