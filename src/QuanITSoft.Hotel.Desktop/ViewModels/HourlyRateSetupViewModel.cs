using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using QuanITSoft.Hotel.Application.DTOs.Rooms;
using QuanITSoft.Hotel.Application.Interfaces;
using Serilog;

namespace QuanITSoft.Hotel.Desktop.ViewModels;

public sealed partial class HourlyRateSetupViewModel : ObservableObject
{
    private readonly IRoomTypeService _roomTypeService;

    public ObservableCollection<RoomTypeDto> RoomTypes { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelectedRoomType))]
    private int _editingId;

    [ObservableProperty]
    private string _editingName = string.Empty;

    [ObservableProperty]
    private string _firstTimeInput = string.Empty;

    [ObservableProperty]
    private string _nextHourInput = string.Empty;

    [ObservableProperty]
    private string _fullDayInput = string.Empty;

    [ObservableProperty]
    private string _fullDayDoiInput = string.Empty;

    [ObservableProperty]
    private string _surchargeHourInput = string.Empty;

    [ObservableProperty]
    private string _surchargeHourDoiInput = string.Empty;

    [ObservableProperty]
    private string _roundingTimeInput = "15";

    [ObservableProperty]
    private string _noteInput = string.Empty;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasStatusMessage))]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private bool _isStatusError;

    public bool HasSelectedRoomType => EditingId > 0;

    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);

    public HourlyRateSetupViewModel(IRoomTypeService roomTypeService)
    {
        ArgumentNullException.ThrowIfNull(roomTypeService);
        _roomTypeService = roomTypeService;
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
            var list = await _roomTypeService.GetAllAsync();

            RoomTypes.Clear();
            foreach (var item in list)
            {
                RoomTypes.Add(item);
            }

            if (EditingId == 0 && RoomTypes.Count > 0)
            {
                BeginEdit(RoomTypes[0]);
            }
            else if (EditingId > 0)
            {
                var updated = RoomTypes.FirstOrDefault(x => x.Id == EditingId);
                if (updated is not null)
                {
                    BeginEdit(updated);
                }
            }
        }
        catch (Exception ex)
        {
            SetStatus($"Không thể tải thiết lập tiền giờ: {ex.Message}", isError: true);
            Log.Error(ex, "Lỗi tải danh sách Thiết lập tiền giờ");
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private void BeginEdit(RoomTypeDto? item)
    {
        if (item is null)
        {
            return;
        }

        EditingId = item.Id;
        EditingName = item.Name;
        FirstTimeInput = item.FirstTime.ToString("N0", CultureInfo.InvariantCulture);
        NextHourInput = item.NextHour.ToString("N0", CultureInfo.InvariantCulture);
        FullDayInput = item.FullDay.ToString("N0", CultureInfo.InvariantCulture);
        FullDayDoiInput = item.FullDayDoi.ToString("N0", CultureInfo.InvariantCulture);
        SurchargeHourInput = item.SurchargeHour.ToString("N0", CultureInfo.InvariantCulture);
        SurchargeHourDoiInput = item.SurchargeHourDoi.ToString("N0", CultureInfo.InvariantCulture);
        RoundingTimeInput = item.RoundingTime.ToString(CultureInfo.InvariantCulture);
        NoteInput = item.Note ?? string.Empty;
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (!HasSelectedRoomType)
        {
            SetStatus("Vui lòng chọn một loại phòng trong bảng để cập nhật.", isError: true);
            return;
        }

        if (!TryParseMoney(FirstTimeInput, out var firstTime) ||
            !TryParseMoney(NextHourInput, out var nextHour) ||
            !TryParseMoney(FullDayInput, out var fullDay) ||
            !TryParseMoney(FullDayDoiInput, out var fullDayDoi) ||
            !TryParseMoney(SurchargeHourInput, out var surchargeHour) ||
            !TryParseMoney(SurchargeHourDoiInput, out var surchargeHourDoi))
        {
            SetStatus("Số tiền nhập không hợp lệ. Vui lòng chỉ nhập số.", isError: true);
            return;
        }

        if (!int.TryParse(RoundingTimeInput?.Trim(), out var roundingTime))
        {
            SetStatus("Thời gian làm tròn (phút) phải là số nguyên từ 0 đến 59.", isError: true);
            return;
        }

        try
        {
            IsLoading = true;
            var request = new UpdateRoomTypeRequest(
                EditingId,
                firstTime,
                nextHour,
                fullDay,
                fullDayDoi,
                surchargeHour,
                surchargeHourDoi,
                roundingTime,
                NoteInput);

            var result = await _roomTypeService.UpdateAsync(request);
            SetStatus(result.Message, isError: !result.Succeeded);

            if (result.Succeeded)
            {
                Log.Information("Cập nhật thiết lập tiền giờ thành công cho RoomType #{Id}", EditingId);
                IsLoading = false;
                await LoadAsync();
            }
        }
        catch (Exception ex)
        {
            SetStatus($"Lỗi khi cập nhật thiết lập tiền giờ: {ex.Message}", isError: true);
            Log.Error(ex, "Lỗi cập nhật thiết lập tiền giờ #{Id}", EditingId);
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void SetStatus(string message, bool isError)
    {
        IsStatusError = isError;
        StatusMessage = message;
    }

    private static bool TryParseMoney(string? input, out decimal value)
    {
        var cleaned = (input ?? string.Empty)
            .Replace(",", string.Empty)
            .Replace(".", string.Empty)
            .Replace(" ", string.Empty)
            .Trim();

        if (string.IsNullOrEmpty(cleaned))
        {
            value = 0;
            return true;
        }

        return decimal.TryParse(cleaned, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
    }
}
