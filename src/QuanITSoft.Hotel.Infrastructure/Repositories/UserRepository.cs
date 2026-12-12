using System.Globalization;
using Dapper;
using QuanITSoft.Hotel.Application.Interfaces;
using QuanITSoft.Hotel.Core.Entities;
using QuanITSoft.Hotel.Core.Enums;
using QuanITSoft.Hotel.Infrastructure.Data;

namespace QuanITSoft.Hotel.Infrastructure.Repositories;

public sealed class UserRepository : IUserRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public UserRepository(IDbConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public async Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default)
    {
        using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        const string sql = """
            SELECT
                Id,
                FullName,
                Username,
                PasswordHash,
                Note,
                Role,
                Tel,
                Address,
                Born,
                IsCancel,
                CreateDate,
                CreateBy,
                ModifiedDate,
                ModifiedBy
            FROM Users
            WHERE Username = @Username
            LIMIT 1;
            """;

        var row = await connection.QuerySingleOrDefaultAsync<UserRow>(
            new CommandDefinition(sql, new { Username = username }, cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        return row is null ? null : MapToEntity(row);
    }

    public async Task<bool> UpdatePasswordHashAsync(
        int userId,
        string newPasswordHash,
        string? modifiedBy,
        CancellationToken cancellationToken = default)
    {
        using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        const string sql = """
            UPDATE Users
            SET
                PasswordHash = @PasswordHash,
                ModifiedDate = @ModifiedDate,
                ModifiedBy = @ModifiedBy
            WHERE Id = @UserId;
            """;

        var modifiedDate = DateTime.UtcNow.ToString("O");

        var affected = await connection.ExecuteAsync(
            new CommandDefinition(
                sql,
                new
                {
                    UserId = userId,
                    PasswordHash = newPasswordHash,
                    ModifiedDate = modifiedDate,
                    ModifiedBy = modifiedBy
                },
                cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        return affected > 0;
    }

    private static User MapToEntity(UserRow row)
    {
        return new User
        {
            Id = (int)row.Id,
            FullName = row.FullName ?? string.Empty,
            Username = row.Username ?? string.Empty,
            PasswordHash = row.PasswordHash ?? string.Empty,
            Note = row.Note,
            Role = Enum.IsDefined(typeof(UserRole), (int)row.Role)
                ? (UserRole)(int)row.Role
                : UserRole.Receptionist,
            Tel = row.Tel,
            Address = row.Address,
            Born = row.Born,
            IsCancel = row.IsCancel != 0,
            CreateDate = ParseDateTime(row.CreateDate) ?? DateTime.UtcNow,
            CreateBy = row.CreateBy,
            ModifiedDate = ParseDateTime(row.ModifiedDate),
            ModifiedBy = row.ModifiedBy
        };
    }

    private static DateTime? ParseDateTime(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return DateTime.TryParse(
            value,
            CultureInfo.InvariantCulture,
            DateTimeStyles.RoundtripKind,
            out var parsed)
            ? parsed
            : null;
    }

    private sealed class UserRow
    {
        public long Id { get; set; }
        public string? FullName { get; set; }
        public string? Username { get; set; }
        public string? PasswordHash { get; set; }
        public string? Note { get; set; }
        public long Role { get; set; }
        public string? Tel { get; set; }
        public string? Address { get; set; }
        public string? Born { get; set; }
        public long IsCancel { get; set; }
        public string? CreateDate { get; set; }
        public string? CreateBy { get; set; }
        public string? ModifiedDate { get; set; }
        public string? ModifiedBy { get; set; }
    }
}
