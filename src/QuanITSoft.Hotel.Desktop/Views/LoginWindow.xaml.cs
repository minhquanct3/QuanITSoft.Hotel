using System.Windows;
using QuanITSoft.Hotel.Desktop.ViewModels;

namespace QuanITSoft.Hotel.Desktop.Views;

public partial class LoginWindow : Window
{
    private readonly LoginViewModel _viewModel;
    private bool _isInitializingPassword;

    public LoginWindow(LoginViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        InitializeComponent();

        _viewModel = viewModel;
        DataContext = _viewModel;

        _viewModel.RequestClose += OnRequestClose;
        Loaded += OnLoaded;
        Closed += OnClosed;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(_viewModel.Password))
        {
            _isInitializingPassword = true;
            PasswordInput.Password = _viewModel.Password;
            _isInitializingPassword = false;
        }

        if (string.IsNullOrWhiteSpace(_viewModel.Username))
        {
            UsernameTextBox.Focus();
        }
        else if (string.IsNullOrEmpty(_viewModel.Password))
        {
            PasswordInput.Focus();
        }
        else
        {
            LoginButton.Focus();
        }
    }

    private void OnPasswordChanged(object sender, RoutedEventArgs e)
    {
        if (_isInitializingPassword)
        {
            return;
        }

        _viewModel.Password = PasswordInput.Password;
    }

    private void OnRequestClose(bool succeeded)
    {
        DialogResult = succeeded;
        Close();
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _viewModel.RequestClose -= OnRequestClose;
    }
}
