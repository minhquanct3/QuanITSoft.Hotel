using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using QuanITSoft.Hotel.Infrastructure.Data;
using Serilog;

namespace QuanITSoft.Hotel.Desktop.ViewModels;

public sealed partial class MainViewModel : ObservableObject
{
    private readonly DatabaseOptions _databaseOptions;
    private readonly DatabaseInitializer _databaseInitializer;

    [ObservableProperty]
    private string _windowTitle = "QuanITSoft Hotel - Quản lý Khách sạn & Nhà nghỉ";

    [ObservableProperty]
    private string _selectedMenuKey = "Overview";

    [ObservableProperty]
    private string _currentSectionTitle = "Tổng quan hệ thống";

    [ObservableProperty]
    private string _currentSectionDescription = "Bảng điều khiển trung tâm theo dõi tình trạng phòng, khách lưu trú và doanh thu trong ngày.";

    [ObservableProperty]
    private string _databaseStatus = "Đang kiểm tra kết nối SQLite...";

    [ObservableProperty]
    private string _databasePath;

    [ObservableProperty]
    private string _lastCheckedAt = "Chưa kiểm tra";

    [ObservableProperty]
    private bool _isCheckingDatabase;

    public MainViewModel(
        DatabaseOptions databaseOptions,
        DatabaseInitializer databaseInitializer)
    {
        ArgumentNullException.ThrowIfNull(databaseOptions);
        ArgumentNullException.ThrowIfNull(databaseInitializer);

        _databaseOptions = databaseOptions;
        _databaseInitializer = databaseInitializer;
        _databasePath = _databaseOptions.DatabasePath;
    }

    [RelayCommand]
    private void SelectMenu(string? menuKey)
    {
        if (string.IsNullOrWhiteSpace(menuKey))
        {
            return;
        }

        SelectedMenuKey = menuKey;

        (CurrentSectionTitle, CurrentSectionDescription) = menuKey switch
        {
            "Overview" => (
                "Tổng quan hệ thống",
                "Bảng điều khiển trung tâm theo dõi tình trạng phòng, khách lưu trú và doanh thu trong ngày."),
            "Rooms" => (
                "Quản lý phòng & Sơ đồ phòng",
                "Quản lý danh mục loại phòng, giá phòng theo giờ/ngày và trạng thái phòng trống, đang ở, đang dọn."),
            "Guests" => (
                "Khách lưu trú & Nhận/Trả phòng",
                "Quản lý thông tin khách lưu trú, thủ tục nhận phòng (Check-in), trả phòng (Check-out) và dịch vụ đi kèm."),
            "Invoices" => (
                "Hóa đơn & Tính tiền phòng",
                "Tính tiền phòng tự động, quản lý phụ thu/dịch vụ, in hóa đơn và theo dõi thu chi."),
            "Settings" => (
                "Cài đặt hệ thống",
                "Thiết lập thông tin khách sạn/nhà nghỉ, cấu hình đơn giá và sao lưu cơ sở dữ liệu SQLite."),
            _ => (
                "Tổng quan hệ thống",
                "Bảng điều khiển trung tâm theo dõi tình trạng phòng, khách lưu trú và doanh thu trong ngày.")
        };
    }

    [RelayCommand]
    private async Task CheckDatabaseAsync()
    {
        if (IsCheckingDatabase)
        {
            return;
        }

        try
        {
            IsCheckingDatabase = true;
            DatabaseStatus = "Đang kiểm tra kết nối SQLite...";

            var sqliteVersion = await _databaseInitializer.GetSqliteVersionAsync();
            DatabaseStatus = $"Đã kết nối SQLite {sqliteVersion}";
            LastCheckedAt = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss");

            Log.Information("Kiểm tra kết nối SQLite thành công. Version: {SqliteVersion}", sqliteVersion);
        }
        catch (Exception ex)
        {
            DatabaseStatus = $"Lỗi kết nối Database: {ex.Message}";
            LastCheckedAt = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss");

            Log.Error(ex, "Kiểm tra kết nối SQLite thất bại");
        }
        finally
        {
            IsCheckingDatabase = false;
        }
    }
}
