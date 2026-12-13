using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using QuanITSoft.Hotel.Application.Interfaces;
using QuanITSoft.Hotel.Application.Services;

namespace QuanITSoft.Hotel.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddSingleton<ILicenseLimitProvider, DefaultLicenseLimitProvider>();
        services.AddTransient<IAuthService, AuthService>();
        services.AddTransient<IBillService, BillService>();
        services.AddTransient<IRoomTypeService, RoomTypeService>();
        services.AddTransient<IRoomService, RoomService>();
        services.AddTransient<IBookingService, BookingService>();
        services.AddTransient<IProductService, ProductService>();
        services.AddTransient<INoteBookService, NoteBookService>();
        services.AddTransient<ICostService, CostService>();

        return services;
    }
}
