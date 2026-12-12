using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using QuanITSoft.Hotel.Application.DTOs.Booking;
using QuanITSoft.Hotel.Application.Interfaces;
using Serilog;

namespace QuanITSoft.Hotel.Desktop.ViewModels;

public sealed partial class BookingDetailLineViewModel : ObservableObject
{
    [ObservableProperty]
    private int _lineNo;

    public int? ProductId { get; init; }

    public string ProductName { get; init; } = string.Empty;

    public string? UnitName { get; init; }

    public decimal PriceOutput { get; init; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(QtyText))]
    [NotifyPropertyChangedFor(nameof(TotalText))]
    private decimal _qty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TotalText))]
    private decimal _total;

    [ObservableProperty]
    private string _note = string.Empty;

    public int FType { get; init; }

    public string QtyText => Qty % 1 == 0 ? ((long)Qty).ToString("N0") : Qty.ToString("N2");

    public string PriceOutputText => $"{PriceOutput:N0} đ";

    public string TotalText => $"{Total:N0} đ";
}

public sealed partial class RoomBookingDialogViewModel : ObservableObject
{
    private readonly IBookingService _bookingService;
    private readonly BookingRoomCardDto _room;
    private readonly string? _actorUsername;
    private bool _suppressTourChange;

    public ObservableCollection<BookingProductOptionDto> ServiceProducts { get; } = new();

    public ObservableCollection<BookingDetailLineViewModel> Details { get; } = new();

    public int BillId { get; private set; }

    public int? PaidBillId { get; private set; }

    public bool HasChanges { get; private set; }

    public event Action<bool>? RequestClose;

    [ObservableProperty]
    private string _headerTitle = string.Empty;

    [ObservableProperty]
    private bool _isOpenRoomMode;

    [ObservableProperty]
    private bool _isNewRoomMode = true;

    [ObservableProperty]
    private DateTime _dateInput = DateTime.Now;

    [ObservableProperty]
    private string _dateInputText = string.Empty;

    [ObservableProperty]
    private string _timeInputText = string.Empty;

    [ObservableProperty]
    private string _serviceCountText = "0 món";

    [ObservableProperty]
    private bool _isAirConRoom = true;

    [ObservableProperty]
    private bool _isFanRoom;

    [ObservableProperty]
    private bool _isHourlyTour;

    [ObservableProperty]
    private bool _isOvernightTour;

    [ObservableProperty]
    private string _totalText = "0";

    [ObservableProperty]
    private string _phuThuInput = "0";

    [ObservableProperty]
    private string _saleOffInput = "0";

    [ObservableProperty]
    private string _paymenText = "0";

    [ObservableProperty]
    private string _prePaymenInput = "0";

    [ObservableProperty]
    private string _hasPaymenText = "0";

    [ObservableProperty]
    private string _motoNumber = string.Empty;

