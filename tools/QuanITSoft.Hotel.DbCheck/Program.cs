using Microsoft.Extensions.DependencyInjection;
using QuanITSoft.Hotel.Application;
using QuanITSoft.Hotel.Application.Interfaces;
using QuanITSoft.Hotel.Infrastructure;
using QuanITSoft.Hotel.Infrastructure.Data;

Console.OutputEncoding = System.Text.Encoding.UTF8;

var dbPath = args.Length > 0 ? args[0] : null;

Console.WriteLine("=== KIỂM TRA SEED PRODUCTS MẶC ĐỊNH ===");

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
var bookingService = serviceProvider.GetRequiredService<IBookingService>();

await initializer.InitializeAsync();

var units = await productService.GetUnitsAsync();
var allProducts = await productService.GetListAsync(null);
var bookingProducts = await bookingService.GetAvailableServiceProductsAsync();

Console.WriteLine($"Đơn vị tính ({units.Count}): {string.Join(", ", units.Select(u => u.Name))}");
Console.WriteLine($"Tổng dịch vụ trong Setup: {allProducts.Count} | Hiển thị khi Đặt phòng: {bookingProducts.Count}");

foreach (var p in bookingProducts)
{
    Console.WriteLine($"  - [{p.Id}] {p.Name} | {p.PriceOutputText} ({p.UnitName})");
}

if (bookingProducts.Count < 13)
{
    Console.Error.WriteLine("KIỂM TRA SEED PRODUCTS THẤT BẠI!");
    return 1;
}

Console.WriteLine("KẾT QUẢ: Nạp sẵn danh sách dịch vụ mặc định THÀNH CÔNG!");
return 0;
