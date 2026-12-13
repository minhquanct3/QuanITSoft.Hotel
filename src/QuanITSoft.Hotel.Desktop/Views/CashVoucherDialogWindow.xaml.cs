using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using QuanITSoft.Hotel.Application.DTOs.Costs;

namespace QuanITSoft.Hotel.Desktop.Views;

public partial class CashVoucherDialogWindow : Window
{
    private readonly int _id;
    private readonly string? _actorUsername;

    public SaveCostRequest? ResultRequest { get; private set; }

    public CashVoucherDialogWindow(CostItemDto? existing, string? actorUsername)
    {
        InitializeComponent();

        _id = existing?.Id ?? 0;
        _actorUsername = actorUsername;

        if (existing is not null)
        {
            TitleText.Text = $"Cập nhật Phiếu Thu - Chi #{existing.Id}";
            SaveButton.Content = "Cập nhật";
            DateInputPicker.SelectedDate = existing.DateInput;
            TypeComboBox.SelectedIndex = existing.IsExpense ? 1 : 0;
            ContentTextBox.Text = existing.Content;
            ValueTextBox.Text = existing.Value.ToString("N0", CultureInfo.InvariantCulture);
            NoteTextBox.Text = existing.Note ?? string.Empty;
        }
        else
        {
            TitleText.Text = "Thêm Phiếu Thu - Chi mới";
            SaveButton.Content = "Lưu phiếu";
            DateInputPicker.SelectedDate = DateTime.Today;
            TypeComboBox.SelectedIndex = 0;
        }

        Loaded += (_, _) => ContentTextBox.Focus();
    }

    private void OnSaveClick(object sender, RoutedEventArgs e)
    {
        ErrorBanner.Visibility = Visibility.Collapsed;

        if (!DateInputPicker.SelectedDate.HasValue)
        {
            ShowError("Vui lòng chọn ngày tạo phiếu.");
            return;
        }

        var typeId = 0;
        if (TypeComboBox.SelectedItem is ComboBoxItem selectedItem &&
            int.TryParse(selectedItem.Tag?.ToString(), out var parsedType))
        {
            typeId = parsedType;
        }

        if (typeId is not (1 or 2))
        {
            ShowError("Vui lòng chọn loại phiếu.");
            return;
        }

        if (string.IsNullOrWhiteSpace(ContentTextBox.Text))
        {
            ShowError("Vui lòng nhập nội dung thu chi.");
            ContentTextBox.Focus();
            return;
        }

        if (!TryParseMoney(ValueTextBox.Text, out var amount) || amount <= 0)
        {
            ShowError("Vui lòng nhập số tiền hợp lệ (lớn hơn 0).");
            ValueTextBox.Focus();
            return;
        }

        ResultRequest = new SaveCostRequest(
            _id,
            DateInputPicker.SelectedDate.Value,
            typeId,
            ContentTextBox.Text,
            amount,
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

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorBanner.Visibility = Visibility.Visible;
    }

    private static bool TryParseMoney(string? input, out decimal value)
    {
        var cleaned = (input ?? string.Empty)
            .Replace(",", string.Empty)
            .Replace(".", string.Empty)
            .Replace(" ", string.Empty)
            .Trim();

        return decimal.TryParse(cleaned, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
    }
}
