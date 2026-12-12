namespace QuanITSoft.Hotel.Core.Entities;

public sealed class Product
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public decimal PriceInput { get; set; }

    public decimal PriceOutput { get; set; }

    public int UnitId { get; set; }

    public string UnitName { get; set; } = string.Empty;

    public string? Note { get; set; }

    public bool IsCancel { get; set; }

    public DateTime? CreateDate { get; set; }

    public string? CreateBy { get; set; }

    public DateTime? ModifiedDate { get; set; }

    public string? ModifiedBy { get; set; }
}
