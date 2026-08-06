using System.ComponentModel;

namespace PM_QuanLyNhanSu.Services;

public interface INavigationService : INotifyPropertyChanged
{
    /// <summary>
    /// ViewModel đang được hiển thị trong MainWindow.
    /// </summary>
    object? CurrentViewModel { get; }

    /// <summary>
    /// Chuyển sang một ViewModel khác.
    /// </summary>
    void NavigateTo(object viewModel);
}