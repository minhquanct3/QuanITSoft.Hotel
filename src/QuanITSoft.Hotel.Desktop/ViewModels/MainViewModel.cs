using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using QuanITSoft.Hotel.Application.DTOs.Auth;
using QuanITSoft.Hotel.Core.Enums;
using QuanITSoft.Hotel.Desktop.Models;
using QuanITSoft.Hotel.Desktop.Views.Pages;
using QuanITSoft.Hotel.Infrastructure.Data;
using Serilog;

namespace QuanITSoft.Hotel.Desktop.ViewModels;

public sealed partial class MainViewModel : ObservableObject
{
    private const double ExpandedSidebarWidth = 240;
    private const double CollapsedSidebarWidth = 68;

    private static readonly HashSet<string> AdminOnlyMenuKeys = new(StringComparer.Ordinal)
    {
        "HourlyRateSetup",
        "RoomSetup",
        "ServiceSetup"
    };

    private readonly DatabaseOptions _databaseOptions;
    private readonly DatabaseInitializer _databaseInitializer;
    private readonly OverviewViewModel _overviewViewModel;
    private readonly HourlyRateSetupViewModel _hourlyRateSetupViewModel;
    private readonly RoomSetupViewModel _roomSetupViewModel;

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
    [NotifyPropertyChangedFor(nameof(IsSettingsSubMenuVisible))]
    private bool _isAdmin;

    [ObservableProperty]
    private WorkspaceTabItem? _selectedTab;

    public ObservableCollection<WorkspaceTabItem> OpenTabs { get; } = new();

    public double SidebarWidth => IsSidebarExpanded ? ExpandedSidebarWidth : CollapsedSidebarWidth;

    public string ToggleSidebarTooltip => IsSidebarExpanded ? "Thu gọn menu trái" : "Mở rộng menu trái";

    public string CatalogChevronIcon => IsCatalogGroupExpanded ? "\uE70D" : "\uE76C";

    public string SettingsChevronIcon => IsSettingsGroupExpanded ? "\uE70D" : "\uE76C";

    public bool IsCatalogSubMenuVisible => IsSidebarExpanded && IsCatalogGroupExpanded;

    public bool IsSettingsSubMenuVisible => IsSidebarExpanded && IsSettingsGroupExpanded && IsAdmin;

    public string CurrentUserSummary => string.IsNullOrWhiteSpace(CurrentUserRoleName)
        ? CurrentUserFullName
        : $"{CurrentUserFullName} ({CurrentUserRoleName})";

    public MainViewModel(
        DatabaseOptions databaseOptions,
        DatabaseInitializer databaseInitializer,
        OverviewViewModel overviewViewModel,
        HourlyRateSetupViewModel hourlyRateSetupViewModel,
        RoomSetupViewModel roomSetupViewModel)
    {
        ArgumentNullException.ThrowIfNull(databaseOptions);
        ArgumentNullException.ThrowIfNull(databaseInitializer);
        ArgumentNullException.ThrowIfNull(overviewViewModel);
        ArgumentNullException.ThrowIfNull(hourlyRateSetupViewModel);
        ArgumentNullException.ThrowIfNull(roomSetupViewModel);

        _databaseOptions = databaseOptions;
        _databaseInitializer = databaseInitializer;
        _overviewViewModel = overviewViewModel;
        _hourlyRateSetupViewModel = hourlyRateSetupViewModel;
        _roomSetupViewModel = roomSetupViewModel;
        _databasePath = _databaseOptions.DatabasePath;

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
        _roomSetupViewModel.ActorUsername = user.Username;

        if (!IsAdmin)
        {
            IsSettingsGroupExpanded = false;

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
        if (!IsAdmin)
        {
            return;
        }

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
            "Booking" => new WorkspaceTabItem
            {
                Key = "Booking",
                Title = "Đặt phòng",
                Description = "Quản lý sơ đồ phòng, nhận phòng (Check-in), thêm dịch vụ và trả phòng (Check-out).",
                Content = new BookingView()
            },
            "StayBook" => new WorkspaceTabItem
            {
                Key = "StayBook",
                Title = "Sổ lưu trú",
                Description = "Tra cứu và theo dõi lịch sử lưu trú của khách hàng theo khoảng thời gian.",
                Content = new StayBookView()
            },
            "CashVoucher" => new WorkspaceTabItem
            {
                Key = "CashVoucher",
                Title = "Phiếu Thu - Chi",
                Description = "Quản lý phiếu thu, phiếu chi và tổng hợp dòng tiền tại khách sạn.",
                Content = new CashVoucherView()
            },
            "HourlyRateSetup" => CreateHourlyRateTab(),
            "RoomSetup" => CreateRoomSetupTab(),
            "ServiceSetup" => new WorkspaceTabItem
            {
                Key = "ServiceSetup",
                Title = "Dịch vụ",
                Description = "Quản lý danh mục dịch vụ, nước uống, đồ ăn và đơn giá phụ thu.",
                Content = new ServiceSetupView()
            },
            _ => null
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
