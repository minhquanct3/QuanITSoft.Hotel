using System.Data;
using System.Globalization;
using Dapper;
using QuanITSoft.Hotel.Application.DTOs.Bills;
using QuanITSoft.Hotel.Application.Interfaces;
using QuanITSoft.Hotel.Core.Enums;
using QuanITSoft.Hotel.Infrastructure.Data;

namespace QuanITSoft.Hotel.Infrastructure.Repositories;

public sealed class BillRepository : IBillRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public BillRepository(IDbConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public async Task<BillPaymentQueryResult> GetPaidBillsAsync(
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
            Status = (int)BillStatus.Paid,
            FromDate = fromStr,
            ToDate = toStr,
            Keyword = likePattern,
            PageSize = pageSize,
            Offset = (page - 1) * pageSize
        };

        const string summarySql = """
            SELECT
                COUNT(1) AS TotalCount,
                COALESCE(SUM(bi.Paymen), 0) AS TotalRevenue
            FROM Bills bi
            JOIN Rooms ro ON bi.RoomId = ro.Id
            WHERE bi.Status = @Status
              AND bi.DateInput >= @FromDate
              AND bi.DateInput <= @ToDate
              AND (@Keyword IS NULL OR ro.Name LIKE @Keyword OR COALESCE(bi.MotoNumber, '') LIKE @Keyword);
            """;

        var summary = await connection.QuerySingleAsync<SummaryRow>(
            new CommandDefinition(summarySql, parameters, cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        var totalCount = (int)summary.TotalCount;
        var totalRevenue = Convert.ToDecimal(summary.TotalRevenue);

        if (totalCount == 0)
        {
            return new BillPaymentQueryResult(Array.Empty<BillPaymentItemDto>(), 0, 0m, page, pageSize);
        }

        const string pageSql = """
            SELECT
                bi.Id,
                bi.RoomId,
                ro.Name AS RoomName,
                bi.MotoNumber,
                bi.DateInput,
                bi.DateOutput,
                bi.RealTime,
                bi.TotalTime,
                bi.Total,
                bi.PhuThu,
                bi.SaleOff,
                bi.Paymen,
                bi.PrePaymen,
                bi.HasPaymen,
                bi.Note,
                bi.TourId,
                bi.Tour,
                bi.TypeRoomId,
                bi.TypeRoomName,
                bi.Status
            FROM Bills bi
            JOIN Rooms ro ON bi.RoomId = ro.Id
            WHERE bi.Status = @Status
              AND bi.DateInput >= @FromDate
              AND bi.DateInput <= @ToDate
              AND (@Keyword IS NULL OR ro.Name LIKE @Keyword OR COALESCE(bi.MotoNumber, '') LIKE @Keyword)
            ORDER BY bi.DateOutput DESC, bi.Id DESC
            LIMIT @PageSize OFFSET @Offset;
            """;

        var billRows = (await connection.QueryAsync<BillRow>(
            new CommandDefinition(pageSql, parameters, cancellationToken: cancellationToken))
            .ConfigureAwait(false)).ToList();

        var billIds = billRows.Select(r => (int)r.Id).ToArray();
        var detailsByBillId = await GetDetailsByBillIdsAsync(connection, billIds, cancellationToken)
            .ConfigureAwait(false);

        var startStt = (page - 1) * pageSize;
        var items = new List<BillPaymentItemDto>(billRows.Count);

        for (var i = 0; i < billRows.Count; i++)
        {
            var dto = MapToDto(billRows[i], startStt + i + 1);
            if (detailsByBillId.TryGetValue(dto.Id, out var details))
            {
                dto.Details = details;
            }

            items.Add(dto);
        }

        return new BillPaymentQueryResult(items, totalCount, totalRevenue, page, pageSize);
    }

    public async Task<BillPaymentItemDto?> GetBillByIdAsync(
        int billId,
        CancellationToken cancellationToken = default)
    {
        using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        const string sql = """
            SELECT
                bi.Id,
                bi.RoomId,
                ro.Name AS RoomName,
                bi.MotoNumber,
                bi.DateInput,
                bi.DateOutput,
                bi.RealTime,
                bi.TotalTime,
                bi.Total,
                bi.PhuThu,
                bi.SaleOff,
                bi.Paymen,
                bi.PrePaymen,
                bi.HasPaymen,
                bi.Note,
                bi.TourId,
                bi.Tour,
                bi.TypeRoomId,
                bi.TypeRoomName,
                bi.Status
            FROM Bills bi
            JOIN Rooms ro ON bi.RoomId = ro.Id
            WHERE bi.Id = @BillId
            LIMIT 1;
            """;

        var row = await connection.QuerySingleOrDefaultAsync<BillRow>(
            new CommandDefinition(sql, new { BillId = billId }, cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        if (row is null)
        {
            return null;
        }

        var dto = MapToDto(row, 1);
        var detailsMap = await GetDetailsByBillIdsAsync(connection, new[] { dto.Id }, cancellationToken)
            .ConfigureAwait(false);

        if (detailsMap.TryGetValue(dto.Id, out var details))
        {
            dto.Details = details;
        }

        return dto;
    }

    private static async Task<Dictionary<int, List<BillDetailItemDto>>> GetDetailsByBillIdsAsync(
        IDbConnection connection,
        int[] billIds,
        CancellationToken cancellationToken)
    {
        var result = new Dictionary<int, List<BillDetailItemDto>>();
        if (billIds.Length == 0)
        {
            return result;
        }

        const string detailSql = """
            SELECT
                Id,
                BillId,
                ProductId,
                ProductName,
                UnitName,
                PriceOutput,
                Qty,
                Total,
                Note
            FROM BillDetails
            WHERE Active > 0
              AND BillId IN @BillIds
            ORDER BY Id ASC;
            """;

        var detailRows = await connection.QueryAsync<BillDetailRow>(
            new CommandDefinition(detailSql, new { BillIds = billIds }, cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        foreach (var d in detailRows)
        {
            var billId = (int)d.BillId;
            if (!result.TryGetValue(billId, out var list))
            {
                list = new List<BillDetailItemDto>();
                result[billId] = list;
            }

            list.Add(new BillDetailItemDto(
                d.Id,
                billId,
                d.ProductId.HasValue ? (int)d.ProductId.Value : null,
                d.ProductName ?? string.Empty,
                d.UnitName,
                Convert.ToDecimal(d.PriceOutput),
                Convert.ToDecimal(d.Qty),
                Convert.ToDecimal(d.Total),
                d.Note));
        }

        return result;
    }

    private static BillPaymentItemDto MapToDto(BillRow row, int stt)
    {
        return new BillPaymentItemDto
        {
            Stt = stt,
            Id = (int)row.Id,
            RoomId = (int)row.RoomId,
            RoomName = row.RoomName ?? string.Empty,
            MotoNumber = row.MotoNumber,
            DateInput = ParseDateTime(row.DateInput),
            DateOutput = ParseDateTime(row.DateOutput),
            RealTime = row.RealTime,
            TotalTime = row.TotalTime.HasValue ? (int)row.TotalTime.Value : 0,
            Total = Convert.ToDecimal(row.Total),
            PhuThu = Convert.ToDecimal(row.PhuThu),
            SaleOff = Convert.ToDecimal(row.SaleOff),
            Paymen = Convert.ToDecimal(row.Paymen),
            PrePaymen = Convert.ToDecimal(row.PrePaymen),
            HasPaymen = Convert.ToDecimal(row.HasPaymen),
            Note = row.Note,
            TourId = row.TourId.HasValue ? (int)row.TourId.Value : 0,
            Tour = row.Tour ?? string.Empty,
            TypeRoomId = row.TypeRoomId.HasValue ? (int)row.TypeRoomId.Value : 0,
            TypeRoomName = row.TypeRoomName ?? string.Empty,
            Status = Enum.IsDefined(typeof(BillStatus), (int)row.Status)
                ? (BillStatus)(int)row.Status
                : BillStatus.Open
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
            DateTimeStyles.AssumeLocal,
            out var parsed)
            ? parsed
            : null;
    }

    private sealed class SummaryRow
    {
        public long TotalCount { get; set; }
        public double TotalRevenue { get; set; }
    }

    private sealed class BillRow
    {
        public long Id { get; set; }
        public long RoomId { get; set; }
        public string? RoomName { get; set; }
        public string? MotoNumber { get; set; }
        public string? DateInput { get; set; }
        public string? DateOutput { get; set; }
        public string? RealTime { get; set; }
        public long? TotalTime { get; set; }
        public double Total { get; set; }
        public double PhuThu { get; set; }
        public double SaleOff { get; set; }
        public double Paymen { get; set; }
        public double PrePaymen { get; set; }
        public double HasPaymen { get; set; }
        public string? Note { get; set; }
        public long? TourId { get; set; }
        public string? Tour { get; set; }
        public long? TypeRoomId { get; set; }
        public string? TypeRoomName { get; set; }
        public long Status { get; set; }
    }

    private sealed class BillDetailRow
    {
        public long Id { get; set; }
        public long BillId { get; set; }
        public long? ProductId { get; set; }
        public string? ProductName { get; set; }
        public string? UnitName { get; set; }
        public double PriceOutput { get; set; }
        public double Qty { get; set; }
        public double Total { get; set; }
        public string? Note { get; set; }
    }
}
