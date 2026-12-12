namespace QuanITSoft.Hotel.Application.DTOs.Booking;

public sealed class BookingProductOptionDto
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public decimal PriceOutput { get; set; }

    public string UnitName { get; set; } = string.Empty;

    public string PriceOutputText => $"{PriceOutput:N0} đ";
}
