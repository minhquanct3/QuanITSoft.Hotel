using QuanITSoft.Hotel.Application.DTOs.Auth;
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
}
