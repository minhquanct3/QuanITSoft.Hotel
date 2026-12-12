using System.Data;
using Microsoft.Data.Sqlite;

namespace QuanITSoft.Hotel.Infrastructure.Data;

public sealed class SqliteConnectionFactory : IDbConnectionFactory
{
    private readonly DatabaseOptions _options;
    private readonly string _connectionString;

    public SqliteConnectionFactory(DatabaseOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        _options = options;
        _connectionString = _options.BuildConnectionString();
    }

    public IDbConnection CreateConnection()
    {
        EnsureDatabaseDirectoryExists();
        return new SqliteConnection(_connectionString);
    }

    public async Task<IDbConnection> CreateOpenConnectionAsync(CancellationToken cancellationToken = default)
    {
        EnsureDatabaseDirectoryExists();

        var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        return connection;
    }

    private void EnsureDatabaseDirectoryExists()
    {
        if (string.Equals(_options.DatabasePath, ":memory:", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var directory = Path.GetDirectoryName(_options.DatabasePath);
        if (!string.IsNullOrWhiteSpace(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }
}
