using Microsoft.Extensions.DependencyInjection;
using QuanITSoft.Hotel.Application;
using QuanITSoft.Hotel.Application.DTOs.Products;
using QuanITSoft.Hotel.Application.DTOs.StayBook;
using QuanITSoft.Hotel.Application.Interfaces;
using QuanITSoft.Hotel.Infrastructure;
using QuanITSoft.Hotel.Infrastructure.Data;

Console.OutputEncoding = System.Text.Encoding.UTF8;

var dbPath = args.Length > 0 ? args[0] : null;

Console.WriteLine("=== KIỂM TRA 3 MODULE MỚI: DỊCH VỤ + SỔ LƯU TRÚ + ĐỔI MẬT KHẨU ===");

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
var productService = serviceProvider.GetRequiredService<IProductService>();
var noteBookService = serviceProvider.GetRequiredService<INoteBookService>();
var authService = serviceProvider.GetRequiredService<IAuthService>();

await initializer.InitializeAsync();

// 1. Dịch vụ (Products + Units)
var units = await productService.GetUnitsAsync();
Console.WriteLine($"Đơn vị tính hiện có: {units.Count} ({string.Join(", ", units.Select(u => u.Name))})");

var blockSystemDelete = await productService.DeleteAsync(1, "admin");
Console.WriteLine($"Bảo vệ không cho xóa Tiền giờ (ID=1): Succeeded={blockSystemDelete.Succeeded} ({blockSystemDelete.Message})");
if (blockSystemDelete.Succeeded) return 1;

var addProduct = await productService.AddAsync(new SaveProductRequest(0, "Nước suối Test", 2, "Chai", 5000, 10000, "Test tự động", "admin"));
var products = await productService.GetListAsync("Nước suối Test");
var added = products.FirstOrDefault();
if (!addProduct.Succeeded || added is null) return 1;

var updateProduct = await productService.UpdateAsync(new SaveProductRequest(added.Id, "Nước suối Test 500ml", 2, "Chai", 5000, 12000, "Đã cập nhật", "admin"));
var deleteProduct = await productService.DeleteAsync(added.Id, "admin");
Console.WriteLine($"Dịch vụ CRUD: Add={addProduct.Succeeded}, Update={updateProduct.Succeeded}, Delete={deleteProduct.Succeeded}");
if (!updateProduct.Succeeded || !deleteProduct.Succeeded) return 1;

// 2. Sổ lưu trú (NoteBooks)
var monthStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
var monthEnd = monthStart.AddMonths(1).AddDays(-1);
var stayList = await noteBookService.GetListAsync(monthStart, monthEnd, null, 1, 10);
Console.WriteLine($"Sổ lưu trú tháng này: {stayList.TotalCount} dòng");

if (stayList.Items.Count > 0)
{
    var first = stayList.Items[0];
    var updateStay = await noteBookService.UpdateAsync(new UpdateStayBookRequest(
        first.Id, "Nguyễn Văn A", "Nam", "1992", "Việt Nam", "092092001234", "Cần Thơ", "Đã cập nhật CCCD", "levan"));
    Console.WriteLine($"Cập nhật Sổ lưu trú #{first.Id}: {updateStay.Succeeded} ({updateStay.Message})");
    if (!updateStay.Succeeded) return 1;
}

// 3. Đổi mật khẩu (PBKDF2)
var wrongCurrent = await authService.ChangePasswordAsync("levan", "sai-mk", "654321", "654321");
Console.WriteLine($"Đổi MK sai mật khẩu cũ: Succeeded={wrongCurrent.Succeeded} ({wrongCurrent.Message})");
if (wrongCurrent.Succeeded) return 1;

var changeOk = await authService.ChangePasswordAsync("levan", "123456", "654321", "654321");
var loginNew = await authService.LoginAsync("levan", "654321");
var restoreOk = await authService.ChangePasswordAsync("levan", "654321", "123456", "123456");
Console.WriteLine($"Đổi MK & đăng nhập lại: Change={changeOk.Succeeded}, LoginNew={loginNew.Succeeded}, Restore={restoreOk.Succeeded}");
if (!changeOk.Succeeded || !loginNew.Succeeded || !restoreOk.Succeeded) return 1;

Console.WriteLine("KẾT QUẢ: Toàn bộ kiểm tra Dịch vụ + Sổ lưu trú + Đổi mật khẩu đều THÀNH CÔNG!");
return 0;
