using PM_QuanLyNhanSu.ViewModels;
using System.Windows;
using System.Windows.Controls;

namespace PM_QuanLyNhanSu.Views;

public partial class DepartmentSalaryReportView :
    UserControl
{
    private bool _hasLoaded;

    public DepartmentSalaryReportView()
    {
        InitializeComponent();
        Loaded +=
            DepartmentSalaryReportView_Loaded;
    }

    private async void DepartmentSalaryReportView_Loaded(
        object sender,
        RoutedEventArgs e)
    {
        if (_hasLoaded)
        {
            return;
        }

        _hasLoaded = true;

        if (DataContext
            is DepartmentSalaryReportViewModel viewModel)
        {
            await viewModel.LoadAsync();
        }
    }
}