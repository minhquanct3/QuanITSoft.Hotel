using Dapper;

namespace QuanITSoft.Hotel.Infrastructure.Data;

public sealed class DatabaseInitializer
{
    private readonly IDbConnectionFactory _connectionFactory;

    public DatabaseInitializer(IDbConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        const string pragmaSql = """
            PRAGMA journal_mode = WAL;
            PRAGMA foreign_keys = ON;
            """;

        await connection.ExecuteAsync(
            new CommandDefinition(pragmaSql, cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        const string createMetadataTableSql = """
            CREATE TABLE IF NOT EXISTS AppMetadata (
                Key TEXT PRIMARY KEY,
                Value TEXT NOT NULL,
                UpdatedAt TEXT NOT NULL
            );
            """;

        await connection.ExecuteAsync(
            new CommandDefinition(createMetadataTableSql, cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        const string seedMetadataSql = """
            INSERT OR IGNORE INTO AppMetadata (Key, Value, UpdatedAt)
            VALUES (@Key, @Value, @UpdatedAt);
            """;

        var now = DateTime.UtcNow.ToString("O");

        await connection.ExecuteAsync(
            new CommandDefinition(
                seedMetadataSql,
                new { Key = "AppName", Value = "QuanITSoft Hotel", UpdatedAt = now },
                cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        await connection.ExecuteAsync(
            new CommandDefinition(
                seedMetadataSql,
                new { Key = "SchemaVersion", Value = "1", UpdatedAt = now },
                cancellationToken: cancellationToken))
            .ConfigureAwait(false);
    }

    public async Task<string> GetSqliteVersionAsync(CancellationToken cancellationToken = default)
    {
        using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        const string sql = "SELECT sqlite_version();";

        var version = await connection.ExecuteScalarAsync<string>(
            new CommandDefinition(sql, cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        return version ?? string.Empty;
    }
}
