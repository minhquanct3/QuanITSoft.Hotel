using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using QuanITSoft.Hotel.Application.DTOs.Booking;
using QuanITSoft.Hotel.Application.Interfaces;
using QuanITSoft.Hotel.Desktop.Views;
using Serilog;

namespace QuanITSoft.Hotel.Desktop.ViewModels;

public sealed partial class BookingViewModel : ObservableObject
{
    private readonly IBookingService _bookingService;
    private readonly IBillService _billService;
    private List<BookingRoomCardDto> _allRooms = new();

    public ObservableCollection<BookingRoomCardDto> DisplayedRooms { get; } = new();

    public string? ActorUsername { get; set; }

    public event Func<Task>? BillPaidAsync;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SummaryText))]
    private int _totalRoomCount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SummaryText))]
    [NotifyPropertyChangedFor(nameof(CanChangeRoom))]
    private int _occupiedRoomCount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanChangeRoom))]
    private int _availableRoomCount;

    [ObservableProperty]
    private string _selectedFilter = "All";

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasStatusMessage))]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private bool _isStatusError;

    public string SummaryText => $"Tổng: {TotalRoomCount} phòng ({OccupiedRoomCount} phòng đang có khách thuê)";

    public bool CanChangeRoom => OccupiedRoomCount > 0 && AvailableRoomCount > 0;

    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);

    public BookingViewModel(
        IBookingService bookingService,
        IBillService billService)
    {
        ArgumentNullException.ThrowIfNull(bookingService);
        ArgumentNullException.ThrowIfNull(billService);

        _bookingService = bookingService;
        _billService = billService;
    }

    [RelayCommand]
    public async Task LoadAsync()
    {
        if (IsLoading)
        {
            return;
        }

        try
        {
            IsLoading = true;
            var rooms = await _bookingService.GetBookingRoomsAsync();
            _allRooms = rooms.ToList();

            TotalRoomCount = _allRooms.Count;
            OccupiedRoomCount = _allRooms.Count(r => r.IsOccupied);
            AvailableRoomCount = TotalRoomCount - OccupiedRoomCount;

            ApplyFilter();
        }
        catch (Exception ex)
        {
            SetStatus($"Không thể tải sơ đồ phòng: {ex.Message}", isError: true);
            Log.Error(ex, "Lỗi tải danh sách phòng trên màn hình Đặt phòng");
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private void SetFilter(string? filterKey)
    {
        if (string.IsNullOrWhiteSpace(filterKey))
        {
            return;
        }

        SelectedFilter = filterKey;
        ApplyFilter();
    }

    [RelayCommand]
    public async Task OpenRoomAsync(BookingRoomCardDto? room)
    {
        if (room is null)
        {
            return;
        }

        var dialogVm = new RoomBookingDialogViewModel(_bookingService, room, ActorUsername);
        var dialog = new RoomBookingDialogWindow(dialogVm)
        {
            Owner = System.Windows.Application.Current.MainWindow
        };

        var confirmed = dialog.ShowDialog() == true;
        if (!confirmed || !dialogVm.HasChanges)
        {
            return;
        }

        StatusMessage = string.Empty;
        await LoadAsync();

        if (dialogVm.PaidBillId.HasValue)
        {
            var paidBill = await _billService.GetBillByIdAsync(dialogVm.PaidBillId.Value);
            if (paidBill is not null)
            {
                var preview = new BillPreviewWindow(paidBill)
                {
                    Owner = System.Windows.Application.Current.MainWindow
                };
                preview.ShowDialog();
            }

            if (BillPaidAsync is not null)
            {
                await BillPaidAsync.Invoke();
            }
        }
    }

    [RelayCommand]
    private async Task OpenChangeRoomAsync()
    {
        var occupied = _allRooms.Where(r => r.IsOccupied).ToList();
        var available = _allRooms.Where(r => !r.IsOccupied).ToList();

        if (occupied.Count == 0)
        {
            SetStatus("Hiện chưa có phòng nào đang có khách để đổi phòng.", isError: true);
            return;
        }

        if (available.Count == 0)
        {
            SetStatus("Hiện không còn phòng trống để chuyển tới.", isError: true);
            return;
        }

        var dialog = new ChangeRoomDialogWindow(occupied, available)
        {
            Owner = System.Windows.Application.Current.MainWindow
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        try
        {
            var result = await _bookingService.ChangeRoomAsync(dialog.SelectedFromRoomId, dialog.SelectedToRoomId);
            SetStatus(result.Message, isError: !result.Succeeded);

            if (result.Succeeded)
            {
                Log.Information("Đổi phòng từ #{FromId} sang #{ToId} thành công", dialog.SelectedFromRoomId, dialog.SelectedToRoomId);
                await LoadAsync();
            }
        }
        catch (Exception ex)
        {
            SetStatus($"Lỗi khi đổi phòng: {ex.Message}", isError: true);
            Log.Error(ex, "Lỗi đổi phòng");
        }
    }

    private void ApplyFilter()
    {
        IEnumerable<BookingRoomCardDto> filtered = SelectedFilter switch
        {
            "Available" => _allRooms.Where(r => !r.IsOccupied),
            "Occupied" => _allRooms.Where(r => r.IsOccupied),
            _ => _allRooms
        };

        DisplayedRooms.Clear();
        foreach (var room in filtered)
        {
            DisplayedRooms.Add(room);
        }
    }

    private void SetStatus(string message, bool isError)
    {
        IsStatusError = isError;
        StatusMessage = message;
    }
}
