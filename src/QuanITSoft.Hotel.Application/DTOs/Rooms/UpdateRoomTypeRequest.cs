namespace QuanITSoft.Hotel.Application.DTOs.Rooms;

public sealed record UpdateRoomTypeRequest(
    int Id,
    decimal FirstTime,
    decimal NextHour,
    decimal FullDay,
    decimal FullDayDoi,
    decimal SurchargeHour,
    decimal SurchargeHourDoi,
    int RoundingTime,
    string? Note);
