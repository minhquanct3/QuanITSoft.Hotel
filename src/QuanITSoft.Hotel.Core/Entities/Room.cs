namespace QuanITSoft.Hotel.Core.Entities;

public sealed class Room
{
    public int Id { get; set; }

    public int AreaId { get; set; } = 1;

    public string Name { get; set; } = string.Empty;

    public string? Note { get; set; }

    /// <summary>0 = Phòng trống, 1 = Đang có khách.</summary>
    public int Status { get; set; }

    public int Finish { get; set; }

    public bool IsCancel { get; set; }

    /// <summary>1 = Phòng đơn, 2 = Phòng đôi (tương ứng FType).</summary>
    public int FType { get; set; } = 1;

    public DateTime? CreateDate { get; set; }

    public string? CreateBy { get; set; }

    public DateTime? ModifiedDate { get; set; }

    public string? ModifiedBy { get; set; }
}
