using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using QuanITSoft.Hotel.Application.DTOs.Auth;
using QuanITSoft.Hotel.Application.Interfaces;
using QuanITSoft.Hotel.Core.Enums;
using QuanITSoft.Hotel.Desktop.Models;
using QuanITSoft.Hotel.Desktop.Services;
using QuanITSoft.Hotel.Desktop.Views;
using QuanITSoft.Hotel.Desktop.Views.Pages;
using QuanITSoft.Hotel.Infrastructure.Data;
using QuanITSoft.Licensing;
using Serilog;

namespace QuanITSoft.Hotel.Desktop.ViewModels;

public sealed partial class MainViewModel : ObservableObject
{
    private const double ExpandedSidebarWidth = 240;
    private const double CollapsedSidebarWidth = 68;

    private static readonly HashSet<string> AdminOnlyMenuKeys = new(StringComparer.Ordinal)
    {
        "HourlyRateSetup"
    };

    private readonly DatabaseOptions _databaseOptions;
    private readonly DatabaseInitializer _databaseInitializer;
    private readonly IAuthService _authService;
    private readonly LoginCredentialStore _credentialStore;
    private readonly OverviewViewModel _overviewViewModel;
    private readonly BookingViewModel _bookingViewModel;
    private readonly StayBookViewModel _stayBookViewModel;
    private readonly CashVoucherViewModel _cashVoucherViewModel;
    private readonly HourlyRateSetupViewModel _hourlyRateSetupViewModel;
    private readonly RoomSetupViewModel _roomSetupViewModel;
    private readonly ServiceSetupViewModel _serviceSetupViewModel;

    [ObservableProperty]
    private string _windowTitle = "Lê Vân Hotel - Quản lý Khách sạn & Nhà nghỉ";

    [ObservableProperty]
    private string _selectedMenuKey = "Overview";

    [ObservableProperty]
    private string _currentSectionTitle = "Tổng quan";

    [ObservableProperty]
    private string _currentSectionDescription = "Tổng hợp nhanh tình trạng phòng, khách lưu trú và doanh thu trong ngày.";

    [ObservableProperty]
    private string _databaseStatus = "Đang kiểm tra kết nối SQLite...";

    [ObservableProperty]
    private string _databasePath;

    [ObservableProperty]
    private string _lastCheckedAt = "Chưa kiểm tra";

