using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using QuanITSoft.Hotel.Application.DTOs.Booking;
using QuanITSoft.Hotel.Desktop.ViewModels;

namespace QuanITSoft.Hotel.Desktop.Views.Pages;

public partial class BookingView : UserControl
{
    public BookingView()
    {
        InitializeComponent();
    }

    private void OnRoomCardMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2 &&
            sender is FrameworkElement element &&
            element.DataContext is BookingRoomCardDto room &&
            DataContext is BookingViewModel vm)
        {
            vm.OpenRoomCommand.Execute(room);
            e.Handled = true;
        }
    }
}
