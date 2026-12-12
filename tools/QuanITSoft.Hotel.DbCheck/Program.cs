using Dapper;
using Microsoft.Extensions.DependencyInjection;
using QuanITSoft.Hotel.Application;
using QuanITSoft.Hotel.Infrastructure;
using QuanITSoft.Hotel.Infrastructure.Data;

Console.OutputEncoding = System.Text.Encoding.UTF8;

var dbPath = args.Length > 0 ? args[0] : null;

Console.WriteLine("=== KIỂM TRA DI + SQLITE + DAPPER ===");

// Composition Root mẫu (sẽ áp dụng tương tự cho WPF Desktop ở Step 5)
var services = new ServiceCollection();
services.AddApplication();
services.AddInfrastructure(dbPath);

using var serviceProvider = services.BuildServiceProvider(
    new ServiceProviderOptions
    {
        ValidateScopes = true,
        ValidateOnBuild = true
    });

var options = serviceProvider.GetRequiredService<DatabaseOptions>();
var connectionFactory = serviceProvider.GetRequiredService<IDbConnectionFactory>();
var initializer = serviceProvider.GetRequiredService<DatabaseInitializer>();

Console.WriteLine($"DI Resolve thành công: {connectionFactory.GetType().Name}, {initializer.GetType().Name}");
Console.WriteLine($"Đường dẫn Database: {options.DatabasePath}");

await initializer.InitializeAsync();

var sqliteVersion = await initializer.GetSqliteVersionAsync();
Console.WriteLine($"SQLite Version: {sqliteVersion}");

using var connection = await connectionFactory.CreateOpenConnectionAsync();

const string upsertCheckSql = """
    INSERT INTO AppMetadata (Key, Value, UpdatedAt)
    VALUES (@Key, @Value, @UpdatedAt)
    ON CONFLICT(Key) DO UPDATE SET
        Value = excluded.Value,
        UpdatedAt = excluded.UpdatedAt;
    """;

var now = DateTime.UtcNow.ToString("O");
await connection.ExecuteAsync(
    upsertCheckSql,
    new
    {
        Key = "LastConnectionCheck",
        Value = "OK (via DI)",
        UpdatedAt = now
    });

const string selectSql = """
    SELECT Key, Value, UpdatedAt
    FROM AppMetadata
    ORDER BY Key;
    """;

var rows = await connection.QueryAsync<MetadataRow>(selectSql);

Console.WriteLine();
Console.WriteLine("Dữ liệu đọc qua Dapper (bảng AppMetadata):");
foreach (var row in rows)
{
    Console.WriteLine($"  - {row.Key} = {row.Value} (UpdatedAt: {row.UpdatedAt})");
}

Console.WriteLine();
Console.WriteLine($"File Database tồn tại: {File.Exists(options.DatabasePath)}");
Console.WriteLine("KẾT QUẢ: DI Container, SQLite và Dapper hoạt động thành công!");

file sealed record MetadataRow(string Key, string Value, string UpdatedAt);
