namespace QuanITSoft.Hotel.Application.DTOs.Rooms;

public sealed class RoomItemDto
{
    public int Id { get; set; }

    public int AreaId { get; set; } = 1;

    public string Name { get; set; } = string.Empty;

    public string? Note { get; set; }

    /// <summary>0 = Phòng trống, 1 = Đang có khách.</summary>
    public int Status { get; set; }

    public int Finish { get; set; }

    public bool IsCancel { get; set; }

    /// <summary>1 = Phòng đơn, 2 = Phòng đôi.</summary>
    public int FType { get; set; } = 1;

    public string RoomCategoryText => FType == 2 ? "Phòng đôi" : "Phòng đơn";

    public bool IsDoubleRoom => FType == 2;

    public string OccupancyStatusText => Status == 0 ? "Phòng trống" : "Đang có khách";

    public bool IsAvailable => Status == 0;

    public string ActiveStatusText => IsCancel ? "Đã xóa" : "Đang hoạt động";
}
