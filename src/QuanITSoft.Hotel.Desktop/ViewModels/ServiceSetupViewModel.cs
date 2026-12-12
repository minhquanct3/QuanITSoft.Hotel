using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using QuanITSoft.Hotel.Application.DTOs.Products;
using QuanITSoft.Hotel.Application.Interfaces;
using Serilog;

namespace QuanITSoft.Hotel.Desktop.ViewModels;

public sealed partial class ServiceSetupViewModel : ObservableObject
{
    private readonly IProductService _productService;

    public ObservableCollection<UnitOptionDto> Units { get; } = new();

    public ObservableCollection<ProductItemDto> Products { get; } = new();

    public string? ActorUsername { get; set; }

    [ObservableProperty]
    private string _searchKeyword = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEditing))]
    [NotifyPropertyChangedFor(nameof(FormModeTitle))]
    [NotifyPropertyChangedFor(nameof(SaveButtonText))]
    private int _editingId;

    [ObservableProperty]
    private string _nameInput = string.Empty;

    [ObservableProperty]
    private UnitOptionDto? _selectedUnit;

    [ObservableProperty]
    private string _priceInputText = "0";

    [ObservableProperty]
    private string _priceOutputText = string.Empty;

    [ObservableProperty]
    private string _noteInput = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TotalCountText))]
    private int _totalCount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoData))]
    private bool _isLoading;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasStatusMessage))]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private bool _isStatusError;

    public bool IsEditing => EditingId > 0;

    public string FormModeTitle => IsEditing ? $"Chỉnh sửa dịch vụ #{EditingId}" : "Thêm dịch vụ / món mới";

    public string SaveButtonText => IsEditing ? "Cập nhật dịch vụ" : "+ Thêm dịch vụ";

    public string TotalCountText => $"{TotalCount} món";

    public bool HasNoData => !IsLoading && Products.Count == 0;

    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);

    public ServiceSetupViewModel(IProductService productService)
    {
        ArgumentNullException.ThrowIfNull(productService);
        _productService = productService;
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

            if (Units.Count == 0)
            {
                var unitList = await _productService.GetUnitsAsync();
                Units.Clear();
                foreach (var u in unitList)
                {
                    Units.Add(u);
                }

                SelectedUnit ??= Units.FirstOrDefault();
            }

            var list = await _productService.GetListAsync(SearchKeyword);
            Products.Clear();
            foreach (var p in list)
            {
                Products.Add(p);
            }

            TotalCount = Products.Count;
            OnPropertyChanged(nameof(HasNoData));
        }
        catch (Exception ex)
        {
            SetStatus($"Không thể tải danh sách dịch vụ: {ex.Message}", isError: true);
            Log.Error(ex, "Lỗi tải danh sách dịch vụ");
        }
        finally
        {
            IsLoading = false;
            OnPropertyChanged(nameof(HasNoData));
        }
    }

    [RelayCommand]
    private void BeginEdit(ProductItemDto? item)
    {
        if (item is null)
        {
            return;
        }

        EditingId = item.Id;
        NameInput = item.Name;
        SelectedUnit = Units.FirstOrDefault(u => u.Id == item.UnitId) ?? Units.FirstOrDefault();
        PriceInputText = item.PriceInput.ToString("N0", CultureInfo.InvariantCulture);
        PriceOutputText = item.PriceOutput.ToString("N0", CultureInfo.InvariantCulture);
        NoteInput = item.Note ?? string.Empty;
        StatusMessage = string.Empty;
    }

    [RelayCommand]
    private void ResetForm()
    {
        EditingId = 0;
        NameInput = string.Empty;
        SelectedUnit = Units.FirstOrDefault();
        PriceInputText = "0";
        PriceOutputText = string.Empty;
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

        if (SelectedUnit is null)
        {
            SetStatus("Vui lòng chọn đơn vị tính.", isError: true);
            return;
        }

        if (!TryParseMoney(PriceInputText, out var priceInput))
        {
            SetStatus("Giá nhập không hợp lệ. Vui lòng chỉ nhập số.", isError: true);
            return;
        }

        if (string.IsNullOrWhiteSpace(PriceOutputText) || !TryParseMoney(PriceOutputText, out var priceOutput))
        {
            SetStatus("Vui lòng nhập giá bán hợp lệ.", isError: true);
            return;
        }

        try
        {
            IsLoading = true;
            var request = new SaveProductRequest(
                EditingId,
                NameInput,
                SelectedUnit.Id,
                SelectedUnit.Name,
                priceInput,
                priceOutput,
                NoteInput,
                ActorUsername);

            var result = IsEditing
                ? await _productService.UpdateAsync(request)
                : await _productService.AddAsync(request);

            SetStatus(result.Message, isError: !result.Succeeded);

            if (result.Succeeded)
            {
                Log.Information("{Action} dịch vụ thành công: {Name}", IsEditing ? "Cập nhật" : "Thêm", NameInput);
                EditingId = 0;
                NameInput = string.Empty;
                PriceInputText = "0";
                PriceOutputText = string.Empty;
                NoteInput = string.Empty;

                IsLoading = false;
                await LoadAsync();
            }
        }
        catch (Exception ex)
        {
            SetStatus($"Lỗi khi lưu dịch vụ: {ex.Message}", isError: true);
            Log.Error(ex, "Lỗi lưu dịch vụ");
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task DeleteAsync(ProductItemDto? item)
    {
        if (item is null || IsLoading)
        {
            return;
        }

        if (!item.CanDelete)
        {
            SetStatus("Không thể xóa dịch vụ hệ thống \"Tiền giờ\".", isError: true);
            return;
        }

        var confirm = MessageBox.Show(
            $"Bạn có chắc chắn muốn xóa dịch vụ \"{item.Name}\" không?",
            "Xác nhận xóa dịch vụ",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (confirm != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            IsLoading = true;
            var result = await _productService.DeleteAsync(item.Id, ActorUsername);
            SetStatus(result.Message, isError: !result.Succeeded);

            if (result.Succeeded)
            {
                Log.Information("Đã xóa dịch vụ #{Id} ({Name})", item.Id, item.Name);
                if (EditingId == item.Id)
                {
                    ResetForm();
                }

                IsLoading = false;
                await LoadAsync();
            }
        }
        catch (Exception ex)
        {
            SetStatus($"Lỗi khi xóa dịch vụ: {ex.Message}", isError: true);
            Log.Error(ex, "Lỗi xóa dịch vụ #{Id}", item.Id);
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
