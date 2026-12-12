using Microsoft.Extensions.DependencyInjection;

namespace QuanITSoft.Hotel.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        // Đăng ký các Application Services (Use Cases) tại đây khi phát triển các chức năng nghiệp vụ.
        // Lưu ý cho WPF Desktop: ưu tiên AddTransient hoặc AddSingleton cho Service không giữ trạng thái
        // để tránh lỗi scope khi inject vào ViewModel.

        return services;
    }
}
