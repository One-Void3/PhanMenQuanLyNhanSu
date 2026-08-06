using PM_QuanLyNhanSu.ViewModels;
using System.Windows;
using System.Windows.Controls;

namespace PM_QuanLyNhanSu.Views;

public partial class JobPositionView : UserControl
{
    public JobPositionView()
    {
        InitializeComponent();
        Loaded += JobPositionView_Loaded;
    }

    private async void JobPositionView_Loaded(
        object sender,
        RoutedEventArgs e)
    {
        if (DataContext is JobPositionViewModel viewModel)
        {
            await viewModel.LoadAsync();
        }
    }
}