using System.Globalization;
using Dapper;
using QuanITSoft.Hotel.Application.DTOs.StayBook;
using QuanITSoft.Hotel.Application.Interfaces;
using QuanITSoft.Hotel.Infrastructure.Data;

namespace QuanITSoft.Hotel.Infrastructure.Repositories;

public sealed class NoteBookRepository : INoteBookRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public NoteBookRepository(IDbConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public async Task<StayBookQueryResult> GetListAsync(
        DateTime fromDate,
        DateTime toDate,
        string? keyword,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        var fromStr = fromDate.Date.ToString("yyyy-MM-dd 00:00:00", CultureInfo.InvariantCulture);
        var toStr = toDate.Date.ToString("yyyy-MM-dd 23:59:59", CultureInfo.InvariantCulture);
        var likePattern = string.IsNullOrWhiteSpace(keyword) ? null : $"%{keyword}%";

        var parameters = new
        {
            FromDate = fromStr,
            ToDate = toStr,
            Keyword = likePattern,
            PageSize = pageSize,
            Offset = (page - 1) * pageSize
        };

        const string countSql = """
            SELECT COUNT(1)
            FROM NoteBooks nt
            LEFT JOIN Bills bi ON nt.BillId = bi.Id
            WHERE nt.DateInput >= @FromDate
              AND nt.DateInput <= @ToDate
              AND (
                  @Keyword IS NULL
                  OR COALESCE(nt.CusName, '') LIKE @Keyword
                  OR COALESCE(nt.MotoNumber, '') LIKE @Keyword
                  OR COALESCE(nt.RoomName, '') LIKE @Keyword
                  OR COALESCE(nt.CardNumber, '') LIKE @Keyword
              );
            """;

        var totalCount = (int)await connection.ExecuteScalarAsync<long>(
            new CommandDefinition(countSql, parameters, cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        if (totalCount == 0)
        {
            return new StayBookQueryResult(Array.Empty<StayBookItemDto>(), 0, page, pageSize);
        }

        const string pageSql = """
            SELECT
                nt.Id,
                nt.BillId,
                nt.RoomName,
                nt.CusName,
                nt.Sex,
                nt.Born,
                nt.Nationality,
                nt.CardNumber,
                nt.Address,
                nt.MotoNumber,
                nt.DateInput,
                nt.DateOutput,
                nt.RoomTypeName,
                bi.Tour,
                nt.Note
            FROM NoteBooks nt
            LEFT JOIN Bills bi ON nt.BillId = bi.Id
            WHERE nt.DateInput >= @FromDate
              AND nt.DateInput <= @ToDate
              AND (
                  @Keyword IS NULL
                  OR COALESCE(nt.CusName, '') LIKE @Keyword
                  OR COALESCE(nt.MotoNumber, '') LIKE @Keyword
                  OR COALESCE(nt.RoomName, '') LIKE @Keyword
                  OR COALESCE(nt.CardNumber, '') LIKE @Keyword
              )
            ORDER BY nt.Id DESC
            LIMIT @PageSize OFFSET @Offset;
            """;

        var rows = (await connection.QueryAsync<NoteBookRow>(
            new CommandDefinition(pageSql, parameters, cancellationToken: cancellationToken))
            .ConfigureAwait(false)).ToList();

        var startStt = (page - 1) * pageSize;
        var items = rows
            .Select((r, idx) => MapToDto(r, startStt + idx + 1))
            .ToList();

        return new StayBookQueryResult(items, totalCount, page, pageSize);
    }

    public async Task<StayBookItemDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        const string sql = """
            SELECT
                nt.Id,
                nt.BillId,
                nt.RoomName,
                nt.CusName,
                nt.Sex,
                nt.Born,
                nt.Nationality,
                nt.CardNumber,
                nt.Address,
                nt.MotoNumber,
                nt.DateInput,
                nt.DateOutput,
                nt.RoomTypeName,
                bi.Tour,
                nt.Note
            FROM NoteBooks nt
            LEFT JOIN Bills bi ON nt.BillId = bi.Id
            WHERE nt.Id = @Id
            LIMIT 1;
            """;

        var row = await connection.QuerySingleOrDefaultAsync<NoteBookRow>(
            new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        return row is null ? null : MapToDto(row, 1);
    }

    public async Task<bool> UpdateAsync(UpdateStayBookRequest request, CancellationToken cancellationToken = default)
    {
        using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        const string sql = """
            UPDATE NoteBooks
            SET
                CusName = @CusName,
                Sex = @Sex,
                Born = @Born,
                Nationality = @Nationality,
                CardNumber = @CardNumber,
                Address = @Address,
                Note = @Note,
                ModifiedDate = @ModifiedDate,
                ModifiedBy = @ModifiedBy
            WHERE Id = @Id;
            """;

        var modifiedDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

        var affected = await connection.ExecuteAsync(
            new CommandDefinition(
                sql,
                new
                {
                    request.Id,
                    request.CusName,
                    request.Sex,
                    request.Born,
                    request.Nationality,
                    request.CardNumber,
                    request.Address,
                    request.Note,
                    ModifiedDate = modifiedDate,
                    ModifiedBy = request.ActorUsername
                },
                cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        return affected > 0;
    }

    private static StayBookItemDto MapToDto(NoteBookRow r, int stt) => new()
    {
        Stt = stt,
        Id = (int)r.Id,
        BillId = r.BillId.HasValue ? (int)r.BillId.Value : 0,
        RoomName = r.RoomName ?? string.Empty,
        CusName = r.CusName,
        Sex = r.Sex,
        Born = r.Born,
        Nationality = r.Nationality,
        CardNumber = r.CardNumber,
        Address = r.Address,
        MotoNumber = r.MotoNumber,
        DateInput = ParseDateTime(r.DateInput),
        DateOutput = ParseDateTime(r.DateOutput),
        RoomTypeName = r.RoomTypeName,
        Tour = r.Tour,
        Note = r.Note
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

    private sealed class NoteBookRow
    {
        public long Id { get; set; }
        public long? BillId { get; set; }
        public string? RoomName { get; set; }
        public string? CusName { get; set; }
        public string? Sex { get; set; }
        public string? Born { get; set; }
        public string? Nationality { get; set; }
        public string? CardNumber { get; set; }
        public string? Address { get; set; }
        public string? MotoNumber { get; set; }
        public string? DateInput { get; set; }
        public string? DateOutput { get; set; }
        public string? RoomTypeName { get; set; }
        public string? Tour { get; set; }
        public string? Note { get; set; }
    }
}
