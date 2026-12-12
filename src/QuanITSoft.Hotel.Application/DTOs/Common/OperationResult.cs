namespace QuanITSoft.Hotel.Application.DTOs.Common;

public sealed record OperationResult(bool Succeeded, string Message)
{
    public static OperationResult Success(string message) => new(true, message);

    public static OperationResult Fail(string message) => new(false, message);
}
