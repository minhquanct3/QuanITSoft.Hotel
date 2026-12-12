using QuanITSoft.Hotel.Application.DTOs.Auth;
using QuanITSoft.Hotel.Application.DTOs.Common;
using QuanITSoft.Hotel.Application.Interfaces;
using QuanITSoft.Hotel.Core.Enums;

namespace QuanITSoft.Hotel.Application.Services;

public sealed class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;

    public AuthService(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher)
    {
        ArgumentNullException.ThrowIfNull(userRepository);
        ArgumentNullException.ThrowIfNull(passwordHasher);

        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
    }

    public async Task<LoginResult> LoginAsync(
        string username,
        string password,
        CancellationToken cancellationToken = default)
    {
        var normalizedUsername = username?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(normalizedUsername))
        {
            return LoginResult.Fail("Vui lòng nhập tên đăng nhập.");
        }

        if (string.IsNullOrEmpty(password))
        {
            return LoginResult.Fail("Vui lòng nhập mật khẩu.");
        }

        var user = await _userRepository
            .GetByUsernameAsync(normalizedUsername, cancellationToken)
            .ConfigureAwait(false);

        if (user is null)
        {
            return LoginResult.Fail("Tên đăng nhập hoặc mật khẩu không đúng.");
        }

        if (!user.IsActive)
        {
            return LoginResult.Fail("Tài khoản này đã bị khóa hoặc ngừng hoạt động.");
        }

        if (!_passwordHasher.VerifyPassword(password, user.PasswordHash))
        {
            return LoginResult.Fail("Tên đăng nhập hoặc mật khẩu không đúng.");
        }

        var roleDisplayName = user.Role switch
        {
            UserRole.Admin => "Quản trị viên",
            UserRole.Receptionist => "Lễ tân",
            _ => "Nhân viên"
        };

        var dto = new AuthenticatedUserDto(
            user.Id,
            user.Username,
            string.IsNullOrWhiteSpace(user.FullName) ? user.Username : user.FullName,
            user.Role,
            roleDisplayName);

        return LoginResult.Success(dto);
    }

    public async Task<OperationResult> ChangePasswordAsync(
        string username,
        string currentPassword,
        string newPassword,
        string confirmPassword,
        CancellationToken cancellationToken = default)
    {
        var normalizedUsername = username?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(normalizedUsername))
        {
            return OperationResult.Fail("Không xác định được tài khoản đang đăng nhập.");
        }

        if (string.IsNullOrEmpty(currentPassword))
        {
            return OperationResult.Fail("Vui lòng nhập mật khẩu hiện tại.");
        }

        if (string.IsNullOrWhiteSpace(newPassword))
        {
            return OperationResult.Fail("Vui lòng nhập mật khẩu mới.");
        }

        if (newPassword.Length < 4)
        {
            return OperationResult.Fail("Mật khẩu mới phải có ít nhất 4 ký tự.");
        }

        if (!string.Equals(newPassword, confirmPassword, StringComparison.Ordinal))
        {
            return OperationResult.Fail("Nhập lại mật khẩu mới không trùng khớp.");
        }

        var user = await _userRepository
            .GetByUsernameAsync(normalizedUsername, cancellationToken)
            .ConfigureAwait(false);

        if (user is null || !user.IsActive)
        {
            return OperationResult.Fail("Tài khoản không tồn tại hoặc đã bị khóa.");
        }

        if (!_passwordHasher.VerifyPassword(currentPassword, user.PasswordHash))
        {
            return OperationResult.Fail("Mật khẩu hiện tại không đúng.");
        }

        var newHash = _passwordHasher.HashPassword(newPassword);
        var updated = await _userRepository
            .UpdatePasswordHashAsync(user.Id, newHash, normalizedUsername, cancellationToken)
            .ConfigureAwait(false);

        return updated
            ? OperationResult.Success("Đổi mật khẩu thành công!")
            : OperationResult.Fail("Cập nhật mật khẩu thất bại.");
    }
}
