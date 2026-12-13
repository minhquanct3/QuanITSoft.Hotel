using QuanITSoft.Hotel.Core.Enums;

namespace QuanITSoft.Hotel.Core.Entities;

public sealed class Cost
{
    public int Id { get; set; }

    public DateTime DateInput { get; set; }

    public string Content { get; set; } = string.Empty;

    public decimal Value { get; set; }

    public string? Note { get; set; }

    public CostType TypeId { get; set; } = CostType.Receipt;

    public string TypeName { get; set; } = string.Empty;

    public bool IsCancel { get; set; }

    public DateTime CreateDate { get; set; }

    public string? CreateBy { get; set; }

    public DateTime? ModifiedDate { get; set; }

    public string? ModifiedBy { get; set; }
}
