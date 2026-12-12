using QuanITSoft.Hotel.Application.DTOs.Auth;

namespace QuanITSoft.Hotel.Application.Interfaces;

public interface IAuthService
{
    Task<LoginResult> LoginAsync(string username, string password, CancellationToken cancellationToken = default);
}
