using PM_QuanLyNhanSu.ViewModels;
using System.Windows;
using System.Windows.Controls;

namespace PM_QuanLyNhanSu.Views;

public partial class RewardDisciplineView : UserControl
{
    public RewardDisciplineView()
    {
        InitializeComponent();
        Loaded += RewardDisciplineView_Loaded;
    }

    private async void RewardDisciplineView_Loaded(
        object sender,
        RoutedEventArgs e)
    {
        if (DataContext is RewardDisciplineViewModel viewModel)
        {
            await viewModel.LoadAsync();
        }
    }
}