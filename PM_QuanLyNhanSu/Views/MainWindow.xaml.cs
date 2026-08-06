using PM_QuanLyNhanSu.Services;
using PM_QuanLyNhanSu.ViewModels;
using System.Windows;

namespace PM_QuanLyNhanSu.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        var navigationService =
            new NavigationService();

        DataContext =
            new MainWindowViewModel(
                navigationService);
    }

    private void LogoutButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        App.CurrentUser.Clear();

        var loginWindow =
            new LoginWindow();

        Application.Current.MainWindow =
            loginWindow;

        loginWindow.Show();

        Close();
    }
}