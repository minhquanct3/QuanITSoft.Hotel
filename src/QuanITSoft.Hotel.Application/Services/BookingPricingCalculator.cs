using QuanITSoft.Hotel.Application.DTOs.Booking;
using QuanITSoft.Hotel.Core.Entities;

namespace QuanITSoft.Hotel.Application.Services;

/// <summary>
/// Công thức tính tiền giờ và qua đêm bám sát nghiệp vụ Nhà Nghỉ Lê Vân.
/// Độc lập hoàn toàn với Database để có thể tái sử dụng cho cả Desktop và Web.ok
/// </summary>
public static class BookingPricingCalculator
{
    public const decimal TotalSingleCap = 250_000m;
    public const decimal TotalDoubleCap = 400_000m;
    public const decimal FirstHourDoubleRate = 100_000m;
    public const decimal After5HoursSingleRate = 10_000m;
    public const decimal After5HoursDoubleRate = 15_000m;
    public const int OvernightCheckInMilestoneHour = 21; // 21h tối
    public const int OvernightCheckOutMilestoneHour = 9; // 9h sáng
    public const int MaxCancelMinutes = 15;

    public static BookingBillDetailDraftDto CalculateOvernightCheckInItem(
        Room room,
        RoomType roomType,
        DateTime dateInput,
        Product hourlyProduct)
    {
        var hourInput = dateInput.Hour;
        var remainingMinutes = 60 - dateInput.Minute;
        if (remainingMinutes < roomType.RoundingTime)
        {
            hourInput++;
        }

        if (hourInput == 24)
        {
            hourInput = 0;
        }

        var earlyHours = 0;
        if (hourInput != 0)
        {
            earlyHours = OvernightCheckInMilestoneHour - hourInput;
            if (earlyHours < 0)
            {
                earlyHours = 0;
            }
        }

        var earlySurcharge = earlyHours <= 0
            ? 0m
            : (room.FType == 2
                ? earlyHours * roomType.SurchargeHourDoi
                : earlyHours * roomType.SurchargeHour);

        decimal amount;
        string note;

        if (room.FType == 2)
        {
            amount = roomType.FullDayDoi + earlySurcharge;
            if (amount > TotalDoubleCap)
            {
                amount = TotalDoubleCap;
            }

            note = "Thu tiền Qua đêm phòng Đôi khi nhận phòng";
        }
        else
        {
            amount = roomType.FullDay + earlySurcharge;
            if (amount > TotalSingleCap)
            {
                amount = TotalSingleCap;
            }

            note = "Thu tiền Qua đêm phòng Đơn khi nhận phòng";
        }

        return new BookingBillDetailDraftDto
        {
            ProductId = hourlyProduct.Id,
            ProductName = hourlyProduct.Name,
            Qty = 1,
            UnitName = hourlyProduct.UnitName,
            PriceOutput = amount,
            Total = amount,
            Note = note,
            FType = 0
        };
    }

    public static (string RealTime, int TotalTime, List<BookingBillDetailDraftDto> FinalDetails) CalculateHourlyCheckout(
        Room room,
        RoomType roomType,
        DateTime dateInput,
        DateTime dateOutput,
        IReadOnlyList<BookingBillDetailDraftDto> existingDetails,
        Product hourlyProduct)
    {
        var details = existingDetails.Select(CloneDraft).ToList();

        var totalHours = Math.Max(0, (int)(dateOutput - dateInput).TotalHours);
        var totalDays = totalHours / 24;

        var house = totalDays > 0
            ? totalHours - totalDays * 24
            : dateOutput.Hour - dateInput.Hour;

        if (house < 0)
        {
            house += 24;
        }

        var minutes = dateOutput.Minute - dateInput.Minute;
        if (minutes < 0)
        {
            house--;
            minutes += 60;
        }

        if (house < 0)
        {
            house = 0;
        }

        var realTime = $"{house}h:{minutes}p";
        if (minutes > roomType.RoundingTime)
        {
            house++;
        }

        var hasHourlyCharge = details.Any(d => d.ProductId == hourlyProduct.Id);
        if (!hasHourlyCharge)
        {
            var isDouble = room.FType == 2;
            var dayCap = isDouble ? TotalDoubleCap : TotalSingleCap;
            var hourlyNextRate = isDouble ? roomType.SurchargeHourDoi : roomType.NextHour;

            if (totalDays >= 1)
            {
                details.Add(new BookingBillDetailDraftDto
                {
                    ProductId = hourlyProduct.Id,
                    ProductName = "Tiền giờ ngày",
                    Qty = totalDays,
                    UnitName = hourlyProduct.UnitName,
                    PriceOutput = dayCap,
                    Total = totalDays * dayCap,
                    Note = "Thuê qua ngày",
                    FType = 1
                });
            }

            // 1 giờ đầu
            var firstHourRate = isDouble ? FirstHourDoubleRate : roomType.FirstTime;
            details.Add(new BookingBillDetailDraftDto
            {
                ProductId = hourlyProduct.Id,
                ProductName = hourlyProduct.Name,
                Qty = 1,
                UnitName = hourlyProduct.UnitName,
                PriceOutput = firstHourRate,
                Total = firstHourRate,
                Note = isDouble
                    ? $"1 giờ đầu phòng Đôi, giá {firstHourRate:N0}"
                    : $"1 giờ đầu phòng Đơn, giá {firstHourRate:N0}",
                FType = 0
            });

            if (house is >= 2 and <= 5)
            {
                var extraHours = house - 1;
                details.Add(new BookingBillDetailDraftDto
                {
                    ProductId = hourlyProduct.Id,
                    ProductName = hourlyProduct.Name,
                    Qty = extraHours,
                    UnitName = hourlyProduct.UnitName,
                    PriceOutput = hourlyNextRate,
                    Total = hourlyNextRate * extraHours,
                    Note = isDouble
                        ? $"Quá giờ {extraHours} tiếng phòng Đôi, giá {hourlyNextRate:N0}/1 tiếng"
                        : $"Quá giờ {extraHours} tiếng phòng Đơn, giá {hourlyNextRate:N0}/1 tiếng",
                    FType = 0
                });
            }
            else if (house > 5)
            {
                // 3 tiếng tiếp theo (giờ 2 -> 5)
                details.Add(new BookingBillDetailDraftDto
                {
                    ProductId = hourlyProduct.Id,
                    ProductName = hourlyProduct.Name,
                    Qty = 3,
                    UnitName = hourlyProduct.UnitName,
                    PriceOutput = hourlyNextRate,
                    Total = hourlyNextRate * 3,
                    Note = isDouble
                        ? $"Quá giờ 3 tiếng phòng Đôi, giá {hourlyNextRate:N0}/1 tiếng"
                        : $"Quá giờ 3 tiếng phòng Đơn, giá {hourlyNextRate:N0}/1 tiếng",
                    FType = 0
                });

                var totalUpTo5Hours = GetFirstDayHourlyTotal(details, hourlyProduct.Id);
                var extraAfter5 = house - 5;
                var after5Rate = isDouble ? After5HoursDoubleRate : After5HoursSingleRate;
                var after5Total = after5Rate * extraAfter5;

                if (totalUpTo5Hours + after5Total > dayCap)
                {
                    after5Total = Math.Max(0m, dayCap - totalUpTo5Hours);
                }

                details.Add(new BookingBillDetailDraftDto
                {
                    ProductId = hourlyProduct.Id,
                    ProductName = hourlyProduct.Name,
                    Qty = extraAfter5,
                    UnitName = hourlyProduct.UnitName,
                    PriceOutput = after5Rate,
                    Total = after5Total,
                    Note = $"Quá giờ {extraAfter5} tiếng, giá {after5Rate:N0}/1 tiếng",
                    FType = 0
                });
            }
        }

        return (realTime, house, details);
    }

