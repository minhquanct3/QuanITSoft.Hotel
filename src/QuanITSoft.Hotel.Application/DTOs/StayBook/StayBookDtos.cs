namespace QuanITSoft.Hotel.Application.DTOs.StayBook;

public sealed class StayBookItemDto
{
    public int Stt { get; set; }

    public int Id { get; set; }

    public int BillId { get; set; }

    public string RoomName { get; set; } = string.Empty;

    public string? CusName { get; set; }

    public string? Sex { get; set; }

    public string? Born { get; set; }

    public string? Nationality { get; set; }

    public string? CardNumber { get; set; }

    public string? Address { get; set; }

    public string? MotoNumber { get; set; }

    public DateTime? DateInput { get; set; }

    public DateTime? DateOutput { get; set; }

    public string? RoomTypeName { get; set; }

    public string? Tour { get; set; }

    public string? Note { get; set; }

    public string DateInputText => DateInput?.ToString("dd/MM/yyyy HH:mm") ?? "-";

    public string DateOutputText => DateOutput?.ToString("dd/MM/yyyy HH:mm") ?? "-";

    public bool HasDateOutput => DateOutput.HasValue;
}

public sealed record StayBookQueryResult(
    IReadOnlyList<StayBookItemDto> Items,
    int TotalCount,
    int Page,
    int PageSize)
{
    public int TotalPages => TotalCount <= 0 ? 1 : (int)Math.Ceiling((double)TotalCount / PageSize);
}

public sealed record UpdateStayBookRequest(
    int Id,
    string? CusName,
    string? Sex,
    string? Born,
    string? Nationality,
    string? CardNumber,
    string? Address,
    string? Note,
    string? ActorUsername);
