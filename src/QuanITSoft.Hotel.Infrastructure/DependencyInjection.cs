using Microsoft.Extensions.DependencyInjection;
using QuanITSoft.Hotel.Application.Interfaces;
using QuanITSoft.Hotel.Infrastructure.Data;
using QuanITSoft.Hotel.Infrastructure.Repositories;
using QuanITSoft.Hotel.Infrastructure.Security;

namespace QuanITSoft.Hotel.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        string? databasePath = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        var databaseOptions = new DatabaseOptions(databasePath);

        services.AddSingleton(databaseOptions);
        services.AddSingleton<IDbConnectionFactory, SqliteConnectionFactory>();
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<DatabaseInitializer>();

        // Repositories (Dapper)
        services.AddTransient<IUserRepository, UserRepository>();
        services.AddTransient<IBillRepository, BillRepository>();
        services.AddTransient<IRoomTypeRepository, RoomTypeRepository>();
        services.AddTransient<IRoomRepository, RoomRepository>();
        services.AddTransient<IBookingRepository, BookingRepository>();
        services.AddTransient<IProductRepository, ProductRepository>();
        services.AddTransient<INoteBookRepository, NoteBookRepository>();
        services.AddTransient<ICostRepository, CostRepository>();

        return services;
    }
}