    public static (string RealTime, int TotalTime, List<BookingBillDetailDraftDto> FinalDetails) CalculateOvernightCheckout(
        Room room,
        RoomType roomType,
        DateTime dateInput,
        DateTime dateOutput,
        IReadOnlyList<BookingBillDetailDraftDto> existingDetails,
        Product hourlyProduct)
    {
        var details = existingDetails.Select(CloneDraft).ToList();

        var isDouble = room.FType == 2;
        var dayCap = isDouble ? TotalDoubleCap : TotalSingleCap;
        var surchargeRate = isDouble ? roomType.SurchargeHourDoi : roomType.SurchargeHour;

        // Mốc trả phòng 9h sáng ngày hôm sau
        var checkoutMilestone = dateInput.Date.AddDays(1).AddHours(OvernightCheckOutMilestoneHour);
        var hoursPastMilestone = (int)(dateOutput - checkoutMilestone).TotalHours;
        var extraFullDays = hoursPastMilestone > 0 ? hoursPastMilestone / 24 : 0;

        var hourOutput = dateOutput.Hour;
        if (dateOutput.Minute > roomType.RoundingTime)
        {
            hourOutput++;
        }

        var lateHours = dateInput.Date == dateOutput.Date
            ? 0
            : Math.Max(0, hourOutput - OvernightCheckOutMilestoneHour);

        var realTime = $"{lateHours}h";

        if (lateHours > 0)
        {
            var existingDay1Hourly = GetFirstDayHourlyTotal(details, hourlyProduct.Id);
            var lateTotal = surchargeRate * lateHours;
            if (existingDay1Hourly + lateTotal > dayCap)
            {
                lateTotal = Math.Max(0m, dayCap - existingDay1Hourly);
            }

            details.Add(new BookingBillDetailDraftDto
            {
                ProductId = hourlyProduct.Id,
                ProductName = hourlyProduct.Name,
                Qty = lateHours,
                UnitName = hourlyProduct.UnitName,
                PriceOutput = surchargeRate,
                Total = lateTotal,
                Note = $"Trả phòng trễ {lateHours} tiếng, giá {surchargeRate:N0}/1 tiếng",
                FType = 0
            });
        }

        if (extraFullDays >= 1)
        {
            details.Add(new BookingBillDetailDraftDto
            {
                ProductId = hourlyProduct.Id,
                ProductName = "Tiền giờ ngày",
                Qty = extraFullDays,
                UnitName = hourlyProduct.UnitName,
                PriceOutput = dayCap,
                Total = extraFullDays * dayCap,
                Note = "Thuê qua ngày",
                FType = 1
            });
        }

        return (realTime, lateHours, details);
    }

    public static bool CanCancelWithinWindow(DateTime dateInput, DateTime now)
    {
        var elapsed = now - dateInput;
        return elapsed.TotalMinutes <= MaxCancelMinutes;
    }

    private static decimal GetFirstDayHourlyTotal(IEnumerable<BookingBillDetailDraftDto> details, int hourlyProductId)
    {
        return details
            .Where(d => d.ProductId == hourlyProductId && d.FType == 0)
            .Sum(d => d.Total);
    }

    private static BookingBillDetailDraftDto CloneDraft(BookingBillDetailDraftDto src) => new()
    {
        ProductId = src.ProductId,
        ProductName = src.ProductName,
        UnitName = src.UnitName,
        PriceOutput = src.PriceOutput,
        Qty = src.Qty,
        Total = src.Total,
        Note = src.Note,
        FType = src.FType
    };
}
