namespace QuanITSoft.Hotel.Application.DTOs.Products;

public sealed record UnitOptionDto(int Id, string Name);

public sealed class ProductItemDto
{
    public int Stt { get; set; }

    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public decimal PriceInput { get; set; }

    public decimal PriceOutput { get; set; }

    public int UnitId { get; set; }

    public string UnitName { get; set; } = string.Empty;

    public string? Note { get; set; }

    public bool CanDelete => Id != 1;

    public string PriceInputText => PriceInput.ToString("N0");

    public string PriceOutputText => PriceOutput.ToString("N0");
}

public sealed record SaveProductRequest(
    int Id,
    string Name,
    int UnitId,
    string UnitName,
    decimal PriceInput,
    decimal PriceOutput,
    string? Note,
    string? ActorUsername);
