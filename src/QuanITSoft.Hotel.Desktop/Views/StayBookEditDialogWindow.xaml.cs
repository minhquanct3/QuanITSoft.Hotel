using System.Windows;
using QuanITSoft.Hotel.Application.DTOs.StayBook;

namespace QuanITSoft.Hotel.Desktop.Views;

public partial class StayBookEditDialogWindow : Window
{
    private readonly int _id;
    private readonly string? _actorUsername;

    public UpdateStayBookRequest? ResultRequest { get; private set; }

    public StayBookEditDialogWindow(StayBookItemDto item, string? actorUsername)
    {
        ArgumentNullException.ThrowIfNull(item);

        InitializeComponent();

        _id = item.Id;
        _actorUsername = actorUsername;

        RoomNameTextBox.Text = item.RoomName;
        CusNameTextBox.Text = item.CusName ?? string.Empty;
        SexComboBox.Text = item.Sex ?? string.Empty;
        BornTextBox.Text = item.Born ?? string.Empty;
        NationalityTextBox.Text = string.IsNullOrWhiteSpace(item.Nationality) ? "Việt Nam" : item.Nationality;
        CardNumberTextBox.Text = item.CardNumber ?? string.Empty;
        AddressTextBox.Text = item.Address ?? string.Empty;
        NoteTextBox.Text = item.Note ?? string.Empty;

        Loaded += (_, _) => CusNameTextBox.Focus();
    }

    private void OnSaveClick(object sender, RoutedEventArgs e)
    {
        ResultRequest = new UpdateStayBookRequest(
            _id,
            CusNameTextBox.Text,
            SexComboBox.Text,
            BornTextBox.Text,
            NationalityTextBox.Text,
            CardNumberTextBox.Text,
            AddressTextBox.Text,
            NoteTextBox.Text,
            _actorUsername);

        DialogResult = true;
        Close();
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
