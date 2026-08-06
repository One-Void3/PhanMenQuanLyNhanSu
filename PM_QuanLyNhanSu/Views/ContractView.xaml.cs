using PM_QuanLyNhanSu.ViewModels;
using System.Windows;
using System.Windows.Controls;

namespace PM_QuanLyNhanSu.Views;

public partial class ContractView : UserControl
{
    public ContractView()
    {
        InitializeComponent();
        Loaded += ContractView_Loaded;
    }

    private async void ContractView_Loaded(
        object sender,
        RoutedEventArgs e)
    {
        if (DataContext is ContractViewModel viewModel)
        {
            await viewModel.LoadAsync();
        }
    }
}