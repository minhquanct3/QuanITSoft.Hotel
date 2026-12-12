namespace QuanITSoft.Hotel.Application.DTOs.Rooms;

public sealed class RoomTypeDto
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public decimal FirstTime { get; set; }

    public decimal NextHour { get; set; }

    public decimal FullDay { get; set; }

    public decimal FullDayDoi { get; set; }

    public decimal SurchargeHour { get; set; }

    public decimal SurchargeHourDoi { get; set; }

    public int RoundingTime { get; set; }

    public string? Note { get; set; }

    public string FirstTimeText => FirstTime.ToString("N0");

    public string NextHourText => NextHour.ToString("N0");

    public string FullDayText => FullDay.ToString("N0");

    public string FullDayDoiText => FullDayDoi.ToString("N0");

    public string SurchargeHourText => SurchargeHour.ToString("N0");

    public string SurchargeHourDoiText => SurchargeHourDoi.ToString("N0");
}
