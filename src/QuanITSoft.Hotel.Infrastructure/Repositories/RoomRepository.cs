using System.Globalization;
using Dapper;
using QuanITSoft.Hotel.Application.Interfaces;
using QuanITSoft.Hotel.Core.Entities;
using QuanITSoft.Hotel.Infrastructure.Data;

namespace QuanITSoft.Hotel.Infrastructure.Repositories;

public sealed class RoomRepository : IRoomRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public RoomRepository(IDbConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public async Task<IReadOnlyList<Room>> GetListAsync(
        string? keyword,
        CancellationToken cancellationToken = default)
    {
        using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        var likePattern = string.IsNullOrWhiteSpace(keyword) ? null : $"%{keyword}%";

        const string sql = """
            SELECT
                Id,
                AreaId,
                Name,
                Note,
                Status,
                Finish,
                IsCancel,
                FType,
                CreateDate,
                CreateBy,
                ModifiedDate,
                ModifiedBy
            FROM Rooms
            WHERE IsCancel = 0
              AND (@Keyword IS NULL OR Name LIKE @Keyword OR COALESCE(Note, '') LIKE @Keyword)
            ORDER BY Name ASC;
            """;

        var rows = await connection.QueryAsync<RoomRow>(
            new CommandDefinition(sql, new { Keyword = likePattern }, cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        return rows.Select(MapToEntity).ToList();
    }

    public async Task<Room?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        const string sql = """
            SELECT
                Id,
                AreaId,
                Name,
                Note,
                Status,
                Finish,
                IsCancel,
                FType,
                CreateDate,
                CreateBy,
                ModifiedDate,
                ModifiedBy
            FROM Rooms
            WHERE Id = @Id
            LIMIT 1;
            """;

        var row = await connection.QuerySingleOrDefaultAsync<RoomRow>(
            new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        return row is null ? null : MapToEntity(row);
    }

    public async Task<int> CountActiveAsync(CancellationToken cancellationToken = default)
    {
        using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        const string sql = "SELECT COUNT(1) FROM Rooms WHERE IsCancel = 0;";
        var count = await connection.ExecuteScalarAsync<long>(
            new CommandDefinition(sql, cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        return (int)count;
    }

    public async Task<bool> ExistsByNameAsync(
        string name,
        int? excludeId,
        CancellationToken cancellationToken = default)
    {
        using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        const string sql = """
            SELECT COUNT(1)
            FROM Rooms
            WHERE IsCancel = 0
              AND Name = @Name COLLATE NOCASE
              AND (@ExcludeId IS NULL OR Id <> @ExcludeId);
            """;

        var count = await connection.ExecuteScalarAsync<long>(
            new CommandDefinition(sql, new { Name = name, ExcludeId = excludeId }, cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        return count > 0;
    }

    public async Task<int> AddAsync(Room room, CancellationToken cancellationToken = default)
    {
        using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        const string sql = """
            INSERT INTO Rooms (
                AreaId,
                Name,
                Note,
                Status,
                Finish,
                IsCancel,
                FType,
                CreateDate,
                CreateBy
            )
            VALUES (
                @AreaId,
                @Name,
                @Note,
                @Status,
                @Finish,
                0,
                @FType,
                @CreateDate,
                @CreateBy
            );
            SELECT last_insert_rowid();
            """;

        var createDateStr = (room.CreateDate ?? DateTime.Now)
            .ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

        var id = await connection.ExecuteScalarAsync<long>(
            new CommandDefinition(
                sql,
                new
                {
                    room.AreaId,
                    room.Name,
                    room.Note,
                    room.Status,
                    room.Finish,
                    room.FType,
                    CreateDate = createDateStr,
                    room.CreateBy
                },
                cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        return (int)id;
    }

    public async Task<bool> UpdateAsync(Room room, CancellationToken cancellationToken = default)
    {
        using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        const string sql = """
            UPDATE Rooms
            SET
                Name = @Name,
                FType = @FType,
                Note = @Note,
                ModifiedDate = @ModifiedDate,
                ModifiedBy = @ModifiedBy
            WHERE Id = @Id;
            """;

        var modifiedDateStr = (room.ModifiedDate ?? DateTime.Now)
            .ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

        var affected = await connection.ExecuteAsync(
            new CommandDefinition(
                sql,
                new
                {
                    room.Id,
                    room.Name,
                    room.FType,
                    room.Note,
                    ModifiedDate = modifiedDateStr,
                    room.ModifiedBy
                },
                cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        return affected > 0;
    }

    public async Task<bool> SoftDeleteAsync(
        int id,
        string? modifiedBy,
        CancellationToken cancellationToken = default)
    {
        using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        const string sql = """
            UPDATE Rooms
            SET
                IsCancel = 1,
                ModifiedDate = @ModifiedDate,
                ModifiedBy = @ModifiedBy
            WHERE Id = @Id;
            """;

        var modifiedDateStr = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

        var affected = await connection.ExecuteAsync(
            new CommandDefinition(
                sql,
                new
                {
                    Id = id,
                    ModifiedDate = modifiedDateStr,
                    ModifiedBy = modifiedBy
                },
                cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        return affected > 0;
    }

    private static Room MapToEntity(RoomRow row) => new()
    {
        Id = (int)row.Id,
        AreaId = (int)row.AreaId,
        Name = row.Name ?? string.Empty,
        Note = row.Note,
        Status = (int)row.Status,
        Finish = (int)row.Finish,
        IsCancel = row.IsCancel != 0,
        FType = row.FType == 2 ? 2 : 1,
        CreateDate = ParseDateTime(row.CreateDate),
        CreateBy = row.CreateBy,
        ModifiedDate = ParseDateTime(row.ModifiedDate),
        ModifiedBy = row.ModifiedBy
    };

    private static DateTime? ParseDateTime(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return DateTime.TryParse(
            value,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeLocal,
            out var parsed)
            ? parsed
            : null;
    }

    private sealed class RoomRow
    {
        public long Id { get; set; }
        public long AreaId { get; set; }
        public string? Name { get; set; }
        public string? Note { get; set; }
        public long Status { get; set; }
        public long Finish { get; set; }
        public long IsCancel { get; set; }
        public long FType { get; set; }
        public string? CreateDate { get; set; }
        public string? CreateBy { get; set; }
        public string? ModifiedDate { get; set; }
        public string? ModifiedBy { get; set; }
    }
}
