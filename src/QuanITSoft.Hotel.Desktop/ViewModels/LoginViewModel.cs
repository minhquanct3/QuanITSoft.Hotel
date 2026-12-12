using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using QuanITSoft.Hotel.Application.DTOs.Auth;
using QuanITSoft.Hotel.Application.Interfaces;
using QuanITSoft.Hotel.Desktop.Services;
using Serilog;

namespace QuanITSoft.Hotel.Desktop.ViewModels;

public sealed partial class LoginViewModel : ObservableObject
{
    private readonly IAuthService _authService;
    private readonly LoginCredentialStore _credentialStore;

    [ObservableProperty]
    private string _username = string.Empty;

    [ObservableProperty]
    private string _password = string.Empty;

    [ObservableProperty]
    private bool _rememberMe;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    private bool _isBusy;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public bool IsNotBusy => !IsBusy;

    public AuthenticatedUserDto? AuthenticatedUser { get; private set; }

    public event Action<bool>? RequestClose;

    public LoginViewModel(
        IAuthService authService,
        LoginCredentialStore credentialStore)
    {
        ArgumentNullException.ThrowIfNull(authService);
        ArgumentNullException.ThrowIfNull(credentialStore);

        _authService = authService;
        _credentialStore = credentialStore;

        LoadSavedCredentials();
    }

    private void LoadSavedCredentials()
    {
        var saved = _credentialStore.Load();
        if (saved is null)
        {
            return;
        }

        Username = saved.Username;
        Password = saved.Password;
        RememberMe = true;
    }

    [RelayCommand]
    private async Task LoginAsync()
    {
        if (IsBusy)
        {
            return;
        }

        try
        {
            IsBusy = true;
            ErrorMessage = string.Empty;

            var result = await _authService.LoginAsync(Username, Password);
            if (!result.Succeeded || result.User is null)
            {
                ErrorMessage = result.ErrorMessage ?? "Đăng nhập thất bại.";
                Log.Warning("Đăng nhập thất bại cho tài khoản {Username}: {Reason}", Username, ErrorMessage);
                return;
            }

            if (RememberMe)
            {
                _credentialStore.Save(result.User.Username, Password);
            }
            else
            {
                _credentialStore.Clear();
            }

            AuthenticatedUser = result.User;
            Log.Information(
                "Đăng nhập thành công: {Username} (Vai trò: {Role})",
                result.User.Username,
                result.User.Role);

            RequestClose?.Invoke(true);
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Lỗi hệ thống khi đăng nhập: {ex.Message}";
            Log.Error(ex, "Lỗi ngoại lệ trong quá trình đăng nhập");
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
}