    [ObservableProperty]
    private bool _isCheckingDatabase;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SidebarWidth))]
    [NotifyPropertyChangedFor(nameof(ToggleSidebarTooltip))]
    [NotifyPropertyChangedFor(nameof(IsCatalogSubMenuVisible))]
    [NotifyPropertyChangedFor(nameof(IsSettingsSubMenuVisible))]
    private bool _isSidebarExpanded = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CatalogChevronIcon))]
    [NotifyPropertyChangedFor(nameof(IsCatalogSubMenuVisible))]
    private bool _isCatalogGroupExpanded = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SettingsChevronIcon))]
    [NotifyPropertyChangedFor(nameof(IsSettingsSubMenuVisible))]
    private bool _isSettingsGroupExpanded = false;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CurrentUserSummary))]
    private string _currentUserFullName = "Chưa đăng nhập";

    [ObservableProperty]
    private string _currentUserUsername = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CurrentUserSummary))]
    private string _currentUserRoleName = string.Empty;

    [ObservableProperty]
    private bool _isAdmin;

    public string LicenseSummaryText
    {
        get
        {
            var license = HotelLicenseService.CurrentLicense;
            if (license is null)
            {
                return "Bản quyền: Chưa kích hoạt";
            }

            var maxRooms = license.GetFeatureInt("MaxRooms", 10);
            var expiry = license.ExpiryDate == DateTime.MaxValue
                ? "Vĩnh viễn"
                : license.ExpiryDate.ToString("dd/MM/yyyy");
            return $"Bản quyền: {license.CustomerName} | Gói {license.Edition} (Tối đa {maxRooms} phòng, HSD: {expiry})";
        }
    }

    [ObservableProperty]
    private WorkspaceTabItem? _selectedTab;

    public ObservableCollection<WorkspaceTabItem> OpenTabs { get; } = new();

    public double SidebarWidth => IsSidebarExpanded ? ExpandedSidebarWidth : CollapsedSidebarWidth;

    public string ToggleSidebarTooltip => IsSidebarExpanded ? "Thu gọn menu trái" : "Mở rộng menu trái";

    public string CatalogChevronIcon => IsCatalogGroupExpanded ? "\uE70D" : "\uE76C";

    public string SettingsChevronIcon => IsSettingsGroupExpanded ? "\uE70D" : "\uE76C";

    public bool IsCatalogSubMenuVisible => IsSidebarExpanded && IsCatalogGroupExpanded;

    public bool IsSettingsSubMenuVisible => IsSidebarExpanded && IsSettingsGroupExpanded;

    public string CurrentUserSummary => string.IsNullOrWhiteSpace(CurrentUserRoleName)
        ? CurrentUserFullName
        : $"{CurrentUserFullName} ({CurrentUserRoleName})";

    public MainViewModel(
        DatabaseOptions databaseOptions,
        DatabaseInitializer databaseInitializer,
        IAuthService authService,
        LoginCredentialStore credentialStore,
        OverviewViewModel overviewViewModel,
        BookingViewModel bookingViewModel,
        StayBookViewModel stayBookViewModel,
        CashVoucherViewModel cashVoucherViewModel,
        HourlyRateSetupViewModel hourlyRateSetupViewModel,
        RoomSetupViewModel roomSetupViewModel,
        ServiceSetupViewModel serviceSetupViewModel)
    {
        ArgumentNullException.ThrowIfNull(databaseOptions);
        ArgumentNullException.ThrowIfNull(databaseInitializer);
        ArgumentNullException.ThrowIfNull(authService);
        ArgumentNullException.ThrowIfNull(credentialStore);
        ArgumentNullException.ThrowIfNull(overviewViewModel);
        ArgumentNullException.ThrowIfNull(bookingViewModel);
        ArgumentNullException.ThrowIfNull(stayBookViewModel);
        ArgumentNullException.ThrowIfNull(cashVoucherViewModel);
        ArgumentNullException.ThrowIfNull(hourlyRateSetupViewModel);
        ArgumentNullException.ThrowIfNull(roomSetupViewModel);
        ArgumentNullException.ThrowIfNull(serviceSetupViewModel);

        _databaseOptions = databaseOptions;
        _databaseInitializer = databaseInitializer;
        _authService = authService;
        _credentialStore = credentialStore;
        _overviewViewModel = overviewViewModel;
        _bookingViewModel = bookingViewModel;
        _stayBookViewModel = stayBookViewModel;
        _cashVoucherViewModel = cashVoucherViewModel;
        _hourlyRateSetupViewModel = hourlyRateSetupViewModel;
        _roomSetupViewModel = roomSetupViewModel;
        _serviceSetupViewModel = serviceSetupViewModel;
        _databasePath = _databaseOptions.DatabasePath;

        _bookingViewModel.BillPaidAsync += async () =>
        {
            await _overviewViewModel.LoadAsync();
            await _stayBookViewModel.LoadAsync();
        };

        OpenOrFocusTab("Overview");
    }

    public Task InitializeWorkspaceAsync()
    {
        return _overviewViewModel.LoadAsync();
    }

    partial void OnSelectedTabChanged(WorkspaceTabItem? value)
    {
        if (value is null)
        {
            return;
        }

        SelectedMenuKey = value.Key;
        CurrentSectionTitle = value.Title;
        CurrentSectionDescription = value.Description;
    }

    public void SetCurrentUser(AuthenticatedUserDto user)
    {
        ArgumentNullException.ThrowIfNull(user);

        CurrentUserFullName = user.FullName;
        CurrentUserUsername = user.Username;
        CurrentUserRoleName = user.RoleDisplayName;
        IsAdmin = user.Role == UserRole.Admin;
        OnPropertyChanged(nameof(LicenseSummaryText));
        _bookingViewModel.ActorUsername = user.Username;
        _stayBookViewModel.ActorUsername = user.Username;
        _cashVoucherViewModel.ActorUsername = user.Username;
        _roomSetupViewModel.ActorUsername = user.Username;
        _serviceSetupViewModel.ActorUsername = user.Username;

        if (!IsAdmin)
        {
            var adminTabs = OpenTabs.Where(t => AdminOnlyMenuKeys.Contains(t.Key)).ToList();
            foreach (var tab in adminTabs)
            {
                OpenTabs.Remove(tab);
            }

            if (SelectedTab is null || AdminOnlyMenuKeys.Contains(SelectedTab.Key))
            {
                OpenOrFocusTab("Overview");
            }
        }
    }

    [RelayCommand]
    private void ToggleSidebar()
    {
        IsSidebarExpanded = !IsSidebarExpanded;
    }

    [RelayCommand]
    private void ToggleCatalogGroup()
    {
        if (!IsSidebarExpanded)
        {
            IsSidebarExpanded = true;
            IsCatalogGroupExpanded = true;
            return;
        }

        IsCatalogGroupExpanded = !IsCatalogGroupExpanded;
    }

    [RelayCommand]
    private void ToggleSettingsGroup()
    {
        if (!IsSidebarExpanded)
        {
            IsSidebarExpanded = true;
            IsSettingsGroupExpanded = true;
            return;
        }

        IsSettingsGroupExpanded = !IsSettingsGroupExpanded;
    }

    [RelayCommand]
    private void SelectMenu(string? menuKey)
    {
        if (string.IsNullOrWhiteSpace(menuKey))
        {
            return;
        }

        if (AdminOnlyMenuKeys.Contains(menuKey) && !IsAdmin)
        {
            return;
        }

        OpenOrFocusTab(menuKey);
    }

    [RelayCommand]
    private void CloseTab(WorkspaceTabItem? tab)
    {
        if (tab is null || !tab.CanClose)
        {
            return;
        }

        var index = OpenTabs.IndexOf(tab);
        if (index < 0)
        {
            return;
        }

        var wasSelected = ReferenceEquals(SelectedTab, tab);
        OpenTabs.RemoveAt(index);

        if (wasSelected && OpenTabs.Count > 0)
        {
            var nextIndex = Math.Min(index, OpenTabs.Count - 1);
            SelectedTab = OpenTabs[nextIndex];
        }
    }

    private void OpenOrFocusTab(string menuKey)
    {
        var existing = OpenTabs.FirstOrDefault(t => string.Equals(t.Key, menuKey, StringComparison.Ordinal));
        if (existing is not null)
        {
            SelectedTab = existing;
            return;
        }

        var newTab = CreateTab(menuKey);
        if (newTab is null)
        {
            return;
        }

        OpenTabs.Add(newTab);
        SelectedTab = newTab;
    }

    private WorkspaceTabItem? CreateTab(string menuKey)
    {
        return menuKey switch
        {
            "Overview" => new WorkspaceTabItem
            {
                Key = "Overview",
                Title = "Tổng quan",
                Description = "Danh sách hóa đơn đã thanh toán và doanh thu theo khoảng thời gian.",
                Content = new OverviewView { DataContext = _overviewViewModel },
                CanClose = false
            },
            "Booking" => CreateBookingTab(),
            "StayBook" => CreateStayBookTab(),
            "CashVoucher" => CreateCashVoucherTab(),
            "HourlyRateSetup" => CreateHourlyRateTab(),
            "RoomSetup" => CreateRoomSetupTab(),
            "ServiceSetup" => CreateServiceSetupTab(),
            _ => null
        };
    }

    private WorkspaceTabItem CreateBookingTab()
    {
        _ = _bookingViewModel.LoadAsync();
        return new WorkspaceTabItem
        {
            Key = "Booking",
            Title = "Đặt phòng",
            Description = "Sơ đồ phòng trực quan: nhận phòng, đổi phòng, thêm dịch vụ và tính giờ thanh toán.",
            Content = new BookingView { DataContext = _bookingViewModel }
        };
    }

    private WorkspaceTabItem CreateStayBookTab()
    {
        _ = _stayBookViewModel.LoadAsync();
        return new WorkspaceTabItem
        {
            Key = "StayBook",
            Title = "Sổ lưu trú",
            Description = "Tra cứu và cập nhật thông tin khách lưu trú (họ tên, CCCD, địa chỉ, thời gian).",
            Content = new StayBookView { DataContext = _stayBookViewModel }
        };
    }

    private WorkspaceTabItem CreateCashVoucherTab()
    {
        _ = _cashVoucherViewModel.LoadAsync();
        return new WorkspaceTabItem
        {
            Key = "CashVoucher",
            Title = "Phiếu Thu - Chi",
            Description = "Quản lý phiếu thu, phiếu chi và tổng hợp dòng tiền tại khách sạn.",
            Content = new CashVoucherView { DataContext = _cashVoucherViewModel }
        };
    }

    private WorkspaceTabItem CreateHourlyRateTab()
    {
        _ = _hourlyRateSetupViewModel.LoadAsync();
        return new WorkspaceTabItem
        {
            Key = "HourlyRateSetup",
            Title = "Thiết lập tiền giờ",
            Description = "Cấu hình đơn giá theo giờ đầu, giờ tiếp theo, qua đêm và thời gian làm tròn.",
            Content = new HourlyRateSetupView { DataContext = _hourlyRateSetupViewModel }
        };
    }

    private WorkspaceTabItem CreateRoomSetupTab()
    {
        _ = _roomSetupViewModel.LoadAsync();
        return new WorkspaceTabItem
        {
            Key = "RoomSetup",
            Title = "Thiết lập phòng",
            Description = "Quản lý danh sách phòng đơn / phòng đôi và tình trạng hoạt động.",
            Content = new RoomSetupView { DataContext = _roomSetupViewModel }
        };
    }

    private WorkspaceTabItem CreateServiceSetupTab()
    {
        _ = _serviceSetupViewModel.LoadAsync();
        return new WorkspaceTabItem
        {
            Key = "ServiceSetup",
            Title = "Dịch vụ",
            Description = "Quản lý danh mục dịch vụ, nước uống, đồ ăn và đơn giá bán.",
            Content = new ServiceSetupView { DataContext = _serviceSetupViewModel }
        };
    }

    [RelayCommand]
    private void OpenChangePassword()
    {
        if (string.IsNullOrWhiteSpace(CurrentUserUsername))
        {
            return;
        }

        var dialog = new ChangePasswordWindow(
            _authService,
            _credentialStore,
            CurrentUserUsername,
            CurrentUserFullName)
        {
            Owner = System.Windows.Application.Current.MainWindow
        };

        dialog.ShowDialog();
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
