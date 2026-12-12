using Dapper;
using QuanITSoft.Hotel.Application.Interfaces;
using QuanITSoft.Hotel.Core.Entities;
using QuanITSoft.Hotel.Infrastructure.Data;

namespace QuanITSoft.Hotel.Infrastructure.Repositories;

public sealed class RoomTypeRepository : IRoomTypeRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public RoomTypeRepository(IDbConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public async Task<IReadOnlyList<RoomType>> GetAllActiveAsync(CancellationToken cancellationToken = default)
    {
        using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        const string sql = """
            SELECT
                Id,
                Name,
                FirstTime,
                NextHour,
                FullDay,
                FullDayDoi,
                SurchargeHour,
                SurchargeHourDoi,
                RoundingTime,
                Note,
                IsCancel
            FROM RoomTypes
            WHERE IsCancel = 0
            ORDER BY Id ASC;
            """;

        var rows = await connection.QueryAsync<RoomTypeRow>(
            new CommandDefinition(sql, cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        return rows.Select(MapToEntity).ToList();
    }

    public async Task<RoomType?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        const string sql = """
            SELECT
                Id,
                Name,
                FirstTime,
                NextHour,
                FullDay,
                FullDayDoi,
                SurchargeHour,
                SurchargeHourDoi,
                RoundingTime,
                Note,
                IsCancel
            FROM RoomTypes
            WHERE Id = @Id
            LIMIT 1;
            """;

        var row = await connection.QuerySingleOrDefaultAsync<RoomTypeRow>(
            new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        return row is null ? null : MapToEntity(row);
    }

    public async Task<bool> UpdateAsync(RoomType roomType, CancellationToken cancellationToken = default)
    {
        using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        const string sql = """
            UPDATE RoomTypes
            SET
                FirstTime = @FirstTime,
                NextHour = @NextHour,
                FullDay = @FullDay,
                FullDayDoi = @FullDayDoi,
                SurchargeHour = @SurchargeHour,
                SurchargeHourDoi = @SurchargeHourDoi,
                RoundingTime = @RoundingTime,
                Note = @Note
            WHERE Id = @Id;
            """;

        var affected = await connection.ExecuteAsync(
            new CommandDefinition(
                sql,
                new
                {
                    roomType.Id,
                    roomType.FirstTime,
                    roomType.NextHour,
                    roomType.FullDay,
                    roomType.FullDayDoi,
                    roomType.SurchargeHour,
                    roomType.SurchargeHourDoi,
                    roomType.RoundingTime,
                    roomType.Note
                },
                cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        return affected > 0;
    }

    private static RoomType MapToEntity(RoomTypeRow row) => new()
    {
        Id = (int)row.Id,
        Name = row.Name ?? string.Empty,
        FirstTime = Convert.ToDecimal(row.FirstTime),
        NextHour = Convert.ToDecimal(row.NextHour),
        FullDay = Convert.ToDecimal(row.FullDay),
        FullDayDoi = Convert.ToDecimal(row.FullDayDoi),
        SurchargeHour = Convert.ToDecimal(row.SurchargeHour),
        SurchargeHourDoi = Convert.ToDecimal(row.SurchargeHourDoi),
        RoundingTime = (int)row.RoundingTime,
        Note = row.Note,
        IsCancel = row.IsCancel != 0
    };

    private sealed class RoomTypeRow
    {
        public long Id { get; set; }
        public string? Name { get; set; }
        public double FirstTime { get; set; }
        public double NextHour { get; set; }
        public double FullDay { get; set; }
        public double FullDayDoi { get; set; }
        public double SurchargeHour { get; set; }
        public double SurchargeHourDoi { get; set; }
        public long RoundingTime { get; set; }
        public string? Note { get; set; }
        public long IsCancel { get; set; }
    }
}
