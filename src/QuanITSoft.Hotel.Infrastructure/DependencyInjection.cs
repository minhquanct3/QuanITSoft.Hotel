using Microsoft.Extensions.DependencyInjection;
using QuanITSoft.Hotel.Infrastructure.Data;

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
        services.AddSingleton<DatabaseInitializer>();

        // Đăng ký các Repository (Dapper) tại đây khi triển khai các nghiệp vụ cụ thể.

        return services;
    }
}
