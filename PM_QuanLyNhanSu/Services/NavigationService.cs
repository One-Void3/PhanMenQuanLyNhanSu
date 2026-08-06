using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace PM_QuanLyNhanSu.Services;

public sealed class NavigationService : INavigationService
{
    private object? _currentViewModel;

    public object? CurrentViewModel
    {
        get => _currentViewModel;

        private set
        {
            if (ReferenceEquals(_currentViewModel, value))
            {
                return;
            }

            _currentViewModel = value;
            OnPropertyChanged();
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public void NavigateTo(object viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        CurrentViewModel = viewModel;
    }

    private void OnPropertyChanged(
        [CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(
            this,
            new PropertyChangedEventArgs(propertyName));
    }
}