using System.Windows;
using QuanITSoft.Hotel.Application.DTOs.Booking;

namespace QuanITSoft.Hotel.Desktop.Views;

public partial class ChangeRoomDialogWindow : Window
{
    public int SelectedFromRoomId { get; private set; }

    public int SelectedToRoomId { get; private set; }

    public ChangeRoomDialogWindow(
        IReadOnlyList<BookingRoomCardDto> occupiedRooms,
        IReadOnlyList<BookingRoomCardDto> availableRooms)
    {
        InitializeComponent();

        FromRoomComboBox.ItemsSource = occupiedRooms;
        ToRoomComboBox.ItemsSource = availableRooms;

        if (occupiedRooms.Count > 0)
        {
            FromRoomComboBox.SelectedIndex = 0;
        }

        if (availableRooms.Count > 0)
        {
            ToRoomComboBox.SelectedIndex = 0;
        }
    }

    private void OnConfirmClick(object sender, RoutedEventArgs e)
    {
        if (FromRoomComboBox.SelectedValue is not int fromId || fromId <= 0)
        {
            MessageBox.Show("Vui lòng chọn phòng đang có khách.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (ToRoomComboBox.SelectedValue is not int toId || toId <= 0)
        {
            MessageBox.Show("Vui lòng chọn phòng trống cần chuyển tới.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var confirm = MessageBox.Show(
            "Xác nhận đổi phòng?",
            "Xác nhận",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (confirm != MessageBoxResult.Yes)
        {
            return;
        }

        SelectedFromRoomId = fromId;
        SelectedToRoomId = toId;
        DialogResult = true;
        Close();
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
