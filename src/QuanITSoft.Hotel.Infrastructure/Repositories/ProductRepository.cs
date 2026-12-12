using System.Globalization;
using Dapper;
using QuanITSoft.Hotel.Application.Interfaces;
using QuanITSoft.Hotel.Core.Entities;
using QuanITSoft.Hotel.Infrastructure.Data;

namespace QuanITSoft.Hotel.Infrastructure.Repositories;

public sealed class ProductRepository : IProductRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public ProductRepository(IDbConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public async Task<IReadOnlyList<Unit>> GetUnitsAsync(CancellationToken cancellationToken = default)
    {
        using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        const string sql = """
            SELECT Id, Name, IsCancel
            FROM Units
            WHERE IsCancel = 0
            ORDER BY Name ASC;
            """;

        var rows = await connection.QueryAsync<UnitRow>(
            new CommandDefinition(sql, cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        return rows
            .Select(r => new Unit
            {
                Id = (int)r.Id,
                Name = r.Name ?? string.Empty,
                IsCancel = r.IsCancel != 0
            })
            .ToList();
    }

    public async Task<IReadOnlyList<Product>> GetListAsync(
        string? keyword,
        CancellationToken cancellationToken = default)
    {
        using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        var likePattern = string.IsNullOrWhiteSpace(keyword) ? null : $"%{keyword}%";

        const string sql = """
            SELECT
                Id, Name, PriceInput, PriceOutput, UnitId, UnitName, Note, IsCancel,
                CreateDate, CreateBy, ModifiedDate, ModifiedBy
            FROM Products
            WHERE IsCancel = 0
              AND (@Keyword IS NULL OR Name LIKE @Keyword OR COALESCE(Note, '') LIKE @Keyword)
            ORDER BY Id ASC;
            """;

        var rows = await connection.QueryAsync<ProductRow>(
            new CommandDefinition(sql, new { Keyword = likePattern }, cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        return rows.Select(MapToEntity).ToList();
    }

    public async Task<Product?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        const string sql = """
            SELECT
                Id, Name, PriceInput, PriceOutput, UnitId, UnitName, Note, IsCancel,
                CreateDate, CreateBy, ModifiedDate, ModifiedBy
            FROM Products
            WHERE Id = @Id
            LIMIT 1;
            """;

        var row = await connection.QuerySingleOrDefaultAsync<ProductRow>(
            new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        return row is null ? null : MapToEntity(row);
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
            FROM Products
            WHERE IsCancel = 0
              AND Name = @Name COLLATE NOCASE
              AND (@ExcludeId IS NULL OR Id <> @ExcludeId);
            """;

        var count = await connection.ExecuteScalarAsync<long>(
            new CommandDefinition(sql, new { Name = name, ExcludeId = excludeId }, cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        return count > 0;
    }

    public async Task<int> AddAsync(Product product, CancellationToken cancellationToken = default)
    {
        using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        const string sql = """
            INSERT INTO Products (
                Name, PriceInput, PriceOutput, UnitId, UnitName, Note, IsCancel, CreateDate, CreateBy
            )
            VALUES (
                @Name, @PriceInput, @PriceOutput, @UnitId, @UnitName, @Note, 0, @CreateDate, @CreateBy
            );
            SELECT last_insert_rowid();
            """;

        var createDate = (product.CreateDate ?? DateTime.Now)
            .ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

        var id = await connection.ExecuteScalarAsync<long>(
            new CommandDefinition(
                sql,
                new
                {
                    product.Name,
                    product.PriceInput,
                    product.PriceOutput,
                    product.UnitId,
                    product.UnitName,
                    product.Note,
                    CreateDate = createDate,
                    product.CreateBy
                },
                cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        return (int)id;
    }

    public async Task<bool> UpdateAsync(Product product, CancellationToken cancellationToken = default)
    {
        using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        const string sql = """
            UPDATE Products
            SET
                Name = @Name,
                PriceInput = @PriceInput,
                PriceOutput = @PriceOutput,
                UnitId = @UnitId,
                UnitName = @UnitName,
                Note = @Note,
                ModifiedDate = @ModifiedDate,
                ModifiedBy = @ModifiedBy
            WHERE Id = @Id;
            """;

        var modifiedDate = (product.ModifiedDate ?? DateTime.Now)
            .ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

        var affected = await connection.ExecuteAsync(
            new CommandDefinition(
                sql,
                new
                {
                    product.Id,
                    product.Name,
                    product.PriceInput,
                    product.PriceOutput,
                    product.UnitId,
                    product.UnitName,
                    product.Note,
                    ModifiedDate = modifiedDate,
                    product.ModifiedBy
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
            UPDATE Products
            SET
                IsCancel = 1,
                ModifiedDate = @ModifiedDate,
                ModifiedBy = @ModifiedBy
            WHERE Id = @Id;
            """;

        var modifiedDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

        var affected = await connection.ExecuteAsync(
            new CommandDefinition(
                sql,
                new { Id = id, ModifiedDate = modifiedDate, ModifiedBy = modifiedBy },
                cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        return affected > 0;
    }

    private static Product MapToEntity(ProductRow row) => new()
    {
        Id = (int)row.Id,
        Name = row.Name ?? string.Empty,
        PriceInput = Convert.ToDecimal(row.PriceInput),
        PriceOutput = Convert.ToDecimal(row.PriceOutput),
        UnitId = row.UnitId.HasValue ? (int)row.UnitId.Value : 0,
        UnitName = row.UnitName ?? string.Empty,
        Note = row.Note,
        IsCancel = row.IsCancel != 0
    };

    private sealed class UnitRow
    {
        public long Id { get; set; }
        public string? Name { get; set; }
        public long IsCancel { get; set; }
    }

    private sealed class ProductRow
    {
        public long Id { get; set; }
        public string? Name { get; set; }
        public double PriceInput { get; set; }
        public double PriceOutput { get; set; }
        public long? UnitId { get; set; }
        public string? UnitName { get; set; }
        public string? Note { get; set; }
        public long IsCancel { get; set; }
    }
}
