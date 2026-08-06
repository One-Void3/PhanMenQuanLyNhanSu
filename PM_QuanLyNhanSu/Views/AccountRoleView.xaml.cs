using PM_QuanLyNhanSu.ViewModels;
using System.Windows;
using System.Windows.Controls;

namespace PM_QuanLyNhanSu.Views;

public partial class AccountRoleView : UserControl
{
    private AccountRoleViewModel? _subscribedViewModel;

    public AccountRoleView()
    {
        InitializeComponent();
        Loaded += AccountRoleView_Loaded;
        Unloaded += AccountRoleView_Unloaded;
    }

    private async void AccountRoleView_Loaded(
        object sender,
        RoutedEventArgs e)
    {
        if (DataContext is not AccountRoleViewModel viewModel)
        {
            return;
        }

        if (!ReferenceEquals(_subscribedViewModel, viewModel))
        {
            UnsubscribeFromViewModel();

            _subscribedViewModel = viewModel;
            _subscribedViewModel.RequestPasswordClear +=
                ClearPasswordBoxes;
        }

        await viewModel.LoadAsync();
    }

    private void AccountRoleView_Unloaded(
        object sender,
        RoutedEventArgs e)
    {
        UnsubscribeFromViewModel();
    }

    private void UnsubscribeFromViewModel()
    {
        if (_subscribedViewModel is null)
        {
            return;
        }

        _subscribedViewModel.RequestPasswordClear -=
            ClearPasswordBoxes;

        _subscribedViewModel = null;
    }

    private void ClearPasswordBoxes()
    {
        CreatePasswordBox.Clear();
        CreateConfirmPasswordBox.Clear();
        CurrentPasswordBox.Clear();
        ResetPasswordBox.Clear();
        ResetConfirmPasswordBox.Clear();
    }

    private void CreatePasswordBox_PasswordChanged(
        object sender,
        RoutedEventArgs e)
    {
        if (DataContext is AccountRoleViewModel viewModel)
        {
            viewModel.InitialPassword =
                CreatePasswordBox.Password;
        }
    }

    private void CreateConfirmPasswordBox_PasswordChanged(
        object sender,
        RoutedEventArgs e)
    {
        if (DataContext is AccountRoleViewModel viewModel)
        {
            viewModel.InitialPasswordConfirmation =
                CreateConfirmPasswordBox.Password;
        }
    }

    private void CurrentPasswordBox_PasswordChanged(
        object sender,
        RoutedEventArgs e)
    {
        if (DataContext is AccountRoleViewModel viewModel)
        {
            viewModel.CurrentPassword =
                CurrentPasswordBox.Password;
        }
    }

    private void ResetPasswordBox_PasswordChanged(
        object sender,
        RoutedEventArgs e)
    {
        if (DataContext is AccountRoleViewModel viewModel)
        {
            viewModel.NewPassword =
                ResetPasswordBox.Password;
        }
    }

    private void ResetConfirmPasswordBox_PasswordChanged(
        object sender,
        RoutedEventArgs e)
    {
        if (DataContext is AccountRoleViewModel viewModel)
        {
            viewModel.NewPasswordConfirmation =
                ResetConfirmPasswordBox.Password;
        }
    }
}