using System.Globalization;
using Dapper;
using QuanITSoft.Hotel.Application.DTOs.Costs;
using QuanITSoft.Hotel.Application.Interfaces;
using QuanITSoft.Hotel.Core.Entities;
using QuanITSoft.Hotel.Core.Enums;
using QuanITSoft.Hotel.Infrastructure.Data;

namespace QuanITSoft.Hotel.Infrastructure.Repositories;

public sealed class CostRepository : ICostRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public CostRepository(IDbConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public async Task<CostQueryResult> GetListAsync(
        DateTime fromDate,
        DateTime toDate,
        int typeId,
        string? keyword,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        var fromStr = fromDate.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var toStr = toDate.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var likePattern = string.IsNullOrWhiteSpace(keyword) ? null : $"%{keyword}%";

        var parameters = new
        {
            FromDate = fromStr,
            ToDate = toStr,
            TypeId = typeId,
            Keyword = likePattern,
            PageSize = pageSize,
            Offset = (page - 1) * pageSize
        };

        const string summarySql = """
            SELECT
                COUNT(1) AS TotalCount,
                COALESCE(SUM(CASE WHEN TypeId = 1 THEN Value ELSE 0 END), 0) AS TotalReceipt,
                COALESCE(SUM(CASE WHEN TypeId = 2 THEN Value ELSE 0 END), 0) AS TotalExpense
            FROM Costs
            WHERE IsCancel = 0
              AND substr(DateInput, 1, 10) >= @FromDate
              AND substr(DateInput, 1, 10) <= @ToDate
              AND (@TypeId = 0 OR TypeId = @TypeId)
              AND (@Keyword IS NULL OR Content LIKE @Keyword OR COALESCE(Note, '') LIKE @Keyword);
            """;

        var summary = await connection.QuerySingleAsync<SummaryRow>(
            new CommandDefinition(summarySql, parameters, cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        var totalCount = (int)summary.TotalCount;
        var totalReceipt = Convert.ToDecimal(summary.TotalReceipt);
        var totalExpense = Convert.ToDecimal(summary.TotalExpense);

        if (totalCount == 0)
        {
            return new CostQueryResult(Array.Empty<CostItemDto>(), 0, 0m, 0m, page, pageSize);
        }

        const string pageSql = """
            SELECT
                Id,
                DateInput,
                Content,
                Value,
                Note,
                TypeId,
                TypeName
            FROM Costs
            WHERE IsCancel = 0
              AND substr(DateInput, 1, 10) >= @FromDate
              AND substr(DateInput, 1, 10) <= @ToDate
              AND (@TypeId = 0 OR TypeId = @TypeId)
              AND (@Keyword IS NULL OR Content LIKE @Keyword OR COALESCE(Note, '') LIKE @Keyword)
            ORDER BY substr(DateInput, 1, 10) DESC, Id DESC
            LIMIT @PageSize OFFSET @Offset;
            """;

        var rows = (await connection.QueryAsync<CostRow>(
            new CommandDefinition(pageSql, parameters, cancellationToken: cancellationToken))
            .ConfigureAwait(false)).ToList();

        var startStt = (page - 1) * pageSize;
        var items = rows
            .Select((r, idx) => new CostItemDto
            {
                Stt = startStt + idx + 1,
                Id = (int)r.Id,
                DateInput = ParseDate(r.DateInput),
                Content = r.Content ?? string.Empty,
                Value = Convert.ToDecimal(r.Value),
                Note = r.Note,
                TypeId = r.TypeId == 2 ? CostType.Expense : CostType.Receipt,
                TypeName = r.TypeName ?? string.Empty
            })
            .ToList();

        return new CostQueryResult(items, totalCount, totalReceipt, totalExpense, page, pageSize);
    }

    public async Task<Cost?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        const string sql = """
            SELECT
                Id,
                DateInput,
                Content,
                Value,
                Note,
                TypeId,
                TypeName,
                IsCancel
            FROM Costs
            WHERE Id = @Id
            LIMIT 1;
            """;

        var row = await connection.QuerySingleOrDefaultAsync<CostRow>(
            new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        if (row is null)
        {
            return null;
        }

        return new Cost
        {
            Id = (int)row.Id,
            DateInput = ParseDate(row.DateInput),
            Content = row.Content ?? string.Empty,
            Value = Convert.ToDecimal(row.Value),
            Note = row.Note,
            TypeId = row.TypeId == 2 ? CostType.Expense : CostType.Receipt,
            TypeName = row.TypeName ?? string.Empty,
            IsCancel = row.IsCancel != 0
        };
    }

    public async Task<int> AddAsync(Cost cost, CancellationToken cancellationToken = default)
    {
        using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        const string sql = """
            INSERT INTO Costs (
                DateInput, Content, Value, Note, TypeId, TypeName, IsCancel, CreateDate, CreateBy
            )
            VALUES (
                @DateInput, @Content, @Value, @Note, @TypeId, @TypeName, 0, @CreateDate, @CreateBy
            );
            SELECT last_insert_rowid();
            """;

        var dateInputStr = cost.DateInput.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var createDateStr = (cost.CreateDate == default ? DateTime.Now : cost.CreateDate)
            .ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

        var id = await connection.ExecuteScalarAsync<long>(
            new CommandDefinition(
                sql,
                new
                {
                    DateInput = dateInputStr,
                    cost.Content,
                    cost.Value,
                    cost.Note,
                    TypeId = (int)cost.TypeId,
                    cost.TypeName,
                    CreateDate = createDateStr,
                    cost.CreateBy
                },
                cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        return (int)id;
    }

    public async Task<bool> UpdateAsync(Cost cost, CancellationToken cancellationToken = default)
    {
        using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        const string sql = """
            UPDATE Costs
            SET
                DateInput = @DateInput,
                Content = @Content,
                Value = @Value,
                Note = @Note,
                TypeId = @TypeId,
                TypeName = @TypeName,
                ModifiedDate = @ModifiedDate,
                ModifiedBy = @ModifiedBy
            WHERE Id = @Id;
            """;

        var dateInputStr = cost.DateInput.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var modifiedDateStr = (cost.ModifiedDate ?? DateTime.Now)
            .ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

        var affected = await connection.ExecuteAsync(
            new CommandDefinition(
                sql,
                new
                {
                    cost.Id,
                    DateInput = dateInputStr,
                    cost.Content,
                    cost.Value,
                    cost.Note,
                    TypeId = (int)cost.TypeId,
                    cost.TypeName,
                    ModifiedDate = modifiedDateStr,
                    cost.ModifiedBy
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
            UPDATE Costs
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
                new { Id = id, ModifiedDate = modifiedDateStr, ModifiedBy = modifiedBy },
                cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        return affected > 0;
    }

    private static DateTime ParseDate(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return DateTime.Today;
        }

        return DateTime.TryParse(
            value,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeLocal,
            out var parsed)
            ? parsed.Date
            : DateTime.Today;
    }

    private sealed class SummaryRow
    {
        public long TotalCount { get; set; }
        public double TotalReceipt { get; set; }
        public double TotalExpense { get; set; }
    }

    private sealed class CostRow
    {
        public long Id { get; set; }
        public string? DateInput { get; set; }
        public string? Content { get; set; }
        public double Value { get; set; }
        public string? Note { get; set; }
        public long TypeId { get; set; }
        public string? TypeName { get; set; }
        public long IsCancel { get; set; }
    }
}
