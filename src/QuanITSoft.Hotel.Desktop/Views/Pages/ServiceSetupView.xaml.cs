using System.Windows.Controls;
using System.Windows.Input;
using QuanITSoft.Hotel.Desktop.ViewModels;

namespace QuanITSoft.Hotel.Desktop.Views.Pages;

public partial class ServiceSetupView : UserControl
{
    public ServiceSetupView()
    {
        InitializeComponent();
    }

    private void OnSearchKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DataContext is ServiceSetupViewModel vm)
        {
            vm.LoadCommand.Execute(null);
            e.Handled = true;
        }
    }
}
