using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using QuanITSoft.Hotel.Application.DTOs.Rooms;
using QuanITSoft.Hotel.Application.Interfaces;
using Serilog;

namespace QuanITSoft.Hotel.Desktop.ViewModels;

public sealed record RoomCategoryOption(int Value, string Label);

public sealed partial class RoomSetupViewModel : ObservableObject
{
    private readonly IRoomService _roomService;

    public RoomCategoryOption[] RoomCategoryOptions { get; } =
    {
        new(1, "Phòng đơn"),
        new(2, "Phòng đôi")
    };

    public ObservableCollection<RoomItemDto> Rooms { get; } = new();

    public string? ActorUsername { get; set; }

    [ObservableProperty]
    private string _searchKeyword = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEditing))]
    [NotifyPropertyChangedFor(nameof(FormModeTitle))]
    [NotifyPropertyChangedFor(nameof(SaveButtonText))]
    private int _editingRoomId;

    [ObservableProperty]
    private string _roomNameInput = string.Empty;

    [ObservableProperty]
    private int _selectedFType = 1;

    [ObservableProperty]
    private string _noteInput = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TotalRoomsText))]
    private int _totalCount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoData))]
    private bool _isLoading;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasStatusMessage))]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private bool _isStatusError;

    public bool IsEditing => EditingRoomId > 0;

    public string FormModeTitle => IsEditing ? $"Chỉnh sửa phòng #{EditingRoomId}" : "Thêm phòng mới";

    public string SaveButtonText => IsEditing ? "Cập nhật phòng" : "+ Thêm phòng";

    public string TotalRoomsText => $"{TotalCount} phòng";

    public bool HasNoData => !IsLoading && Rooms.Count == 0;

    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);

    public RoomSetupViewModel(IRoomService roomService)
    {
        ArgumentNullException.ThrowIfNull(roomService);
        _roomService = roomService;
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
            var list = await _roomService.GetListAsync(SearchKeyword);

            Rooms.Clear();
            foreach (var room in list)
            {
                Rooms.Add(room);
            }

            TotalCount = Rooms.Count;
            OnPropertyChanged(nameof(HasNoData));
        }
        catch (Exception ex)
        {
            SetStatus($"Không thể tải danh sách phòng: {ex.Message}", isError: true);
            Log.Error(ex, "Lỗi tải danh sách phòng");
        }
        finally
        {
            IsLoading = false;
            OnPropertyChanged(nameof(HasNoData));
        }
    }

    [RelayCommand]
    private void BeginEdit(RoomItemDto? room)
    {
        if (room is null)
        {
            return;
        }

        if (!room.IsAvailable)
        {
            SetStatus($"Phòng \"{room.Name}\" đang có khách, không thể chỉnh sửa.", isError: true);
            return;
        }

        EditingRoomId = room.Id;
        RoomNameInput = room.Name;
        SelectedFType = room.FType == 2 ? 2 : 1;
        NoteInput = room.Note ?? string.Empty;
        StatusMessage = string.Empty;
    }

    [RelayCommand]
    private void ResetForm()
    {
        EditingRoomId = 0;
        RoomNameInput = string.Empty;
        SelectedFType = 1;
        NoteInput = string.Empty;
        StatusMessage = string.Empty;
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (IsLoading)
        {
            return;
        }

        try
        {
            IsLoading = true;
            var request = new SaveRoomRequest(
                EditingRoomId,
                RoomNameInput,
                SelectedFType,
                NoteInput,
                ActorUsername);

            var result = IsEditing
                ? await _roomService.UpdateAsync(request)
                : await _roomService.AddAsync(request);

            SetStatus(result.Message, isError: !result.Succeeded);

            if (result.Succeeded)
            {
                Log.Information("{Action} phòng thành công: {RoomName}", IsEditing ? "Cập nhật" : "Thêm", RoomNameInput);
                EditingRoomId = 0;
                RoomNameInput = string.Empty;
                SelectedFType = 1;
                NoteInput = string.Empty;

                IsLoading = false;
                await LoadAsync();
            }
        }
        catch (Exception ex)
        {
            SetStatus($"Lỗi khi lưu phòng: {ex.Message}", isError: true);
            Log.Error(ex, "Lỗi khi lưu thông tin phòng");
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task DeleteAsync(RoomItemDto? room)
    {
        if (room is null || IsLoading)
        {
            return;
        }

        if (!room.IsAvailable)
        {
            SetStatus($"Phòng \"{room.Name}\" đang có khách, không thể xóa.", isError: true);
            return;
        }

        var confirm = MessageBox.Show(
            $"Bạn có chắc chắn muốn xóa phòng \"{room.Name}\" không?",
            "Xác nhận xóa phòng",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (confirm != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            IsLoading = true;
            var result = await _roomService.DeleteAsync(room.Id, ActorUsername);
            SetStatus(result.Message, isError: !result.Succeeded);

            if (result.Succeeded)
            {
                Log.Information("Đã xóa phòng #{Id} ({Name})", room.Id, room.Name);
                if (EditingRoomId == room.Id)
                {
                    EditingRoomId = 0;
                    RoomNameInput = string.Empty;
                    SelectedFType = 1;
                    NoteInput = string.Empty;
                }

                IsLoading = false;
                await LoadAsync();
            }
        }
        catch (Exception ex)
        {
            SetStatus($"Lỗi khi xóa phòng: {ex.Message}", isError: true);
            Log.Error(ex, "Lỗi xóa phòng #{Id}", room.Id);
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
}
