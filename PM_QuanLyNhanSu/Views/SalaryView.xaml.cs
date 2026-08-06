using PM_QuanLyNhanSu.ViewModels;
using System.Windows;
using System.Windows.Controls;

namespace PM_QuanLyNhanSu.Views;

public partial class SalaryView : UserControl
{
    public SalaryView()
    {
        InitializeComponent();
        Loaded += SalaryView_Loaded;
    }

    private async void SalaryView_Loaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is SalaryViewModel viewModel)
        {
            await viewModel.LoadAsync();
        }
    }
}