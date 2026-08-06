using PM_QuanLyNhanSu.ViewModels;
using System.Windows;
using System.Windows.Controls;

namespace PM_QuanLyNhanSu.Views;

public partial class EmployeeView : UserControl
{
    public EmployeeView()
    {
        InitializeComponent();
        Loaded += EmployeeView_Loaded;
    }

    private async void EmployeeView_Loaded(
        object sender,
        RoutedEventArgs e)
    {
        if (DataContext is EmployeeViewModel viewModel)
        {
            await viewModel.LoadAsync();
        }
    }
}