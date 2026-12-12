namespace QuanITSoft.Hotel.Core.Entities;

public sealed class BillDetail
{
    public long Id { get; set; }

    public int BillId { get; set; }

    public int? ProductId { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public string? UnitName { get; set; }

    public decimal PriceInput { get; set; }

    public decimal PriceOutput { get; set; }

    public decimal Qty { get; set; }

    public decimal Total { get; set; }

    public string? Note { get; set; }

    public bool Active { get; set; } = true;
}
