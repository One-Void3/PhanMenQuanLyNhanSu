using PM_QuanLyNhanSu.ViewModels;
using System.Windows;
using System.Windows.Controls;

namespace PM_QuanLyNhanSu.Views;

public partial class AttendanceView : UserControl
{
    public AttendanceView()
    {
        InitializeComponent();
        Loaded += AttendanceView_Loaded;
    }

    private async void AttendanceView_Loaded(
        object sender,
        RoutedEventArgs e)
    {
        if (DataContext is AttendanceViewModel viewModel)
        {
            await viewModel.LoadAsync();
        }
    }
}