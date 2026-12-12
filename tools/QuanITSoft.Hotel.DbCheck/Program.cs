using Dapper;
using Microsoft.Extensions.DependencyInjection;
using QuanITSoft.Hotel.Application;
using QuanITSoft.Hotel.Application.DTOs.Rooms;
using QuanITSoft.Hotel.Application.Interfaces;
using QuanITSoft.Hotel.Infrastructure;
using QuanITSoft.Hotel.Infrastructure.Data;

Console.OutputEncoding = System.Text.Encoding.UTF8;

var dbPath = args.Length > 0 ? args[0] : null;

Console.WriteLine("=== KIỂM TRA DI + SQLITE + DAPPER + ĐĂNG NHẬP + TỔNG QUAN + THIẾT LẬP ===");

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
var initializer = serviceProvider.GetRequiredService<DatabaseInitializer>();
var authService = serviceProvider.GetRequiredService<IAuthService>();
var billService = serviceProvider.GetRequiredService<IBillService>();
var roomTypeService = serviceProvider.GetRequiredService<IRoomTypeService>();
var roomService = serviceProvider.GetRequiredService<IRoomService>();

await initializer.InitializeAsync();
Console.WriteLine($"Database: {options.DatabasePath}");
Console.WriteLine($"SQLite Version: {await initializer.GetSqliteVersionAsync()}");

// 1. Auth check
var adminOk = await authService.LoginAsync("admin", "123456");
var levanOk = await authService.LoginAsync("levan", "123456");
if (!adminOk.Succeeded || !levanOk.Succeeded)
{
    Console.Error.WriteLine("KIỂM TRA ĐĂNG NHẬP THẤT BẠI!");
    return 1;
}

// 2. RoomTypes check
var roomTypes = await roomTypeService.GetAllAsync();
Console.WriteLine($"RoomTypes hiện có: {roomTypes.Count} loại ({string.Join(", ", roomTypes.Select(r => r.Name))})");
if (roomTypes.Count < 2)
{
    Console.Error.WriteLine("KIỂM TRA ROOMTYPES THẤT BẠI!");
    return 1;
}

var firstType = roomTypes[0];
var updateTypeResult = await roomTypeService.UpdateAsync(new UpdateRoomTypeRequest(
    firstType.Id,
    firstType.FirstTime,
    firstType.NextHour,
    firstType.FullDay,
    firstType.FullDayDoi,
    firstType.SurchargeHour,
    firstType.SurchargeHourDoi,
    firstType.RoundingTime,
    firstType.Note));
Console.WriteLine($"Update RoomType: {updateTypeResult.Succeeded} - {updateTypeResult.Message}");

// 3. Rooms CRUD check
var addRoomResult = await roomService.AddAsync(new SaveRoomRequest(0, "Phòng Test 999", 2, "Kiểm thử tự động", "admin"));
Console.WriteLine($"Add Room: {addRoomResult.Succeeded} - {addRoomResult.Message}");

var rooms = await roomService.GetListAsync("Test 999");
var createdRoom = rooms.FirstOrDefault();
if (createdRoom is null || createdRoom.FType != 2)
{
    Console.Error.WriteLine("KIỂM TRA ADD ROOM THẤT BẠI!");
    return 1;
}

var updateRoomResult = await roomService.UpdateAsync(new SaveRoomRequest(createdRoom.Id, "Phòng Test 999B", 1, "Đã cập nhật", "admin"));
var deleteRoomResult = await roomService.DeleteAsync(createdRoom.Id, "admin");
Console.WriteLine($"Update Room: {updateRoomResult.Succeeded} | Delete Room: {deleteRoomResult.Succeeded}");

// 4. Overview Bills check
var monthStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
var monthEnd = monthStart.AddMonths(1).AddDays(-1);
var queryResult = await billService.GetPaidBillsAsync(monthStart, monthEnd, null, 1, 10);
Console.WriteLine($"Tổng quan tháng này: {queryResult.TotalCount} hóa đơn | Doanh thu: {queryResult.TotalRevenue:N0} đ");

if (!updateTypeResult.Succeeded || !addRoomResult.Succeeded || !updateRoomResult.Succeeded || !deleteRoomResult.Succeeded)
{
    Console.Error.WriteLine("KIỂM TRA THẤT BẠI!");
    return 1;
}

Console.WriteLine("KẾT QUẢ: Toàn bộ kiểm tra Đăng nhập + Tổng quan + Thiết lập tiền giờ + Thiết lập phòng đều THÀNH CÔNG!");
return 0;
