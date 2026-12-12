namespace QuanITSoft.Hotel.Application.DTOs.Booking;

public sealed class BookingRoomCardDto
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>0 = Phòng trống, 1 = Đang có khách.</summary>
    public int Status { get; set; }

    /// <summary>1 = Phòng đơn, 2 = Phòng đôi.</summary>
    public int FType { get; set; } = 1;

    public string? Note { get; set; }

    public int? OpenBillId { get; set; }

    public string? Tour { get; set; }

    public string? TypeRoomName { get; set; }

    public DateTime? DateInput { get; set; }

    public string? MotoNumber { get; set; }

    public bool IsOccupied => Status == 1;

    public bool IsDoubleRoom => FType == 2;

    public string RoomCategoryBadge => FType == 2 ? "Đôi" : "Đơn";

    public string CheckInTimeText => DateInput?.ToString("dd/MM HH:mm") ?? string.Empty;

    public string StatusSummaryText => IsOccupied
        ? (string.IsNullOrWhiteSpace(Tour) ? "Đang có khách" : Tour)
        : "(phòng trống)";
}
