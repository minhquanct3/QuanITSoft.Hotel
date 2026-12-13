using System.Windows.Controls;
using System.Windows.Input;
using QuanITSoft.Hotel.Desktop.ViewModels;

namespace QuanITSoft.Hotel.Desktop.Views.Pages;

public partial class CashVoucherView : UserControl
{
    public CashVoucherView()
    {
        InitializeComponent();
    }

    private void OnSearchKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DataContext is CashVoucherViewModel vm)
        {
            vm.SearchCommand.Execute(null);
            e.Handled = true;
        }
    }
}
