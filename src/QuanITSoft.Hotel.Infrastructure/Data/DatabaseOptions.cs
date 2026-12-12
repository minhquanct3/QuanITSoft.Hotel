using Microsoft.Data.Sqlite;

namespace QuanITSoft.Hotel.Infrastructure.Data;

public sealed class DatabaseOptions
{
    public const string DefaultFileName = "QuanITSoft.Hotel.db";

    public string DatabasePath { get; }

    public DatabaseOptions(string? databasePath = null)
    {
        DatabasePath = string.IsNullOrWhiteSpace(databasePath)
            ? GetDefaultDatabasePath()
            : databasePath.Trim();
    }

    public static string GetDefaultDatabasePath()
    {
        return Path.Combine(AppContext.BaseDirectory, "Data", DefaultFileName);
    }

    public string BuildConnectionString()
    {
        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = DatabasePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            ForeignKeys = true
        };

        return builder.ToString();
    }
}
