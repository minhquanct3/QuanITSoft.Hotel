namespace QuanITSoft.Hotel.Application.DTOs.Rooms;

public sealed record SaveRoomRequest(
    int Id,
    string Name,
    int FType,
    string? Note,
    string? ActorUsername);
