using Dapper;
using Microsoft.Extensions.DependencyInjection;
using QuanITSoft.Hotel.Application;
using QuanITSoft.Hotel.Application.DTOs.Rooms;
using QuanITSoft.Hotel.Application.Interfaces;
using QuanITSoft.Hotel.Infrastructure;
using QuanITSoft.Hotel.Infrastructure.Data;

Console.OutputEncoding = System.Text.Encoding.UTF8;

var dbPath = args.Length > 0 ? args[0] : null;

Console.WriteLine("=== KIỂM TRA BẢNG AppLicenseMetadata & GIỚI HẠN MaxRooms ===");

var services = new ServiceCollection();
services.AddApplication();
services.AddInfrastructure(dbPath);

using var serviceProvider = services.BuildServiceProvider(
    new ServiceProviderOptions
    {
        ValidateScopes = true,
        ValidateOnBuild = true
    });

var connectionFactory = serviceProvider.GetRequiredService<IDbConnectionFactory>();
var initializer = serviceProvider.GetRequiredService<DatabaseInitializer>();
var roomService = serviceProvider.GetRequiredService<IRoomService>();

await initializer.InitializeAsync();

using var connection = await connectionFactory.CreateOpenConnectionAsync();
var licenseRow = await connection.QuerySingleOrDefaultAsync<(long Id, string LicenseKey, string LastRunTime)>(
    "SELECT Id, LicenseKey, LastRunTime FROM AppLicenseMetadata WHERE Id = 1;");

Console.WriteLine($"AppLicenseMetadata Row: Id={licenseRow.Id}, HasKey={!string.IsNullOrEmpty(licenseRow.LicenseKey)}");
if (licenseRow.Id != 1)
{
    Console.Error.WriteLine("THIẾU DÒNG MẶC ĐỊNH TRONG AppLicenseMetadata!");
    return 1;
}

// DefaultLicenseLimitProvider có MaxRooms = 10, hiện có >= 24 phòng nên AddAsync phải chặn
var addBlocked = await roomService.AddAsync(new SaveRoomRequest(0, "Phòng Test Limit", 1, null, "admin"));
Console.WriteLine($"Kiểm tra chặn MaxRooms=10 (khi đang có >=24 phòng): Succeeded={addBlocked.Succeeded} | Message={addBlocked.Message}");
if (addBlocked.Succeeded)
{
    Console.Error.WriteLine("GIỚI HẠN MaxRooms KHÔNG HOẠT ĐỘNG!");
    return 1;
}

Console.WriteLine("KẾT QUẢ: Bảng AppLicenseMetadata và giới hạn MaxRooms hoạt động chính xác!");
return 0;
