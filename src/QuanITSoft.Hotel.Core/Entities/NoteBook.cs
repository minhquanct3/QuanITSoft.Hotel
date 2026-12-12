namespace QuanITSoft.Hotel.Core.Entities;

public sealed class NoteBook
{
    public int Id { get; set; }

    public int BillId { get; set; }

    public string? CusName { get; set; }

    public string? Sex { get; set; }

    public string? Born { get; set; }

    public string? Nationality { get; set; }

    public string? CardNumber { get; set; }

    public string? Address { get; set; }

    public string? MotoNumber { get; set; }

    public DateTime? DateInput { get; set; }

    public DateTime? DateOutput { get; set; }

    public int RoomId { get; set; }

    public string? RoomName { get; set; }

    public int RoomTypeId { get; set; }

    public string? RoomTypeName { get; set; }

    public string? Note { get; set; }

    public DateTime CreateDate { get; set; }

    public string? CreateBy { get; set; }

    public DateTime? ModifiedDate { get; set; }

    public string? ModifiedBy { get; set; }
}
