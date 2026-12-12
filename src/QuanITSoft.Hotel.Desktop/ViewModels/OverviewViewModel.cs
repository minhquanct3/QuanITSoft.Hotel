using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using QuanITSoft.Hotel.Application.DTOs.Bills;
using QuanITSoft.Hotel.Application.Interfaces;
using QuanITSoft.Hotel.Desktop.Views;
using Serilog;

namespace QuanITSoft.Hotel.Desktop.ViewModels;

public sealed partial class OverviewViewModel : ObservableObject
{
    private readonly IBillService _billService;
    private bool _isInitialized;

    public int[] PageSizeOptions { get; } = new[] { 10, 20, 50 };

    public ObservableCollection<BillPaymentItemDto> Bills { get; } = new();

    [ObservableProperty]
    private DateTime _fromDate;

    [ObservableProperty]
    private DateTime _toDate;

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
    [NotifyPropertyChangedFor(nameof(SummaryText))]
    private int _totalCount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageInfoText))]
    [NotifyPropertyChangedFor(nameof(CanGoPrevious))]
    [NotifyPropertyChangedFor(nameof(CanGoNext))]
    private int _totalPages = 1;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SummaryText))]
    private decimal _totalRevenue;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoData))]
    [NotifyPropertyChangedFor(nameof(CanGoPrevious))]
    [NotifyPropertyChangedFor(nameof(CanGoNext))]
    private bool _isLoading;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string _errorMessage = string.Empty;

    public string SummaryText => $"{TotalCount:N0} hóa đơn ({TotalRevenue:N0} đ)";

    public string PageInfoText => $"Trang {Page} / {TotalPages}";

    public bool HasNoData => !IsLoading && Bills.Count == 0;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public bool CanGoPrevious => !IsLoading && Page > 1;

    public bool CanGoNext => !IsLoading && Page < TotalPages;

    public OverviewViewModel(IBillService billService)
    {
        ArgumentNullException.ThrowIfNull(billService);
        _billService = billService;

        SetDefaultCurrentMonthRange();
    }

    private void SetDefaultCurrentMonthRange()
    {
        var today = DateTime.Today;
        FromDate = new DateTime(today.Year, today.Month, 1);
        ToDate = FromDate.AddMonths(1).AddDays(-1);
    }

    partial void OnPageSizeChanged(int value)
    {
        if (!_isInitialized)
        {
            return;
        }

        Page = 1;
        _ = LoadAsync();
    }

    public async Task LoadAsync()
    {
        if (IsLoading)
        {
            return;
        }

        try
        {
            IsLoading = true;
            ErrorMessage = string.Empty;

            var result = await _billService.GetPaidBillsAsync(
                FromDate,
                ToDate,
                SearchKeyword,
                Page,
                PageSize);

            Bills.Clear();
            foreach (var item in result.Items)
            {
                Bills.Add(item);
            }

            TotalCount = result.TotalCount;
            TotalRevenue = result.TotalRevenue;
            TotalPages = result.TotalPages;
            Page = result.Page > result.TotalPages ? result.TotalPages : result.Page;

            _isInitialized = true;
            OnPropertyChanged(nameof(HasNoData));
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Không thể tải danh sách hóa đơn: {ex.Message}";
            Log.Error(ex, "Lỗi khi tải dữ liệu trang Tổng quan");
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
        Page = 1;
        await LoadAsync();
    }

    [RelayCommand]
    private async Task ResetCurrentMonthAsync()
    {
        var today = DateTime.Today;
        FromDate = new DateTime(today.Year, today.Month, 1);
        ToDate = FromDate.AddMonths(1).AddDays(-1);
        SearchKeyword = string.Empty;
        Page = 1;
        await LoadAsync();
    }

    [RelayCommand]
    private async Task PreviousPageAsync()
    {
        if (!CanGoPrevious)
        {
            return;
        }

        Page--;
        await LoadAsync();
    }

    [RelayCommand]
    private async Task NextPageAsync()
    {
        if (!CanGoNext)
        {
            return;
        }

        Page++;
        await LoadAsync();
    }

    [RelayCommand]
    private async Task ViewBillAsync(BillPaymentItemDto? item)
    {
        if (item is null)
        {
            return;
        }

        try
        {
            var latestBill = await _billService.GetBillByIdAsync(item.Id) ?? item;
            var previewWindow = new BillPreviewWindow(latestBill)
            {
                Owner = System.Windows.Application.Current.MainWindow
            };
            previewWindow.ShowDialog();
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Không thể mở chi tiết phiếu #{BillId}", item.Id);
            MessageBox.Show(
                $"Không thể xem chi tiết phiếu:\n{ex.Message}",
                "Thông báo lỗi",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }
}
