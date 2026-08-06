using PM_QuanLyNhanSu.ViewModels;
using System.Windows;
using System.Windows.Controls;

namespace PM_QuanLyNhanSu.Views;

public partial class DepartmentView : UserControl
{
    public DepartmentView()
    {
        InitializeComponent();
        Loaded += DepartmentView_Loaded;
    }

    private async void DepartmentView_Loaded(
        object sender,
        RoutedEventArgs e)
    {
        if (DataContext is DepartmentViewModel viewModel)
        {
            await viewModel.LoadAsync();
        }
    }
}