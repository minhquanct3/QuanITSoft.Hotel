using System.Windows;
using QuanITSoft.Hotel.Application.Interfaces;
using QuanITSoft.Hotel.Desktop.Services;
using Serilog;

namespace QuanITSoft.Hotel.Desktop.Views;

public partial class ChangePasswordWindow : Window
{
    private readonly IAuthService _authService;
    private readonly LoginCredentialStore _credentialStore;
    private readonly string _username;

    public ChangePasswordWindow(
        IAuthService authService,
        LoginCredentialStore credentialStore,
        string username,
        string fullName)
    {
        ArgumentNullException.ThrowIfNull(authService);
        ArgumentNullException.ThrowIfNull(credentialStore);

        InitializeComponent();

        _authService = authService;
        _credentialStore = credentialStore;
        _username = username;

        AccountSubtitleText.Text = $"Tài khoản: {fullName} ({username})";
        Loaded += (_, _) => CurrentPasswordInput.Focus();
    }

    private async void OnSaveClick(object sender, RoutedEventArgs e)
    {
        SaveButton.IsEnabled = false;
        ErrorBanner.Visibility = Visibility.Collapsed;

        try
        {
            var result = await _authService.ChangePasswordAsync(
                _username,
                CurrentPasswordInput.Password,
                NewPasswordInput.Password,
                ConfirmPasswordInput.Password);

            if (!result.Succeeded)
            {
                ErrorText.Text = result.Message;
                ErrorBanner.Visibility = Visibility.Visible;
                return;
            }

            // Nếu tài khoản đang được lưu tự động thì cập nhật mật khẩu mới đã mã hóa
            var saved = _credentialStore.Load();
            if (saved is not null && string.Equals(saved.Username, _username, StringComparison.OrdinalIgnoreCase))
            {
                _credentialStore.Save(_username, NewPasswordInput.Password);
            }

            Log.Information("Đổi mật khẩu thành công cho tài khoản {Username}", _username);
            MessageBox.Show(result.Message, "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            ErrorText.Text = $"Lỗi hệ thống: {ex.Message}";
            ErrorBanner.Visibility = Visibility.Visible;
            Log.Error(ex, "Lỗi đổi mật khẩu cho tài khoản {Username}", _username);
        }
        finally
        {
            SaveButton.IsEnabled = true;
        }
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
