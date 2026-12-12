namespace QuanITSoft.Hotel.Core.Entities;

public sealed class RoomType
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public decimal FirstTime { get; set; }

    public decimal NextHour { get; set; }

    public decimal FullDay { get; set; }

    public decimal FullDayDoi { get; set; }

    public decimal SurchargeHour { get; set; }

    public decimal SurchargeHourDoi { get; set; }

    public int RoundingTime { get; set; } = 15;

    public string? Note { get; set; }

    public bool IsCancel { get; set; }
}
