using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using QuanITSoft.Hotel.Application.DTOs.Costs;
using QuanITSoft.Hotel.Application.Interfaces;
using QuanITSoft.Hotel.Desktop.Views;
using Serilog;

namespace QuanITSoft.Hotel.Desktop.ViewModels;

public sealed record CostTypeFilterOption(int Value, string Label);

public sealed partial class CashVoucherViewModel : ObservableObject
{
    private readonly ICostService _costService;
    private bool _isInitialized;

    public CostTypeFilterOption[] TypeFilterOptions { get; } =
    {
        new(0, "Tất cả"),
        new(1, "Phiếu thu"),
        new(2, "Phiếu chi")
    };

    public int[] PageSizeOptions { get; } = { 10, 20, 50 };

    public ObservableCollection<CostItemDto> Items { get; } = new();

    public string? ActorUsername { get; set; }

    [ObservableProperty]
    private DateTime _fromDate;

    [ObservableProperty]
    private DateTime _toDate;

    [ObservableProperty]
    private int _selectedTypeId;

    [ObservableProperty]
    private string _searchKeyword = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageInfoText))]
    [NotifyPropertyChangedFor(nameof(CanGoPrevious))]
    [NotifyPropertyChangedFor(nameof(CanGoNext))]
    private int _page = 1;

    [ObservableProperty]
    private int _pageSize = 10;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TotalCountText))]
    private int _totalCount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageInfoText))]
    [NotifyPropertyChangedFor(nameof(CanGoPrevious))]
    [NotifyPropertyChangedFor(nameof(CanGoNext))]
    private int _totalPages = 1;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TotalReceiptText))]
    [NotifyPropertyChangedFor(nameof(NetCashText))]
    private decimal _totalReceipt;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TotalExpenseText))]
    [NotifyPropertyChangedFor(nameof(NetCashText))]
    private decimal _totalExpense;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoData))]
    [NotifyPropertyChangedFor(nameof(CanGoPrevious))]
    [NotifyPropertyChangedFor(nameof(CanGoNext))]
    private bool _isLoading;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasStatusMessage))]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private bool _isStatusError;

    public string TotalCountText => $"{TotalCount:N0} phiếu";

    public string TotalReceiptText => $"({TotalReceipt:N0} đ)";

    public string TotalExpenseText => $"({TotalExpense:N0} đ)";

    public string NetCashText => $"Chênh lệch: {(TotalReceipt - TotalExpense):N0} đ";

    public string PageInfoText => $"Trang {Page} / {TotalPages}";

    public bool HasNoData => !IsLoading && Items.Count == 0;

    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);

    public bool CanGoPrevious => !IsLoading && Page > 1;

    public bool CanGoNext => !IsLoading && Page < TotalPages;

    public CashVoucherViewModel(ICostService costService)
    {
        ArgumentNullException.ThrowIfNull(costService);
        _costService = costService;

        var today = DateTime.Today;
        FromDate = new DateTime(today.Year, today.Month, 1);
        ToDate = FromDate.AddMonths(1).AddDays(-1);
    }

    partial void OnSelectedTypeIdChanged(int value)
    {
        if (!_isInitialized) return;
        Page = 1;
        _ = LoadAsync();
    }

    partial void OnPageSizeChanged(int value)
    {
        if (!_isInitialized) return;
        Page = 1;
        _ = LoadAsync();
    }

    public async Task LoadAsync()
    {
        if (IsLoading) return;

        try
        {
            IsLoading = true;
            var result = await _costService.GetListAsync(
                FromDate,
                ToDate,
                SelectedTypeId,
                SearchKeyword,
                Page,
                PageSize);

            Items.Clear();
            foreach (var item in result.Items)
            {
                Items.Add(item);
            }

            TotalCount = result.TotalCount;
            TotalReceipt = result.TotalReceipt;
            TotalExpense = result.TotalExpense;
            TotalPages = result.TotalPages;
            Page = result.Page > result.TotalPages ? result.TotalPages : result.Page;

            _isInitialized = true;
            OnPropertyChanged(nameof(HasNoData));
        }
        catch (Exception ex)
        {
            SetStatus($"Không thể tải danh sách phiếu thu chi: {ex.Message}", isError: true);
            Log.Error(ex, "Lỗi tải danh sách Phiếu Thu - Chi");
        }
        finally
        {
            IsLoading = false;
            OnPropertyChanged(nameof(HasNoData));
        }
    }

    [RelayCommand]
    private async Task SearchAsync()
    {
        StatusMessage = string.Empty;
        Page = 1;
        await LoadAsync();
    }

    [RelayCommand]
    private async Task ResetCurrentMonthAsync()
    {
        var today = DateTime.Today;
        FromDate = new DateTime(today.Year, today.Month, 1);
        ToDate = FromDate.AddMonths(1).AddDays(-1);
        SelectedTypeId = 0;
        SearchKeyword = string.Empty;
        StatusMessage = string.Empty;
        Page = 1;
        await LoadAsync();
    }

    [RelayCommand]
    private async Task PreviousPageAsync()
    {
        if (!CanGoPrevious) return;
        Page--;
        await LoadAsync();
    }

    [RelayCommand]
    private async Task NextPageAsync()
    {
        if (!CanGoNext) return;
        Page++;
        await LoadAsync();
    }

    [RelayCommand]
    private async Task AddVoucherAsync()
    {
        var dialog = new CashVoucherDialogWindow(null, ActorUsername)
        {
            Owner = System.Windows.Application.Current.MainWindow
        };

        if (dialog.ShowDialog() != true || dialog.ResultRequest is null)
        {
            return;
        }

        try
        {
            var result = await _costService.AddAsync(dialog.ResultRequest);
            SetStatus(result.Message, isError: !result.Succeeded);

            if (result.Succeeded)
            {
                Log.Information("Thêm phiếu thu chi thành công: {Content}", dialog.ResultRequest.Content);
                Page = 1;
                await LoadAsync();
            }
        }
        catch (Exception ex)
        {
            SetStatus($"Lỗi khi thêm phiếu thu chi: {ex.Message}", isError: true);
            Log.Error(ex, "Lỗi thêm phiếu thu chi");
        }
    }

    [RelayCommand]
    private async Task EditVoucherAsync(CostItemDto? item)
    {
        if (item is null) return;

        try
        {
            var latest = await _costService.GetByIdAsync(item.Id) ?? item;
            var dialog = new CashVoucherDialogWindow(latest, ActorUsername)
            {
                Owner = System.Windows.Application.Current.MainWindow
            };

            if (dialog.ShowDialog() != true || dialog.ResultRequest is null)
            {
                return;
            }

            var result = await _costService.UpdateAsync(dialog.ResultRequest);
            SetStatus(result.Message, isError: !result.Succeeded);

            if (result.Succeeded)
            {
                Log.Information("Cập nhật phiếu thu chi #{Id} thành công", item.Id);
                await LoadAsync();
            }
        }
        catch (Exception ex)
        {
            SetStatus($"Lỗi khi cập nhật phiếu thu chi: {ex.Message}", isError: true);
            Log.Error(ex, "Lỗi cập nhật phiếu thu chi #{Id}", item.Id);
        }
    }

    [RelayCommand]
    private async Task DeleteVoucherAsync(CostItemDto? item)
    {
        if (item is null || IsLoading) return;

        var confirm = MessageBox.Show(
            $"Bạn có chắc chắn muốn xóa {item.TypeName.ToLowerInvariant()} \"{item.Content}\" không?",
            "Xác nhận xóa phiếu",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (confirm != MessageBoxResult.Yes) return;

        try
        {
            var result = await _costService.DeleteAsync(item.Id, ActorUsername);
            SetStatus(result.Message, isError: !result.Succeeded);

            if (result.Succeeded)
            {
                Log.Information("Đã xóa phiếu thu chi #{Id}", item.Id);
                await LoadAsync();
            }
        }
        catch (Exception ex)
        {
            SetStatus($"Lỗi khi xóa phiếu thu chi: {ex.Message}", isError: true);
            Log.Error(ex, "Lỗi xóa phiếu thu chi #{Id}", item.Id);
        }
    }

    private void SetStatus(string message, bool isError)
    {
        IsStatusError = isError;
        StatusMessage = message;
    }
}
