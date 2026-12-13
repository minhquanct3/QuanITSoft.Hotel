using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using QuanITSoft.Hotel.Desktop.Services;
using QuanITSoft.Licensing;
using Serilog;

namespace QuanITSoft.Hotel.Desktop.ViewModels;

public sealed partial class ActivationViewModel : ObservableObject
{
    private readonly HotelLicenseService _licenseService;

    [ObservableProperty]
    private string _machineCode;

    [ObservableProperty]
    private string _licenseKeyInput = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasStatusMessage))]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private bool _isStatusError = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    private bool _isBusy;

    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);

    public bool IsNotBusy => !IsBusy;

    public event Action<bool>? RequestClose;

    public ActivationViewModel(HotelLicenseService licenseService)
    {
        ArgumentNullException.ThrowIfNull(licenseService);

        _licenseService = licenseService;
        _machineCode = HardwareIdHelper.GetMachineCode();
    }

    public void SetInitialStatus(string? message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        IsStatusError = true;
        StatusMessage = message;
    }

    [RelayCommand]
    private void CopyMachineCode()
    {
        try
        {
            Clipboard.SetText(MachineCode);
            IsStatusError = false;
            StatusMessage = "Đã sao chép Mã Máy vào Clipboard. Vui lòng gửi mã này cho QuanITSoft để nhận License Key.";
        }
        catch (Exception ex)
        {
            IsStatusError = true;
            StatusMessage = $"Không thể sao chép Mã Máy: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task ActivateAsync()
    {
        if (IsBusy)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(LicenseKeyInput))
        {
            IsStatusError = true;
            StatusMessage = "Vui lòng dán hoặc nhập License Key.";
            return;
        }

        try
        {
            IsBusy = true;
            StatusMessage = string.Empty;

            var result = await _licenseService.ActivateLicenseAsync(LicenseKeyInput);
            if (!result.IsValid || result.Payload is null)
            {
                IsStatusError = true;
                StatusMessage = result.Message;
                Log.Warning("Kích hoạt bản quyền thất bại: {Status} - {Message}", result.Status, result.Message);
                return;
            }

            IsStatusError = false;
            StatusMessage = $"Kích hoạt thành công! Gói {result.Payload.Edition} - Khách hàng: {result.Payload.CustomerName}.";

            Log.Information(
                "Kích hoạt bản quyền thành công cho {CustomerName} (Gói: {Edition}, MachineCode: {MachineCode})",
                result.Payload.CustomerName,
                result.Payload.Edition,
                result.Payload.MachineCode);

            MessageBox.Show(
                StatusMessage,
                "QuanITSoft Hotel - Kích hoạt thành công",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            RequestClose?.Invoke(true);
        }
        catch (Exception ex)
        {
            IsStatusError = true;
            StatusMessage = $"Lỗi hệ thống khi kích hoạt: {ex.Message}";
            Log.Error(ex, "Lỗi ngoại lệ khi kích hoạt bản quyền");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void Exit()
    {
        RequestClose?.Invoke(false);
    }
}
