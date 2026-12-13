using QuanITSoft.Hotel.Core.Enums;

namespace QuanITSoft.Hotel.Application.DTOs.Costs;

public sealed class CostItemDto
{
    public int Stt { get; set; }

    public int Id { get; set; }

    public DateTime DateInput { get; set; }

    public string Content { get; set; } = string.Empty;

    public decimal Value { get; set; }

    public string? Note { get; set; }

    public CostType TypeId { get; set; }

    public string TypeName { get; set; } = string.Empty;

    public bool IsReceipt => TypeId == CostType.Receipt;

    public bool IsExpense => TypeId == CostType.Expense;

    public string DateInputText => DateInput.ToString("dd/MM/yyyy");

    public string ReceiptAmountText => IsReceipt ? $"{Value:N0} đ" : "-";

    public string ExpenseAmountText => IsExpense ? $"{Value:N0} đ" : "-";
}

public sealed record CostQueryResult(
    IReadOnlyList<CostItemDto> Items,
    int TotalCount,
    decimal TotalReceipt,
    decimal TotalExpense,
    int Page,
    int PageSize)
{
    public int TotalPages => TotalCount <= 0 ? 1 : (int)Math.Ceiling((double)TotalCount / PageSize);
}

public sealed record SaveCostRequest(
    int Id,
    DateTime DateInput,
    int TypeId,
    string Content,
    decimal Value,
    string? Note,
    string? ActorUsername);
