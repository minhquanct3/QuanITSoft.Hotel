using System.Windows.Controls;
using System.Windows.Input;
using QuanITSoft.Hotel.Desktop.ViewModels;

namespace QuanITSoft.Hotel.Desktop.Views.Pages;

public partial class OverviewView : UserControl
{
    public OverviewView()
    {
        InitializeComponent();
    }

    private void OnSearchKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DataContext is OverviewViewModel vm)
        {
            vm.SearchCommand.Execute(null);
            e.Handled = true;
        }
    }
}