    [ObservableProperty]
    private string _note = string.Empty;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasErrorMessage))]
    private string _errorMessage = string.Empty;

    public bool HasErrorMessage => !string.IsNullOrWhiteSpace(ErrorMessage);

    public bool HasNoServices => ServiceProducts.Count == 0;

    public RoomBookingDialogViewModel(
        IBookingService bookingService,
        BookingRoomCardDto room,
        string? actorUsername)
    {
        ArgumentNullException.ThrowIfNull(bookingService);
        ArgumentNullException.ThrowIfNull(room);

        _bookingService = bookingService;
        _room = room;
        _actorUsername = actorUsername;

        IsOpenRoomMode = room.IsOccupied;
        IsNewRoomMode = !room.IsOccupied;

        HeaderTitle = room.IsOccupied
            ? $"{room.Name} - CẬP NHẬT PHÒNG"
            : $"{room.Name} - MỞ PHÒNG MỚI";
    }

    public async Task InitializeAsync()
    {
        try
        {
            IsBusy = true;
            ErrorMessage = string.Empty;

            var products = await _bookingService.GetAvailableServiceProductsAsync();
            ServiceProducts.Clear();
            foreach (var p in products)
            {
                ServiceProducts.Add(p);
            }

            ServiceCountText = $"{ServiceProducts.Count} món";
            OnPropertyChanged(nameof(HasNoServices));

            if (_room.IsOccupied)
            {
                var openBill = await _bookingService.GetOpenBillByRoomIdAsync(_room.Id);
                if (openBill is not null)
                {
                    _suppressTourChange = true;
                    try
                    {
                        BillId = openBill.Id;
                        DateInput = openBill.DateInput;
                        DateInputText = DateInput.ToString("dd/MM/yyyy");
                        TimeInputText = DateInput.ToString("HH:mm:ss");

                        IsAirConRoom = openBill.TypeRoomId != 2;
                        IsFanRoom = openBill.TypeRoomId == 2;
                        IsHourlyTour = openBill.TourId == 1;
                        IsOvernightTour = openBill.TourId == 2;

                        PhuThuInput = openBill.PhuThu.ToString("N0", CultureInfo.InvariantCulture);
                        SaleOffInput = openBill.SaleOff.ToString("N0", CultureInfo.InvariantCulture);
                        PrePaymenInput = openBill.PrePaymen.ToString("N0", CultureInfo.InvariantCulture);
                        MotoNumber = openBill.MotoNumber ?? string.Empty;
                        Note = openBill.Note ?? string.Empty;

                        Details.Clear();
                        foreach (var d in openBill.Details)
                        {
                            Details.Add(new BookingDetailLineViewModel
                            {
                                ProductId = d.ProductId,
                                ProductName = d.ProductName,
                                UnitName = d.UnitName,
                                PriceOutput = d.PriceOutput,
                                Qty = d.Qty,
                                Total = d.Total,
                                Note = d.Note ?? string.Empty,
                                FType = d.FType
                            });
                        }

                        RenumberLines();
                        RecalculateTotals();
                    }
                    finally
                    {
                        _suppressTourChange = false;
                    }
                }
            }
            else
            {
                DateInput = DateTime.Now;
                DateInputText = DateInput.ToString("dd/MM/yyyy");
                TimeInputText = DateInput.ToString("HH:mm:ss");
                IsAirConRoom = true;
                IsFanRoom = false;
                RecalculateTotals();
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Không thể tải thông tin phòng: {ex.Message}";
            Log.Error(ex, "Lỗi tải chi tiết phòng #{RoomId}", _room.Id);
        }
        finally
        {
            IsBusy = false;
        }
    }

    partial void OnPhuThuInputChanged(string value) => RecalculateTotals();

    partial void OnSaleOffInputChanged(string value) => RecalculateTotals();

    partial void OnPrePaymenInputChanged(string value) => RecalculateTotals();

    partial void OnIsAirConRoomChanged(bool value)
    {
        if (value && IsOvernightTour && !_suppressTourChange)
        {
            _ = ApplyOvernightChargeAsync();
        }
    }

    partial void OnIsFanRoomChanged(bool value)
    {
        if (value && IsOvernightTour && !_suppressTourChange)
        {
            _ = ApplyOvernightChargeAsync();
        }
    }

    partial void OnIsHourlyTourChanged(bool value)
    {
        if (!value || _suppressTourChange)
        {
            return;
        }

        // Bỏ dòng tiền qua đêm (ProductId == 1) nếu có
        var hourlyLines = Details.Where(d => d.ProductId == 1).ToList();
        foreach (var line in hourlyLines)
        {
            Details.Remove(line);
        }

        PrePaymenInput = "0";
        RenumberLines();
        RecalculateTotals();
    }

    partial void OnIsOvernightTourChanged(bool value)
    {
        if (!value || _suppressTourChange)
        {
            return;
        }

        _ = ApplyOvernightChargeAsync();
    }

    private async Task ApplyOvernightChargeAsync()
    {
        try
        {
            var roomTypeId = IsFanRoom ? 2 : 1;
            var overnightItem = await _bookingService.CalculateOvernightCheckInItemAsync(
                _room.Id,
                roomTypeId,
                DateInput);

            if (overnightItem is null)
            {
                return;
            }

            var existingHourly = Details.Where(d => d.ProductId == 1).ToList();
            foreach (var line in existingHourly)
            {
                Details.Remove(line);
            }

            Details.Insert(0, new BookingDetailLineViewModel
            {
                ProductId = overnightItem.ProductId,
                ProductName = overnightItem.ProductName,
                UnitName = overnightItem.UnitName,
                PriceOutput = overnightItem.PriceOutput,
                Qty = overnightItem.Qty,
                Total = overnightItem.Total,
                Note = overnightItem.Note ?? string.Empty,
                FType = overnightItem.FType
            });

            RenumberLines();

            var sumTotal = Details.Sum(d => d.Total);
            PrePaymenInput = sumTotal.ToString("N0", CultureInfo.InvariantCulture);
            RecalculateTotals();
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Không thể tính tiền qua đêm: {ex.Message}";
            Log.Error(ex, "Lỗi tính tiền qua đêm cho phòng #{RoomId}", _room.Id);
        }
    }

    [RelayCommand]
    private void AddServiceProduct(BookingProductOptionDto? product)
    {
        if (product is null)
        {
            return;
        }

        var existing = Details.FirstOrDefault(d => d.ProductId == product.Id);
        if (existing is not null)
        {
            existing.Qty += 1;
            existing.Total = existing.Qty * existing.PriceOutput;
        }
        else
        {
            Details.Add(new BookingDetailLineViewModel
            {
                ProductId = product.Id,
                ProductName = product.Name,
                UnitName = product.UnitName,
                PriceOutput = product.PriceOutput,
                Qty = 1,
                Total = product.PriceOutput,
                Note = string.Empty
            });
        }

        RenumberLines();

        if (IsOvernightTour)
        {
            var sumTotal = Details.Sum(d => d.Total);
            PrePaymenInput = sumTotal.ToString("N0", CultureInfo.InvariantCulture);
        }

        RecalculateTotals();
    }

    [RelayCommand]
    private void RemoveDetailLine(BookingDetailLineViewModel? line)
    {
        if (line is null)
        {
            return;
        }

        Details.Remove(line);
        RenumberLines();
        RecalculateTotals();
    }

    [RelayCommand]
    private async Task SaveCheckInAsync()
    {
        if (IsBusy)
        {
            return;
        }

        var tourId = GetSelectedTourId();
        if (tourId == 0)
        {
            ErrorMessage = "Vui lòng chọn GHI TÍNH GIỜ hoặc QUA ĐÊM.";
            return;
        }

        var confirm = MessageBox.Show(
            $"Xác nhận mở phòng \"{_room.Name}\" ({(tourId == 1 ? "Thuê giờ" : "Qua đêm")})?",
            "Xác nhận mở phòng",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (confirm != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            IsBusy = true;
            ErrorMessage = string.Empty;

            var result = await _bookingService.CheckInAsync(BuildRequest());
            if (!result.Succeeded)
            {
                ErrorMessage = result.Message;
                return;
            }

            HasChanges = true;
            Log.Information("Mở phòng {RoomName} thành công (Bill #{BillId})", _room.Name, result.BillId);
            RequestClose?.Invoke(true);
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Lỗi khi mở phòng: {ex.Message}";
            Log.Error(ex, "Lỗi mở phòng #{RoomId}", _room.Id);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task UpdateBillAsync()
    {
        if (IsBusy)
        {
            return;
        }

        var tourId = GetSelectedTourId();
        if (tourId == 0)
        {
            ErrorMessage = "Vui lòng chọn GHI TÍNH GIỜ hoặc QUA ĐÊM.";
            return;
        }

        var confirm = MessageBox.Show(
            "Bạn có chắc chắn muốn cập nhật thông tin phòng?",
            "Xác nhận cập nhật",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (confirm != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            IsBusy = true;
            ErrorMessage = string.Empty;

            var result = await _bookingService.UpdateOpenBillAsync(BuildRequest());
            if (!result.Succeeded)
            {
                ErrorMessage = result.Message;
                return;
            }

            HasChanges = true;
            Log.Information("Cập nhật Bill #{BillId} phòng {RoomName} thành công", BillId, _room.Name);
            MessageBox.Show(result.Message, "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
            RequestClose?.Invoke(true);
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Lỗi khi cập nhật phòng: {ex.Message}";
            Log.Error(ex, "Lỗi cập nhật Bill #{BillId}", BillId);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task CancelBillAsync()
    {
        if (IsBusy || BillId <= 0)
        {
            return;
        }

        var confirm = MessageBox.Show(
            $"Bạn có chắc chắn muốn hủy phòng \"{_room.Name}\"?\n(Chỉ được hủy trong vòng 15 phút kể từ lúc nhận phòng)",
            "Xác nhận hủy phòng",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (confirm != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            IsBusy = true;
            ErrorMessage = string.Empty;

            var result = await _bookingService.CancelOpenBillAsync(BillId, _room.Id, Note, _actorUsername);
            if (!result.Succeeded)
            {
                ErrorMessage = result.Message;
                return;
            }

            HasChanges = true;
            Log.Information("Hủy phòng {RoomName} (Bill #{BillId}) thành công", _room.Name, BillId);
            MessageBox.Show(result.Message, "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
            RequestClose?.Invoke(true);
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Lỗi khi hủy phòng: {ex.Message}";
            Log.Error(ex, "Lỗi hủy Bill #{BillId}", BillId);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task CheckOutAsync()
    {
        if (IsBusy || BillId <= 0)
        {
            return;
        }

        var confirm = MessageBox.Show(
            $"Bạn có chắc chắn muốn tính giờ và thanh toán cho phòng \"{_room.Name}\"?",
            "Xác nhận thanh toán",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (confirm != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            IsBusy = true;
            ErrorMessage = string.Empty;

            var result = await _bookingService.CheckOutAsync(BuildRequest());
            if (!result.Succeeded)
            {
                ErrorMessage = result.Message;
                return;
            }

            HasChanges = true;
            PaidBillId = result.BillId;
            Log.Information("Thanh toán phòng {RoomName} (Bill #{BillId}) thành công", _room.Name, result.BillId);
            RequestClose?.Invoke(true);
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Lỗi khi thanh toán: {ex.Message}";
            Log.Error(ex, "Lỗi thanh toán Bill #{BillId}", BillId);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void Close()
    {
        RequestClose?.Invoke(false);
    }

    private int GetSelectedTourId()
    {
        if (IsHourlyTour) return 1;
        if (IsOvernightTour) return 2;
        return 0;
    }

    private SaveBookingBillRequest BuildRequest()
    {
        var total = Details.Sum(d => d.Total);
        var phuThu = ParseMoney(PhuThuInput);
        var saleOff = ParseMoney(SaleOffInput);
        var paymen = total + phuThu - saleOff;
        var prePaymen = ParseMoney(PrePaymenInput);
        var hasPaymen = paymen - prePaymen;

        return new SaveBookingBillRequest
        {
            BillId = BillId,
            RoomId = _room.Id,
            DateInput = DateInput,
            TourId = GetSelectedTourId(),
            TypeRoomId = IsFanRoom ? 2 : 1,
            MotoNumber = MotoNumber,
            Total = total,
            PhuThu = phuThu,
            SaleOff = saleOff,
            Paymen = paymen,
            PrePaymen = prePaymen,
            HasPaymen = hasPaymen,
            Note = Note,
            ActorUsername = _actorUsername,
            Details = Details
                .Select(d => new BookingBillDetailDraftDto
                {
                    ProductId = d.ProductId,
                    ProductName = d.ProductName,
                    UnitName = d.UnitName,
                    PriceOutput = d.PriceOutput,
                    Qty = d.Qty,
                    Total = d.Total,
                    Note = d.Note,
                    FType = d.FType
                })
                .ToList()
        };
    }

    private void RenumberLines()
    {
        for (var i = 0; i < Details.Count; i++)
        {
            Details[i].LineNo = i + 1;
        }
    }

    private void RecalculateTotals()
    {
        var total = Details.Sum(d => d.Total);
        var phuThu = ParseMoney(PhuThuInput);
        var saleOff = ParseMoney(SaleOffInput);
        var paymen = total + phuThu - saleOff;
        var prePaymen = ParseMoney(PrePaymenInput);
        var hasPaymen = paymen - prePaymen;

        TotalText = total.ToString("N0", CultureInfo.InvariantCulture);
        PaymenText = paymen.ToString("N0", CultureInfo.InvariantCulture);
        HasPaymenText = hasPaymen.ToString("N0", CultureInfo.InvariantCulture);
    }

    private static decimal ParseMoney(string? input)
    {
        var cleaned = (input ?? string.Empty)
            .Replace(",", string.Empty)
            .Replace(".", string.Empty)
            .Replace(" ", string.Empty)
            .Trim();

        return decimal.TryParse(cleaned, NumberStyles.Integer, CultureInfo.InvariantCulture, out var val)
            ? val
            : 0m;
    }
}
