using PM_QuanLyNhanSu.ViewModels;
using System.Windows;
using System.Windows.Controls;

namespace PM_QuanLyNhanSu.Views;

public partial class LeaveRequestView : UserControl
{
    public LeaveRequestView()
    {
        InitializeComponent();
        Loaded += LeaveRequestView_Loaded;
    }

    private async void LeaveRequestView_Loaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is LeaveRequestViewModel viewModel)
        {
            await viewModel.LoadAsync();
        }
    }
}