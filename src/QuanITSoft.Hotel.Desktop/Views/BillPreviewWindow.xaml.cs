using System.Windows;
using QuanITSoft.Hotel.Application.DTOs.Bills;

namespace QuanITSoft.Hotel.Desktop.Views;

public partial class BillPreviewWindow : Window
{
    public BillPreviewWindow(BillPaymentItemDto bill)
    {
        ArgumentNullException.ThrowIfNull(bill);

        InitializeComponent();
        DataContext = bill;
    }

    private void OnCloseClick(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
