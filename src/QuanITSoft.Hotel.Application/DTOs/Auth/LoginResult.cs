namespace QuanITSoft.Hotel.Application.DTOs.Auth;

public sealed record LoginResult(
    bool Succeeded,
    string? ErrorMessage,
    AuthenticatedUserDto? User)
{
    public static LoginResult Success(AuthenticatedUserDto user) =>
        new(true, null, user);

    public static LoginResult Fail(string errorMessage) =>
        new(false, errorMessage, null);
}
