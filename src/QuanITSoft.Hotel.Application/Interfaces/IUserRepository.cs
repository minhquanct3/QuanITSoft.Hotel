using QuanITSoft.Hotel.Core.Entities;

namespace QuanITSoft.Hotel.Application.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default);

    Task<bool> UpdatePasswordHashAsync(
        int userId,
        string newPasswordHash,
        string? modifiedBy,
        CancellationToken cancellationToken = default);
}
