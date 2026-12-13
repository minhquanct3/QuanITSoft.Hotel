using QuanITSoft.Hotel.Application.DTOs.Booking;
using QuanITSoft.Hotel.Application.Services;
using QuanITSoft.Hotel.Core.Entities;

Console.OutputEncoding = System.Text.Encoding.UTF8;

Console.WriteLine("=== KIỂM TRA CÔNG THỨC TÍNH TIỀN GIỜ THEO NextHour ===");

var hourlyProduct = new Product { Id = 1, Name = "Tiền giờ", UnitName = "Giờ" };
var singleRoom = new Room { Id = 1, Name = "L1P1", FType = 1 };

var airConType = new RoomType
{
    Id = 1,
    Name = "Phòng Lạnh",
    FirstTime = 80_000m,
    NextHour = 20_000m,
    FullDay = 120_000m,
    FullDayDoi = 250_000m,
    SurchargeHour = 20_000m,
    SurchargeHourDoi = 25_000m,
    RoundingTime = 31
};

var fanType = new RoomType
{
    Id = 2,
    Name = "Phòng Quạt",
    FirstTime = 80_000m,
    NextHour = 10_000m,
    FullDay = 110_000m,
    FullDayDoi = 250_000m,
    SurchargeHour = 20_000m,
    SurchargeHourDoi = 25_000m,
    RoundingTime = 31
};

var checkIn = new DateTime(2026, 12, 13, 10, 0, 0);
var checkOut3h = new DateTime(2026, 12, 13, 13, 0, 0);

var (_, _, airConDetails) = BookingPricingCalculator.CalculateHourlyCheckout(
    singleRoom, airConType, checkIn, checkOut3h, Array.Empty<BookingBillDetailDraftDto>(), hourlyProduct);
var airConTotal = airConDetails.Sum(d => d.Total);

var (_, _, fanDetails) = BookingPricingCalculator.CalculateHourlyCheckout(
    singleRoom, fanType, checkIn, checkOut3h, Array.Empty<BookingBillDetailDraftDto>(), hourlyProduct);
var fanTotal = fanDetails.Sum(d => d.Total);

Console.WriteLine($"Thuê 3 tiếng Phòng Lạnh (80k + 2*20k): {airConTotal:N0} đ");
Console.WriteLine($"Thuê 3 tiếng Phòng Quạt (80k + 2*10k): {fanTotal:N0} đ");

if (airConTotal != 120_000m || fanTotal != 100_000m)
{
    Console.Error.WriteLine("KIỂM TRA CÔNG THỨC THẤT BẠI!");
    return 1;
}

Console.WriteLine("KẾT QUẢ: Công thức tính giờ tiếp theo theo NextHour chính xác!");
return 0;
