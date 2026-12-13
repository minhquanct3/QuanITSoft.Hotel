using Microsoft.Extensions.DependencyInjection;
using QuanITSoft.Hotel.Application;
using QuanITSoft.Hotel.Application.DTOs.Costs;
using QuanITSoft.Hotel.Application.Interfaces;
using QuanITSoft.Hotel.Infrastructure;
using QuanITSoft.Hotel.Infrastructure.Data;

Console.OutputEncoding = System.Text.Encoding.UTF8;

var dbPath = args.Length > 0 ? args[0] : null;

Console.WriteLine("=== KIỂM TRA PHIẾU THU - CHI (COSTS + DAPPER) ===");

var services = new ServiceCollection();
services.AddApplication();
services.AddInfrastructure(dbPath);

using var serviceProvider = services.BuildServiceProvider(
    new ServiceProviderOptions
    {
        ValidateScopes = true,
        ValidateOnBuild = true
    });

var initializer = serviceProvider.GetRequiredService<DatabaseInitializer>();
var costService = serviceProvider.GetRequiredService<ICostService>();

await initializer.InitializeAsync();

var today = DateTime.Today;
var addThu = await costService.AddAsync(new SaveCostRequest(0, today, 1, "Thu tiền cọc đặt phòng", 500_000m, "Test thu", "admin"));
var addChi = await costService.AddAsync(new SaveCostRequest(0, today, 2, "Mua nước suối nhập kho", 180_000m, "Test chi", "admin"));
if (!addThu.Succeeded || !addChi.Succeeded)
{
    Console.Error.WriteLine("THÊM PHIẾU THU CHI THẤT BẠI!");
    return 1;
}

var monthStart = new DateTime(today.Year, today.Month, 1);
var monthEnd = monthStart.AddMonths(1).AddDays(-1);
var list = await costService.GetListAsync(monthStart, monthEnd, 0, null, 1, 10);
Console.WriteLine($"Danh sách Thu-Chi: {list.TotalCount} phiếu | Tổng thu: {list.TotalReceipt:N0} đ | Tổng chi: {list.TotalExpense:N0} đ");

if (list.TotalCount < 2 || list.TotalReceipt < 500_000m || list.TotalExpense < 180_000m)
{
    Console.Error.WriteLine("TRUY VẤN TỔNG THU CHI THẤT BẠI!");
    return 1;
}

var first = list.Items[0];
var update = await costService.UpdateAsync(new SaveCostRequest(first.Id, today, (int)first.TypeId, first.Content + " (Đã sửa)", first.Value + 10_000m, "Updated", "admin"));
var delete1 = await costService.DeleteAsync(list.Items[0].Id, "admin");
var delete2 = await costService.DeleteAsync(list.Items[1].Id, "admin");

Console.WriteLine($"Update={update.Succeeded} | Delete1={delete1.Succeeded} | Delete2={delete2.Succeeded}");
if (!update.Succeeded || !delete1.Succeeded || !delete2.Succeeded)
{
    Console.Error.WriteLine("CẬP NHẬT / XÓA PHIẾU THU CHI THẤT BẠI!");
    return 1;
}

Console.WriteLine("KẾT QUẢ: Toàn bộ kiểm tra Phiếu Thu - Chi đều THÀNH CÔNG!");
return 0;
