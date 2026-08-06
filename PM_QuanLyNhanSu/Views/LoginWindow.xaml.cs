using PM_QuanLyNhanSu.Services;
using System.Windows;

namespace PM_QuanLyNhanSu.Views;

public partial class LoginWindow : Window
{
    private readonly AuthenticationService
        _authenticationService;

    public LoginWindow()
    {
        InitializeComponent();

        _authenticationService =
            new AuthenticationService();

        Loaded += LoginWindow_Loaded;
    }

    private void LoginWindow_Loaded(
        object sender,
        RoutedEventArgs e)
    {
        UsernameTextBox.Focus();
    }

    private async void LoginButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        ResetValidationMessages();

        string username =
            UsernameTextBox.Text.Trim();

        string password =
    ShowPasswordButton.IsChecked == true
        ? VisiblePasswordInput.Text
        : PasswordInput.Password;

        bool inputIsValid = ValidateInput(
            username,
            password);

        if (!inputIsValid)
        {
            return;
        }

        SetLoadingState(true);

        try
        {
            LoginResult result =
                await _authenticationService.LoginAsync(
                    username,
                    password);

            switch (result.Status)
            {
                case LoginStatus.Success:
                    HandleSuccessfulLogin(result);
                    break;

                case LoginStatus.Locked:
                    ShowLockedAccount(result);
                    break;

                case LoginStatus.Disabled:
                    ShowLoginError(result.Message);
                    break;

                case LoginStatus.InvalidCredentials:
                    ShowInvalidCredentials(result);
                    break;

                default:
                    ShowLoginError(
                        "Không thể xác định kết quả đăng nhập.");
                    break;
            }
        }
        catch (Exception exception)
        {
            ShowLoginError(
                "Không thể kết nối hoặc truy vấn database.\n" +
                exception.Message);
        }
        finally
        {
            /*
             * Không bật lại nút khi cửa sổ đã đóng
             * sau đăng nhập thành công.
             */
            if (IsLoaded)
            {
                SetLoadingState(false);
            }
        }
    }

    private bool ValidateInput(
        string username,
        string password)
    {
        bool isValid = true;

        if (string.IsNullOrWhiteSpace(username))
        {
            UsernameErrorText.Visibility =
                Visibility.Visible;

            isValid = false;
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            PasswordErrorText.Visibility =
                Visibility.Visible;

            isValid = false;
        }

        return isValid;
    }

    private void HandleSuccessfulLogin(
        LoginResult result)
    {
        /*
         * Các giá trị này đều vừa được lấy từ PostgreSQL.
         */
        App.CurrentUser.SetUser(
            result.AccountId,
            result.EmployeeId,
            result.Username,
            result.FullName,
            result.RoleCode,
            result.DepartmentId,
            result.DepartmentName);

        OpenMainWindow();
    }

    private void ShowInvalidCredentials(
        LoginResult result)
    {
        string message = result.Message;

        if (result.RemainingAttempts > 0)
        {
            message +=
                $"\nBạn còn {result.RemainingAttempts} " +
                "lần đăng nhập trước khi bị khóa.";
        }

        ShowLoginError(message);

        ClearPasswordInputs();
    }

    private void ShowLockedAccount(
        LoginResult result)
    {
        string message = result.Message;

        if (result.LockedUntil.HasValue)
        {
            DateTime localLockedUntil =
                result.LockedUntil.Value.ToLocalTime();

            message +=
                $"\nCó thể thử lại sau " +
                $"{localLockedUntil:HH:mm dd/MM/yyyy}.";
        }

        LockedAccountMessageText.Text = message;

        LockedAccountPanel.Visibility =
            Visibility.Visible;

        LoginErrorPanel.Visibility =
            Visibility.Collapsed;
    }

    private void ShowLoginError(string message)
    {
        LoginErrorText.Text = message;

        LoginErrorPanel.Visibility =
            Visibility.Visible;

        LockedAccountPanel.Visibility =
            Visibility.Collapsed;
    }

    private void ResetValidationMessages()
    {
        UsernameErrorText.Visibility =
            Visibility.Collapsed;

        PasswordErrorText.Visibility =
            Visibility.Collapsed;

        LoginErrorPanel.Visibility =
            Visibility.Collapsed;

        LockedAccountPanel.Visibility =
            Visibility.Collapsed;
    }

    private void SetLoadingState(bool isLoading)
    {
        UsernameTextBox.IsEnabled =
            !isLoading;

        PasswordInput.IsEnabled =
            !isLoading;

        VisiblePasswordInput.IsEnabled =
            !isLoading;

        ShowPasswordButton.IsEnabled =
            !isLoading;

        LoginButton.IsEnabled =
            !isLoading;

        RememberMeCheckBox.IsEnabled =
            !isLoading;
    }

    private void OpenMainWindow()
    {
        var mainWindow = new MainWindow();

        Application.Current.MainWindow =
            mainWindow;

        mainWindow.Show();

        Close();
    }

    private void ShowPasswordButton_Checked(
    object sender,
    RoutedEventArgs e)
    {
        // Chuyển mật khẩu từ PasswordBox sang TextBox.
        VisiblePasswordInput.Text =
            PasswordInput.Password;

        PasswordInput.Visibility =
            Visibility.Collapsed;

        VisiblePasswordInput.Visibility =
            Visibility.Visible;

        ShowPasswordButton.ToolTip =
            "Ẩn mật khẩu";

        // Đưa con trỏ về cuối mật khẩu.
        VisiblePasswordInput.Focus();

        VisiblePasswordInput.CaretIndex =
            VisiblePasswordInput.Text.Length;
    }

    private void ShowPasswordButton_Unchecked(
        object sender,
        RoutedEventArgs e)
    {
        // Chuyển nội dung đã sửa ngược lại PasswordBox.
        PasswordInput.Password =
            VisiblePasswordInput.Text;

        VisiblePasswordInput.Visibility =
            Visibility.Collapsed;

        PasswordInput.Visibility =
            Visibility.Visible;

        ShowPasswordButton.ToolTip =
            "Hiển thị mật khẩu";

        PasswordInput.Focus();
    }

    private void ClearPasswordInputs()
    {
        // Việc bỏ chọn có thể kích hoạt sự kiện Unchecked.
        ShowPasswordButton.IsChecked = false;

        PasswordInput.Clear();
        VisiblePasswordInput.Clear();

        PasswordInput.Visibility =
            Visibility.Visible;

        VisiblePasswordInput.Visibility =
            Visibility.Collapsed;

        PasswordInput.Focus();
    }
}