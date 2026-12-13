using System.IO;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using QuanITSoft.Hotel.Application;
using QuanITSoft.Hotel.Application.Interfaces;
using QuanITSoft.Hotel.Desktop.Services;
using QuanITSoft.Hotel.Desktop.ViewModels;
using QuanITSoft.Hotel.Desktop.Views;
using QuanITSoft.Hotel.Infrastructure;
using QuanITSoft.Hotel.Infrastructure.Data;
using Serilog;

namespace QuanITSoft.Hotel.Desktop;

public partial class App : System.Windows.Application
{
    private ServiceProvider? _serviceProvider;

    public App()
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
    }

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        ConfigureLogging();

        try
        {
            Log.Information("Khởi động ứng dụng QuanITSoft Hotel Desktop");

            var services = new ServiceCollection();
            ConfigureServices(services);

            _serviceProvider = services.BuildServiceProvider(
                new ServiceProviderOptions
                {
                    ValidateScopes = true,
                    ValidateOnBuild = true
                });

            var initializer = _serviceProvider.GetRequiredService<DatabaseInitializer>();
            await initializer.InitializeAsync();
            Log.Information("Khởi tạo cơ sở dữ liệu SQLite thành công");

            var licenseService = _serviceProvider.GetRequiredService<HotelLicenseService>();
            var licenseResult = await licenseService.CheckCurrentLicenseAsync();
            if (!licenseResult.IsValid)
            {
                Log.Warning("Kiểm tra bản quyền không hợp lệ: {Status} - {Message}", licenseResult.Status, licenseResult.Message);

                var activationWindow = _serviceProvider.GetRequiredService<ActivationWindow>();
                if (activationWindow.DataContext is ActivationViewModel activationVm)
                {
                    activationVm.SetInitialStatus(licenseResult.Message);
                }

                var activated = activationWindow.ShowDialog() == true;
                if (!activated || HotelLicenseService.CurrentLicense is null)
                {
                    Log.Information("Người dùng thoát màn hình kích hoạt bản quyền");
                    Shutdown(0);
                    return;
                }
            }

            var loginWindow = _serviceProvider.GetRequiredService<LoginWindow>();
            var loginViewModel = (LoginViewModel)loginWindow.DataContext;

            var loginSucceeded = loginWindow.ShowDialog() == true;
            if (!loginSucceeded || loginViewModel.AuthenticatedUser is null)
            {
                Log.Information("Người dùng đóng màn hình đăng nhập");
                Shutdown(0);
                return;
            }

            var mainViewModel = _serviceProvider.GetRequiredService<MainViewModel>();
            mainViewModel.SetCurrentUser(loginViewModel.AuthenticatedUser);

            var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
            MainWindow = mainWindow;
            ShutdownMode = ShutdownMode.OnMainWindowClose;
            mainWindow.Show();

            await mainViewModel.CheckDatabaseCommand.ExecuteAsync(null);
            await mainViewModel.InitializeWorkspaceAsync();
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Lỗi nghiêm trọng khi khởi động QuanITSoft Hotel Desktop");
            MessageBox.Show(
                $"Không thể khởi động ứng dụng:\n{ex.Message}",
                "QuanITSoft Hotel - Lỗi khởi động",
                MessageBoxButton.OK,
                MessageBoxImage.Error);

            Shutdown(-1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Log.Information("Đóng ứng dụng QuanITSoft Hotel Desktop");
        _serviceProvider?.Dispose();
        Log.CloseAndFlush();
        base.OnExit(e);
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        // Desktop Licensing & Services (đăng ký trước AddApplication để RoomService nhận HotelLicenseService)
        services.AddSingleton<HotelLicenseService>();
        services.AddSingleton<ILicenseLimitProvider>(sp => sp.GetRequiredService<HotelLicenseService>());
        services.AddSingleton<LoginCredentialStore>();

        services.AddApplication();
        services.AddInfrastructure();

        // ViewModels
        services.AddTransient<ActivationViewModel>();
        services.AddTransient<LoginViewModel>();
        services.AddSingleton<OverviewViewModel>();
        services.AddSingleton<BookingViewModel>();
        services.AddSingleton<StayBookViewModel>();
        services.AddSingleton<CashVoucherViewModel>();
        services.AddSingleton<HourlyRateSetupViewModel>();
        services.AddSingleton<RoomSetupViewModel>();
        services.AddSingleton<ServiceSetupViewModel>();
        services.AddSingleton<MainViewModel>();

        // Views
        services.AddTransient<ActivationWindow>();
        services.AddTransient<LoginWindow>();
        services.AddSingleton<MainWindow>();
    }

    private static void ConfigureLogging()
    {
        var logDirectory = Path.Combine(AppContext.BaseDirectory, "Logs");
        Directory.CreateDirectory(logDirectory);

        var logFilePath = Path.Combine(logDirectory, "hotel-.log");

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.File(
                path: logFilePath,
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 14,
                outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
            .CreateLogger();
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Log.Error(e.Exception, "Lỗi chưa được xử lý trên giao diện WPF");
        MessageBox.Show(
            $"Đã xảy ra lỗi ngoài ý muốn:\n{e.Exception.Message}",
            "QuanITSoft Hotel - Thông báo lỗi",
            MessageBoxButton.OK,
            MessageBoxImage.Error);

        e.Handled = true;
    }
}
