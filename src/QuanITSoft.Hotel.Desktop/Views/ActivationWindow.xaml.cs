using System.Windows;
using QuanITSoft.Hotel.Desktop.ViewModels;

namespace QuanITSoft.Hotel.Desktop.Views;

public partial class ActivationWindow : Window
{
    private readonly ActivationViewModel _viewModel;

    public ActivationWindow(ActivationViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        InitializeComponent();

        _viewModel = viewModel;
        DataContext = _viewModel;

        _viewModel.RequestClose += OnRequestClose;
        Loaded += (_, _) => LicenseKeyTextBox.Focus();
        Closed += OnClosed;
    }

    private void OnRequestClose(bool activated)
    {
        DialogResult = activated;
        Close();
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _viewModel.RequestClose -= OnRequestClose;
    }
}
