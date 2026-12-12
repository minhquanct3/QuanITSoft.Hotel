namespace QuanITSoft.Hotel.Core.Entities;

public sealed class Unit
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public bool IsCancel { get; set; }
}
