using System.Windows;
using QuanITSoft.Hotel.Desktop.ViewModels;

namespace QuanITSoft.Hotel.Desktop.Views;

public partial class RoomBookingDialogWindow : Window
{
    private readonly RoomBookingDialogViewModel _viewModel;

    public RoomBookingDialogWindow(RoomBookingDialogViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        InitializeComponent();
        _viewModel = viewModel;
        DataContext = _viewModel;

        _viewModel.RequestClose += OnRequestClose;
        Loaded += OnLoaded;
        Closed += OnClosed;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        await _viewModel.InitializeAsync();
    }

    private void OnRequestClose(bool result)
    {
        DialogResult = result;
        Close();
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _viewModel.RequestClose -= OnRequestClose;
    }
}
