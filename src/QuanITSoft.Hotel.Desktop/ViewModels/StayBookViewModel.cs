using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using QuanITSoft.Hotel.Application.DTOs.StayBook;
using QuanITSoft.Hotel.Application.Interfaces;
using QuanITSoft.Hotel.Desktop.Views;
using Serilog;

namespace QuanITSoft.Hotel.Desktop.ViewModels;

public sealed partial class StayBookViewModel : ObservableObject
{
    private readonly INoteBookService _noteBookService;
    private bool _isInitialized;

    public int[] PageSizeOptions { get; } = { 10, 20, 50 };

    public ObservableCollection<StayBookItemDto> Items { get; } = new();

    public string? ActorUsername { get; set; }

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
    [NotifyPropertyChangedFor(nameof(TotalCountText))]
    private int _totalCount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageInfoText))]
    [NotifyPropertyChangedFor(nameof(CanGoPrevious))]
    [NotifyPropertyChangedFor(nameof(CanGoNext))]
    private int _totalPages = 1;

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

    public string TotalCountText => $"{TotalCount:N0} dòng";

    public string PageInfoText => $"Trang {Page} / {TotalPages}";

    public bool HasNoData => !IsLoading && Items.Count == 0;

    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);

    public bool CanGoPrevious => !IsLoading && Page > 1;

    public bool CanGoNext => !IsLoading && Page < TotalPages;

    public StayBookViewModel(INoteBookService noteBookService)
    {
        ArgumentNullException.ThrowIfNull(noteBookService);
        _noteBookService = noteBookService;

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
            var result = await _noteBookService.GetListAsync(
                FromDate,
                ToDate,
                SearchKeyword,
                Page,
                PageSize);

            Items.Clear();
            foreach (var item in result.Items)
            {
                Items.Add(item);
            }

            TotalCount = result.TotalCount;
            TotalPages = result.TotalPages;
            Page = result.Page > result.TotalPages ? result.TotalPages : result.Page;

            _isInitialized = true;
            OnPropertyChanged(nameof(HasNoData));
        }
        catch (Exception ex)
        {
            SetStatus($"Không thể tải sổ lưu trú: {ex.Message}", isError: true);
            Log.Error(ex, "Lỗi tải danh sách Sổ lưu trú");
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
    private async Task EditItemAsync(StayBookItemDto? item)
    {
        if (item is null)
        {
            return;
        }

        try
        {
            var latest = await _noteBookService.GetByIdAsync(item.Id) ?? item;
            var dialog = new StayBookEditDialogWindow(latest, ActorUsername)
            {
                Owner = System.Windows.Application.Current.MainWindow
            };

            if (dialog.ShowDialog() != true || dialog.ResultRequest is null)
            {
                return;
            }

            var result = await _noteBookService.UpdateAsync(dialog.ResultRequest);
            SetStatus(result.Message, isError: !result.Succeeded);

            if (result.Succeeded)
            {
                Log.Information("Cập nhật sổ lưu trú #{Id} thành công", item.Id);
                await LoadAsync();
            }
        }
        catch (Exception ex)
        {
            SetStatus($"Lỗi khi cập nhật sổ lưu trú: {ex.Message}", isError: true);
            Log.Error(ex, "Lỗi cập nhật sổ lưu trú #{Id}", item.Id);
        }
    }

    private void SetStatus(string message, bool isError)
    {
        IsStatusError = isError;
        StatusMessage = message;
    }
}
