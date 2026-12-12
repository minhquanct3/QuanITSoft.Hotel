using QuanITSoft.Hotel.Core.Enums;

namespace QuanITSoft.Hotel.Core.Entities;

public sealed class Bill
{
    public int Id { get; set; }

    public int RoomId { get; set; }

    public string? MotoNumber { get; set; }

    public DateTime? DateInput { get; set; }

    public DateTime? DateOutput { get; set; }

    public string? RealTime { get; set; }

    public int TotalTime { get; set; }

    public decimal Total { get; set; }

    public decimal PhuThu { get; set; }

    public decimal SaleOff { get; set; }

    public decimal Paymen { get; set; }

    public decimal PrePaymen { get; set; }

    public decimal HasPaymen { get; set; }

    public string? Note { get; set; }

    public int TourId { get; set; }

    public string? Tour { get; set; }

    public int TypeRoomId { get; set; }

    public string? TypeRoomName { get; set; }

    public DateTime CreateDate { get; set; }

    public string? CreateBy { get; set; }

    public DateTime? ModifiedDate { get; set; }

    public string? ModifiedBy { get; set; }

    public BillStatus Status { get; set; } = BillStatus.Open;
}
