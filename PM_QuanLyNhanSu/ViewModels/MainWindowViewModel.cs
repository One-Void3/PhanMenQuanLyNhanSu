using PM_QuanLyNhanSu.Commands;
using PM_QuanLyNhanSu.Services;
using System;
using System.Windows.Input;

namespace PM_QuanLyNhanSu.ViewModels;

public sealed class MainWindowViewModel
{
    public ICommand NavigateDepartmentSalaryReportCommand { get; }
    public ICommand NavigateRewardDisciplineCommand { get; }
    public ICommand NavigateSalaryCommand { get; }
    public ICommand NavigateLeaveRequestCommand { get; }
    public ICommand NavigateAttendanceCommand { get; }
    public ICommand NavigateContractCommand { get; }
    public ICommand NavigateJobPositionCommand { get; }
    private readonly string _roleCode;
    public ICommand NavigateAccountRoleCommand { get; }
    public INavigationService NavigationService { get; }

    public ICommand NavigateDashboardCommand { get; }

    public ICommand NavigateDepartmentCommand { get; }

    public ICommand NavigateEmployeeCommand { get; }

    public MainWindowViewModel(
        INavigationService navigationService)
    {
        NavigationService = navigationService
            ?? throw new ArgumentNullException(
                nameof(navigationService));

        /*
         * App.CurrentUser được gán sau khi AuthenticationService
         * truy vấn thành công bảng account, approle và employee.
         */
        if (!App.CurrentUser.IsAuthenticated)
        {
            throw new InvalidOperationException(
                "Chưa có tài khoản đăng nhập.");
        }

        _roleCode = App.CurrentUser.RoleCode
            .Trim()
            .ToUpperInvariant();

        NavigateDashboardCommand =
            new RelayCommand(
                _ => NavigateDashboard());

        NavigateDepartmentCommand =
            new RelayCommand(
                _ => NavigateDepartment());

        NavigateEmployeeCommand =
            new RelayCommand(
                _ => NavigateEmployee());

        NavigateAccountRoleCommand =
           new RelayCommand(
               _ => NavigateAccountRole());

        NavigateJobPositionCommand =
          new RelayCommand(
              _ => NavigateJobPosition());

        NavigateContractCommand =
            new RelayCommand(
                _ => NavigateContract());

        NavigateAttendanceCommand =
            new RelayCommand(
                _ => NavigateAttendance());

        NavigateLeaveRequestCommand =
            new RelayCommand(
                _ => NavigateLeaveRequest());

        NavigateSalaryCommand =
            new RelayCommand(
                _ => NavigateSalary());

        NavigateRewardDisciplineCommand =
            new RelayCommand(
                _ => NavigateRewardDiscipline());

        NavigateDepartmentSalaryReportCommand =
    new RelayCommand(
        _ => NavigateDepartmentSalaryReport());

        // Trang mặc định sau khi đăng nhập.
        NavigateDashboard();
    }

    // =========================================================
    // THÔNG TIN NGƯỜI ĐĂNG NHẬP
    // =========================================================

    public string CurrentUserName =>
        App.CurrentUser.FullName;

    public string CurrentRoleCode =>
        _roleCode;


    // =========================================================
    // QUYỀN HIỂN THỊ MENU
    // =========================================================

    public bool ShowDashboardMenu => true;

    public bool ShowDepartmentMenu =>
        _roleCode is "ADMIN" or "HR" or "MANAGER";

    public bool ShowJobPositionMenu =>
        _roleCode is "ADMIN" or "HR" or "MANAGER";

    /*
     * ADMIN, HR: quản lý danh sách.
     * MANAGER: xem cấp dưới.
     * EMPLOYEE: xem hồ sơ cá nhân.
     */
    public bool ShowEmployeeMenu => true;

    /*
     * ADMIN: toàn quyền.
     * HR: xem hạn chế.
     * EMPLOYEE: đổi mật khẩu.
     * MANAGER: không được truy cập.
     */
    public bool ShowAccountRoleMenu =>
        _roleCode is "ADMIN" or "HR" or "EMPLOYEE";

    public bool ShowContractMenu => true;

    public bool ShowAttendanceMenu => true;

    public bool ShowLeaveRequestMenu => true;

    public bool ShowSalaryMenu => true;

    public bool ShowRewardDisciplineMenu => true;

    public bool ShowReportMenu =>
    _roleCode is "ADMIN" or "HR" or "MANAGER";



    //public bool ShowSystemConfigurationMenu =>
    //    _roleCode == "ADMIN";

    // =========================================================
    // ĐIỀU HƯỚNG
    // =========================================================

    private void NavigateDashboard()
    {
        NavigationService.NavigateTo(
            new DashboardViewModel(
                App.CurrentUser));
    }

    private void NavigateDepartment()
    {
        NavigationService.NavigateTo(
            new DepartmentViewModel());
    }

    private void NavigateEmployee()
    {
        NavigationService.NavigateTo(
            new EmployeeViewModel());
    }
    private void NavigateAccountRole()
    {
        NavigationService.NavigateTo(
            new AccountRoleViewModel());
    }

    private void NavigateJobPosition()
    {
        NavigationService.NavigateTo(
            new JobPositionViewModel());
    }

    private void NavigateContract()
    {
        NavigationService.NavigateTo(
            new ContractViewModel());
    }

    private void NavigateAttendance()
    {
        NavigationService.NavigateTo(
            new AttendanceViewModel());
    }

    private void NavigateLeaveRequest()
    {
        NavigationService.NavigateTo(
            new LeaveRequestViewModel());
    }
    private void NavigateSalary()
    {
        NavigationService.NavigateTo(
            new SalaryViewModel());
    }

    private void NavigateRewardDiscipline()
    {
        NavigationService.NavigateTo(
            new RewardDisciplineViewModel());
    }
    private void NavigateDepartmentSalaryReport()
    {
        NavigationService.NavigateTo(
            new DepartmentSalaryReportViewModel());
    }
}