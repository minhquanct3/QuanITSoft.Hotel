using QuanITSoft.Hotel.Application.DTOs.Auth;
using QuanITSoft.Hotel.Application.DTOs.Common;

namespace QuanITSoft.Hotel.Application.Interfaces;

public interface IAuthService
{
    Task<LoginResult> LoginAsync(string username, string password, CancellationToken cancellationToken = default);

    Task<OperationResult> ChangePasswordAsync(
        string username,
        string currentPassword,
        string newPassword,
        string confirmPassword,
        CancellationToken cancellationToken = default);
}
