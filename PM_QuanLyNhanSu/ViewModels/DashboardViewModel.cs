using Microsoft.EntityFrameworkCore;
using PM_QuanLyNhanSu.Models;
using PM_QuanLyNhanSu.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Media;

namespace PM_QuanLyNhanSu.ViewModels;

public sealed class DashboardViewModel : INotifyPropertyChanged
{
    private readonly CurrentUserSession _currentUser;

    private bool _isLoaded;
    private bool _isLoading;
    private string _errorMessage = string.Empty;
    private string _greetingText = string.Empty;
    private string _roleDisplayName = string.Empty;
    private string _scopeText = string.Empty;
    private Brush _roleBrush = Brushes.SteelBlue;
    private int _processingRatePercent;
    private int _processedOperations;
    private int _pendingOperations;
    private int _totalOperations;

    public DashboardViewModel(CurrentUserSession currentUser)
    {
        _currentUser = currentUser
            ?? throw new ArgumentNullException(nameof(currentUser));
    }

    public string GreetingText
    {
        get => _greetingText;
        private set => SetProperty(ref _greetingText, value);
    }

    public string RoleDisplayName
    {
        get => _roleDisplayName;
        private set => SetProperty(ref _roleDisplayName, value);
    }

    public string ScopeText
    {
        get => _scopeText;
        private set => SetProperty(ref _scopeText, value);
    }

    public Brush RoleBrush
    {
        get => _roleBrush;
        private set => SetProperty(ref _roleBrush, value);
    }

    public bool IsLoading
    {
        get => _isLoading;
        private set => SetProperty(ref _isLoading, value);
    }

    public string ErrorMessage
    {
        get => _errorMessage;
        private set
        {
            if (SetProperty(ref _errorMessage, value))
            {
                OnPropertyChanged(nameof(HasError));
            }
        }
    }

    public bool HasError =>
        !string.IsNullOrWhiteSpace(ErrorMessage);

    public string CurrentDateText =>
        DateTime.Now.ToString("'Hôm nay,' dd/MM/yyyy");

    public string TodayLabel =>
        DateTime.Now.ToString("dd/MM/yyyy");

    public int ProcessingRatePercent
    {
        get => _processingRatePercent;
        private set => SetProperty(ref _processingRatePercent, value);
    }

    public int ProcessedOperations
    {
        get => _processedOperations;
        private set => SetProperty(ref _processedOperations, value);
    }

    public int PendingOperations
    {
        get => _pendingOperations;
        private set => SetProperty(ref _pendingOperations, value);
    }

    public int TotalOperations
    {
        get => _totalOperations;
        private set => SetProperty(ref _totalOperations, value);
    }

    public ObservableCollection<DashboardKpiItem> KpiCards { get; } = [];

    public ObservableCollection<DashboardListItem> PrimaryItems { get; } = [];

    public ObservableCollection<DashboardNoticeItem> SecondaryItems { get; } = [];

    public ObservableCollection<DashboardChartItem> WorkforceChartItems { get; } = [];

    public ObservableCollection<DashboardProgressItem> PerformanceItems { get; } = [];

    public async Task LoadAsync()
    {
        if (_isLoaded || IsLoading)
        {
            return;
        }

        if (!_currentUser.IsAuthenticated)
        {
            ErrorMessage = "Chưa có tài khoản đăng nhập.";
            return;
        }

        IsLoading = true;
        ErrorMessage = string.Empty;

        try
        {
            await using QuanLyNhanSuContext context =
                App.CreateDbContext();

            var userInfo = await context.Employees
                .AsNoTracking()
                .Where(employee =>
                    employee.EmployeeId == _currentUser.EmployeeId)
                .Select(employee => new
                {
                    employee.EmployeeId,
                    employee.FullName,
                    employee.DepartmentId,
                    DepartmentName =
                        employee.DepartmentNavigation.DepartmentName,
                    PositionName = employee.Position.PositionName,
                    employee.HireDate,
                    employee.EmploymentStatus
                })
                .SingleOrDefaultAsync();

            if (userInfo is null)
            {
                throw new InvalidOperationException(
                    "Không tìm thấy hồ sơ nhân viên của tài khoản đang đăng nhập.");
            }

            GreetingText = $"Xin chào, {userInfo.FullName}";
            ClearDashboard();

            switch (_currentUser.RoleCode)
            {
                case "ADMIN":
                    await LoadAdministratorDashboardAsync(
                        context,
                        isHr: false);
                    break;

                case "HR":
                    await LoadAdministratorDashboardAsync(
                        context,
                        isHr: true);
                    break;

                case "MANAGER":
                    await LoadManagerDashboardAsync(
                        context,
                        userInfo.DepartmentId,
                        userInfo.DepartmentName);
                    break;

                case "EMPLOYEE":
                    await LoadEmployeeDashboardAsync(
                        context,
                        userInfo.EmployeeId,
                        userInfo.DepartmentName,
                        userInfo.PositionName,
                        userInfo.HireDate,
                        userInfo.EmploymentStatus);
                    break;

                default:
                    throw new InvalidOperationException(
                        $"Vai trò '{_currentUser.RoleCode}' không hợp lệ.");
            }

            _isLoaded = true;
        }
        catch (Exception exception)
        {
            ErrorMessage =
                $"Không thể tải dữ liệu tổng quan: {exception.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task LoadAdministratorDashboardAsync(
        QuanLyNhanSuContext context,
        bool isHr)
    {
        RoleDisplayName = isHr ? "NHÂN SỰ" : "QUẢN TRỊ VIÊN";
        RoleBrush = CreateBrush(isHr ? "#155EEF" : "#6938EF");
        ScopeText = "Phạm vi dữ liệu: Toàn bộ hệ thống";

        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        DateOnly nextThirtyDays = today.AddDays(30);

        int activeEmployeeCount = await context.Employees
            .AsNoTracking()
            .CountAsync(employee =>
                employee.EmploymentStatus != "RESIGNED");

        int activeDepartmentCount = await context.Departments
            .AsNoTracking()
            .CountAsync(department => department.IsActive);

        int pendingLeaveCount = await context.Leaverequests
            .AsNoTracking()
            .CountAsync(request =>
                request.LeaveRequestStatus == "PENDING");

        DateOnly? latestSalaryPeriod = await context.Salaries
            .AsNoTracking()
            .Where(salary => salary.SalaryStatus != "CANCELLED")
            .Select(salary => (DateOnly?)salary.SalaryPeriod)
            .MaxAsync();

        decimal? latestNetSalary = null;

        if (latestSalaryPeriod.HasValue)
        {
            latestNetSalary = await context.Salaries
                .AsNoTracking()
                .Where(salary =>
                    salary.SalaryPeriod == latestSalaryPeriod.Value
                    && salary.SalaryStatus != "CANCELLED")
                .SumAsync(salary => salary.NetSalary);
        }

        KpiCards.Add(CreateKpi(
            "Tổng nhân viên",
            activeEmployeeCount.ToString("N0"),
            "Chưa nghỉ việc",
            "\uE716",
            "#155EEF"));

        KpiCards.Add(CreateKpi(
            "Phòng ban hoạt động",
            activeDepartmentCount.ToString("N0"),
            "Trạng thái hoạt động",
            "\uE80F",
            "#12B76A"));

        KpiCards.Add(CreateKpi(
            "Đơn nghỉ chờ duyệt",
            pendingLeaveCount.ToString("N0"),
            "Trạng thái PENDING",
            "\uE8D7",
            "#F79009"));

        KpiCards.Add(CreateKpi(
            "Tổng lương kỳ gần nhất",
            FormatMoney(latestNetSalary),
            latestSalaryPeriod.HasValue
                ? $"Kỳ {latestSalaryPeriod.Value:MM/yyyy}"
                : "Chưa có kỳ lương",
            "\uE8C7",
            "#6938EF"));

        await LoadTodayPersonnelAsync(
            context,
            today,
            departmentId: null,
            activeEmployeeCount);

        await LoadWorkforceStatusChartAsync(
            context,
            departmentId: null);

        await LoadAdminNoticesAsync(
            context,
            today,
            nextThirtyDays);

        await LoadAdminPerformanceAsync(
            context,
            today,
            activeEmployeeCount);

        await LoadProcessingRateAsync(
            context,
            departmentId: null,
            employeeId: null);
    }

    private async Task LoadManagerDashboardAsync(
        QuanLyNhanSuContext context,
        long departmentId,
        string departmentName)
    {
        RoleDisplayName = "QUẢN LÝ";
        RoleBrush = CreateBrush("#12B76A");
        ScopeText = $"Phạm vi dữ liệu: {departmentName}";

        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        DateOnly nextThirtyDays = today.AddDays(30);

        int employeeCount = await context.Employees
            .AsNoTracking()
            .CountAsync(employee =>
                employee.DepartmentId == departmentId
                && employee.EmploymentStatus != "RESIGNED");

        int pendingLeaveCount = await context.Leaverequests
            .AsNoTracking()
            .CountAsync(request =>
                request.Employee.DepartmentId == departmentId
                && request.LeaveRequestStatus == "PENDING");

        int activeContractCount = await context.Contracts
            .AsNoTracking()
            .CountAsync(contract =>
                contract.Employee.DepartmentId == departmentId
                && contract.ContractStatus == "ACTIVE");

        DateOnly? latestSalaryPeriod = await context.Salaries
            .AsNoTracking()
            .Where(salary =>
                salary.Employee.DepartmentId == departmentId
                && salary.SalaryStatus != "CANCELLED")
            .Select(salary => (DateOnly?)salary.SalaryPeriod)
            .MaxAsync();

        decimal? departmentNetSalary = null;

        if (latestSalaryPeriod.HasValue)
        {
            departmentNetSalary = await context.Salaries
                .AsNoTracking()
                .Where(salary =>
                    salary.Employee.DepartmentId == departmentId
                    && salary.SalaryPeriod == latestSalaryPeriod.Value
                    && salary.SalaryStatus != "CANCELLED")
                .SumAsync(salary => salary.NetSalary);
        }

        KpiCards.Add(CreateKpi(
            "Nhân viên phòng",
            employeeCount.ToString("N0"),
            departmentName,
            "\uE716",
            "#155EEF"));

        KpiCards.Add(CreateKpi(
            "Hợp đồng hiệu lực",
            activeContractCount.ToString("N0"),
            "Thuộc phòng ban",
            "\uE8A5",
            "#12B76A"));

        KpiCards.Add(CreateKpi(
            "Đơn nghỉ chờ duyệt",
            pendingLeaveCount.ToString("N0"),
            "Của nhân viên trong phòng",
            "\uE8D7",
            "#F79009"));

        KpiCards.Add(CreateKpi(
            "Lương phòng gần nhất",
            FormatMoney(departmentNetSalary),
            latestSalaryPeriod.HasValue
                ? $"Kỳ {latestSalaryPeriod.Value:MM/yyyy}"
                : "Chưa có kỳ lương",
            "\uE8C7",
            "#6938EF"));

        await LoadTodayPersonnelAsync(
            context,
            today,
            departmentId,
            employeeCount);

        await LoadWorkforceStatusChartAsync(
            context,
            departmentId);

        await LoadDepartmentNoticesAsync(
            context,
            departmentId,
            today,
            nextThirtyDays);

        await LoadDepartmentPerformanceAsync(
            context,
            departmentId,
            today,
            employeeCount);

        await LoadProcessingRateAsync(
            context,
            departmentId,
            employeeId: null);
    }

    private async Task LoadEmployeeDashboardAsync(
        QuanLyNhanSuContext context,
        long employeeId,
        string departmentName,
        string positionName,
        DateOnly hireDate,
        string employmentStatus)
    {
        RoleDisplayName = "NHÂN VIÊN";
        RoleBrush = CreateBrush("#475467");
        ScopeText = "Phạm vi dữ liệu: Thông tin cá nhân";

        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        DateOnly monthStart = new(today.Year, today.Month, 1);
        DateOnly nextMonthStart = monthStart.AddMonths(1);

        var attendanceToday = await context.Attendances
            .AsNoTracking()
            .Where(attendance =>
                attendance.EmployeeId == employeeId
                && attendance.WorkDate == today)
            .Select(attendance => new
            {
                attendance.AttendanceStatus,
                attendance.CheckInAt,
                attendance.CheckOutAt
            })
            .SingleOrDefaultAsync();

        int pendingLeaveCount = await context.Leaverequests
            .AsNoTracking()
            .CountAsync(request =>
                request.EmployeeId == employeeId
                && request.LeaveRequestStatus == "PENDING");

        var activeContract = await context.Contracts
            .AsNoTracking()
            .Where(contract =>
                contract.EmployeeId == employeeId
                && contract.ContractStatus == "ACTIVE")
            .OrderByDescending(contract => contract.StartDate)
            .Select(contract => new
            {
                contract.ContractCode,
                contract.ContractType
            })
            .FirstOrDefaultAsync();

        var latestSalary = await context.Salaries
            .AsNoTracking()
            .Where(salary =>
                salary.EmployeeId == employeeId
                && salary.SalaryStatus != "CANCELLED")
            .OrderByDescending(salary => salary.SalaryPeriod)
            .Select(salary => new
            {
                salary.SalaryPeriod,
                salary.NetSalary,
                salary.SalaryStatus
            })
            .FirstOrDefaultAsync();

        KpiCards.Add(CreateKpi(
            "Chấm công hôm nay",
            attendanceToday is null
                ? "Chưa ghi nhận"
                : TranslateAttendanceStatus(attendanceToday.AttendanceStatus),
            today.ToString("dd/MM/yyyy"),
            "\uE823",
            "#155EEF"));

        KpiCards.Add(CreateKpi(
            "Đơn nghỉ chờ xử lý",
            pendingLeaveCount.ToString("N0"),
            "Trạng thái PENDING",
            "\uE8D7",
            "#F79009"));

        KpiCards.Add(CreateKpi(
            "Hợp đồng hiện tại",
            activeContract?.ContractCode ?? "Chưa có",
            activeContract is null
                ? "Không có hợp đồng ACTIVE"
                : TranslateContractType(activeContract.ContractType),
            "\uE8A5",
            "#12B76A"));

        KpiCards.Add(CreateKpi(
            "Lương gần nhất",
            FormatMoney(latestSalary?.NetSalary),
            latestSalary is null
                ? "Chưa có kỳ lương"
                : $"Kỳ {latestSalary.SalaryPeriod:MM/yyyy}",
            "\uE8C7",
            "#6938EF"));

        PrimaryItems.Add(CreateListItem(
            "Phòng ban",
            departmentName,
            departmentName,
            "\uE80F",
            "#155EEF"));

        PrimaryItems.Add(CreateListItem(
            "Chức vụ",
            positionName,
            positionName,
            "\uE77B",
            "#6938EF"));

        PrimaryItems.Add(CreateListItem(
            "Ngày vào làm",
            hireDate.ToString("dd/MM/yyyy"),
            hireDate.ToString("dd/MM/yyyy"),
            "\uE787",
            "#12B76A"));

        PrimaryItems.Add(CreateListItem(
            "Trạng thái",
            TranslateEmploymentStatus(employmentStatus),
            TranslateEmploymentStatus(employmentStatus),
            "\uE73E",
            "#F79009"));

        int presentDays = await context.Attendances
            .AsNoTracking()
            .CountAsync(attendance =>
                attendance.EmployeeId == employeeId
                && attendance.WorkDate >= monthStart
                && attendance.WorkDate < nextMonthStart
                && (attendance.AttendanceStatus == "PRESENT"
                    || attendance.AttendanceStatus == "REMOTE"));

        int lateDays = await context.Attendances
            .AsNoTracking()
            .CountAsync(attendance =>
                attendance.EmployeeId == employeeId
                && attendance.WorkDate >= monthStart
                && attendance.WorkDate < nextMonthStart
                && attendance.AttendanceStatus == "LATE");

        int leaveDays = await context.Attendances
            .AsNoTracking()
            .CountAsync(attendance =>
                attendance.EmployeeId == employeeId
                && attendance.WorkDate >= monthStart
                && attendance.WorkDate < nextMonthStart
                && attendance.AttendanceStatus == "LEAVE");

        int absentDays = await context.Attendances
            .AsNoTracking()
            .CountAsync(attendance =>
                attendance.EmployeeId == employeeId
                && attendance.WorkDate >= monthStart
                && attendance.WorkDate < nextMonthStart
                && attendance.AttendanceStatus == "ABSENT");

        AddChartItems(
            ("Có mặt", presentDays, "#155EEF"),
            ("Đi muộn", lateDays, "#F79009"),
            ("Nghỉ phép", leaveDays, "#12B76A"),
            ("Vắng mặt", absentDays, "#D92D20"));

        var recentLeaves = await context.Leaverequests
            .AsNoTracking()
            .Where(request => request.EmployeeId == employeeId)
            .OrderByDescending(request => request.CreatedAt)
            .Take(4)
            .Select(request => new
            {
                request.LeaveType,
                request.StartDate,
                request.EndDate,
                request.LeaveRequestStatus
            })
            .ToListAsync();

        foreach (var request in recentLeaves)
        {
            SecondaryItems.Add(CreateNotice(
                TranslateLeaveType(request.LeaveType),
                $"{request.StartDate:dd/MM/yyyy} - {request.EndDate:dd/MM/yyyy}",
                TranslateLeaveStatus(request.LeaveRequestStatus),
                GetStatusColor(request.LeaveRequestStatus)));
        }

        if (latestSalary is not null)
        {
            SecondaryItems.Add(CreateNotice(
                $"Phiếu lương {latestSalary.SalaryPeriod:MM/yyyy}",
                $"Thực nhận: {FormatMoney(latestSalary.NetSalary)}",
                TranslateSalaryStatus(latestSalary.SalaryStatus),
                GetStatusColor(latestSalary.SalaryStatus)));
        }

        AddProgressItem(
            "Ngày có mặt trong tháng",
            presentDays,
            Math.Max(1, DateTime.DaysInMonth(today.Year, today.Month)),
            "#155EEF");

        AddProgressItem(
            "Ngày đi muộn trong tháng",
            lateDays,
            Math.Max(1, presentDays + lateDays),
            "#F79009");

        await LoadProcessingRateAsync(
            context,
            departmentId: null,
            employeeId);
    }

    private async Task LoadTodayPersonnelAsync(
        QuanLyNhanSuContext context,
        DateOnly today,
        long? departmentId,
        int employeeCount)
    {
        IQueryable<Attendance> query = context.Attendances
            .AsNoTracking()
            .Where(attendance => attendance.WorkDate == today);

        if (departmentId.HasValue)
        {
            query = query.Where(attendance =>
                attendance.Employee.DepartmentId == departmentId.Value);
        }

        int presentCount = await query.CountAsync(attendance =>
            attendance.AttendanceStatus == "PRESENT"
            || attendance.AttendanceStatus == "REMOTE");

        int lateCount = await query.CountAsync(attendance =>
            attendance.AttendanceStatus == "LATE");

        int leaveOrAbsentCount = await query.CountAsync(attendance =>
            attendance.AttendanceStatus == "LEAVE"
            || attendance.AttendanceStatus == "ABSENT");

        PrimaryItems.Add(CreateListItem(
            "Tổng nhân sự",
            "Chưa nghỉ việc",
            employeeCount.ToString("N0"),
            "\uE716",
            "#155EEF"));

        PrimaryItems.Add(CreateListItem(
            "Có mặt đúng giờ",
            "PRESENT hoặc REMOTE",
            presentCount.ToString("N0"),
            "\uE73E",
            "#12B76A"));

        PrimaryItems.Add(CreateListItem(
            "Đi muộn",
            "Trạng thái LATE",
            lateCount.ToString("N0"),
            "\uE121",
            "#F79009"));

        PrimaryItems.Add(CreateListItem(
            "Nghỉ hoặc vắng",
            "LEAVE hoặc ABSENT",
            leaveOrAbsentCount.ToString("N0"),
            "\uE8D7",
            "#D92D20"));
    }

    private async Task LoadWorkforceStatusChartAsync(
        QuanLyNhanSuContext context,
        long? departmentId)
    {
        IQueryable<Employee> query = context.Employees.AsNoTracking();

        if (departmentId.HasValue)
        {
            query = query.Where(employee =>
                employee.DepartmentId == departmentId.Value);
        }

        int working = await query.CountAsync(employee =>
            employee.EmploymentStatus == "WORKING");

        int probation = await query.CountAsync(employee =>
            employee.EmploymentStatus == "PROBATION");

        int onLeave = await query.CountAsync(employee =>
            employee.EmploymentStatus == "ON_LEAVE");

        int resigned = await query.CountAsync(employee =>
            employee.EmploymentStatus == "RESIGNED");

        AddChartItems(
            ("Đang làm việc", working, "#155EEF"),
            ("Thử việc", probation, "#F79009"),
            ("Đang nghỉ", onLeave, "#12B76A"),
            ("Đã nghỉ việc", resigned, "#D92D20"));
    }

    private async Task LoadAdminNoticesAsync(
        QuanLyNhanSuContext context,
        DateOnly today,
        DateOnly nextThirtyDays)
    {
        var pendingLeaves = await context.Leaverequests
            .AsNoTracking()
            .Where(request =>
                request.LeaveRequestStatus == "PENDING")
            .OrderByDescending(request => request.CreatedAt)
            .Take(3)
            .Select(request => new
            {
                request.Employee.FullName,
                request.LeaveType,
                request.StartDate,
                request.EndDate
            })
            .ToListAsync();

        foreach (var request in pendingLeaves)
        {
            SecondaryItems.Add(CreateNotice(
                request.FullName,
                $"{TranslateLeaveType(request.LeaveType)}: " +
                $"{request.StartDate:dd/MM/yyyy} - {request.EndDate:dd/MM/yyyy}",
                "Đơn nghỉ mới",
                "#F79009"));
        }

        var expiringContracts = await context.Contracts
            .AsNoTracking()
            .Where(contract =>
                contract.ContractStatus == "ACTIVE"
                && contract.EndDate.HasValue
                && contract.EndDate.Value >= today
                && contract.EndDate.Value <= nextThirtyDays)
            .OrderBy(contract => contract.EndDate)
            .Take(2)
            .Select(contract => new
            {
                contract.Employee.FullName,
                contract.ContractCode,
                contract.EndDate
            })
            .ToListAsync();

        foreach (var contract in expiringContracts)
        {
            SecondaryItems.Add(CreateNotice(
                contract.FullName,
                $"{contract.ContractCode} hết hạn " +
                $"{contract.EndDate:dd/MM/yyyy}",
                "Sắp hết hạn",
                "#D92D20"));
        }

        int draftSalaryCount = await context.Salaries
            .AsNoTracking()
            .CountAsync(salary => salary.SalaryStatus == "DRAFT");

        if (draftSalaryCount > 0)
        {
            SecondaryItems.Add(CreateNotice(
                "Bảng lương đang nháp",
                $"Có {draftSalaryCount:N0} bảng lương chưa được duyệt.",
                "Bảng lương",
                "#155EEF"));
        }

        AddEmptyNoticeWhenNeeded();
    }

    private async Task LoadDepartmentNoticesAsync(
        QuanLyNhanSuContext context,
        long departmentId,
        DateOnly today,
        DateOnly nextThirtyDays)
    {
        var pendingLeaves = await context.Leaverequests
            .AsNoTracking()
            .Where(request =>
                request.Employee.DepartmentId == departmentId
                && request.LeaveRequestStatus == "PENDING")
            .OrderByDescending(request => request.CreatedAt)
            .Take(4)
            .Select(request => new
            {
                request.Employee.FullName,
                request.LeaveType,
                request.StartDate,
                request.EndDate
            })
            .ToListAsync();

        foreach (var request in pendingLeaves)
        {
            SecondaryItems.Add(CreateNotice(
                request.FullName,
                $"{TranslateLeaveType(request.LeaveType)}: " +
                $"{request.StartDate:dd/MM/yyyy} - {request.EndDate:dd/MM/yyyy}",
                "Chờ duyệt",
                "#F79009"));
        }

        int expiringContractCount = await context.Contracts
            .AsNoTracking()
            .CountAsync(contract =>
                contract.Employee.DepartmentId == departmentId
                && contract.ContractStatus == "ACTIVE"
                && contract.EndDate.HasValue
                && contract.EndDate.Value >= today
                && contract.EndDate.Value <= nextThirtyDays);

        if (expiringContractCount > 0)
        {
            SecondaryItems.Add(CreateNotice(
                "Hợp đồng sắp hết hạn",
                $"Có {expiringContractCount:N0} hợp đồng trong 30 ngày tới.",
                "Hợp đồng",
                "#D92D20"));
        }

        AddEmptyNoticeWhenNeeded();
    }

    private async Task LoadAdminPerformanceAsync(
        QuanLyNhanSuContext context,
        DateOnly today,
        int activeEmployeeCount)
    {
        int totalAccountCount = await context.Accounts
            .AsNoTracking()
            .CountAsync();

        int activeAccountCount = await context.Accounts
            .AsNoTracking()
            .CountAsync(account => account.IsActive);

        int employeesWithActiveContract = await context.Contracts
            .AsNoTracking()
            .Where(contract => contract.ContractStatus == "ACTIVE")
            .Select(contract => contract.EmployeeId)
            .Distinct()
            .CountAsync();

        int attendanceRecorded = await context.Attendances
            .AsNoTracking()
            .Where(attendance => attendance.WorkDate == today)
            .Select(attendance => attendance.EmployeeId)
            .Distinct()
            .CountAsync();

        int completePayrollProfile = await context.Employees
            .AsNoTracking()
            .CountAsync(employee =>
                employee.EmploymentStatus != "RESIGNED"
                && employee.BankAccountNumber != null
                && employee.BankAccountNumber != ""
                && employee.BankName != null
                && employee.BankName != ""
                && employee.TaxCode != null
                && employee.TaxCode != "");

        AddProgressItem(
            "Tài khoản đang hoạt động",
            activeAccountCount,
            totalAccountCount,
            "#155EEF");

        AddProgressItem(
            "Nhân viên có hợp đồng hiệu lực",
            employeesWithActiveContract,
            activeEmployeeCount,
            "#12B76A");

        AddProgressItem(
            "Đã ghi nhận chấm công hôm nay",
            attendanceRecorded,
            activeEmployeeCount,
            "#6938EF");

        AddProgressItem(
            "Hồ sơ đủ thông tin thanh toán",
            completePayrollProfile,
            activeEmployeeCount,
            "#F79009");
    }

    private async Task LoadDepartmentPerformanceAsync(
        QuanLyNhanSuContext context,
        long departmentId,
        DateOnly today,
        int employeeCount)
    {
        int employeesWithActiveContract = await context.Contracts
            .AsNoTracking()
            .Where(contract =>
                contract.Employee.DepartmentId == departmentId
                && contract.ContractStatus == "ACTIVE")
            .Select(contract => contract.EmployeeId)
            .Distinct()
            .CountAsync();

        int attendanceRecorded = await context.Attendances
            .AsNoTracking()
            .Where(attendance =>
                attendance.Employee.DepartmentId == departmentId
                && attendance.WorkDate == today)
            .Select(attendance => attendance.EmployeeId)
            .Distinct()
            .CountAsync();

        int completePayrollProfile = await context.Employees
            .AsNoTracking()
            .CountAsync(employee =>
                employee.DepartmentId == departmentId
                && employee.EmploymentStatus != "RESIGNED"
                && employee.BankAccountNumber != null
                && employee.BankAccountNumber != ""
                && employee.BankName != null
                && employee.BankName != ""
                && employee.TaxCode != null
                && employee.TaxCode != "");

        int approvedLeaveCount = await context.Leaverequests
            .AsNoTracking()
            .CountAsync(request =>
                request.Employee.DepartmentId == departmentId
                && request.LeaveRequestStatus == "APPROVED");

        int totalLeaveCount = await context.Leaverequests
            .AsNoTracking()
            .CountAsync(request =>
                request.Employee.DepartmentId == departmentId);

        AddProgressItem(
            "Nhân viên có hợp đồng hiệu lực",
            employeesWithActiveContract,
            employeeCount,
            "#12B76A");

        AddProgressItem(
            "Đã ghi nhận chấm công hôm nay",
            attendanceRecorded,
            employeeCount,
            "#155EEF");

        AddProgressItem(
            "Hồ sơ đủ thông tin thanh toán",
            completePayrollProfile,
            employeeCount,
            "#6938EF");

        AddProgressItem(
            "Đơn nghỉ đã được duyệt",
            approvedLeaveCount,
            totalLeaveCount,
            "#F79009");
    }

    private async Task LoadProcessingRateAsync(
        QuanLyNhanSuContext context,
        long? departmentId,
        long? employeeId)
    {
        IQueryable<Leaverequest> leaveQuery =
            context.Leaverequests.AsNoTracking();

        IQueryable<Salary> salaryQuery =
            context.Salaries.AsNoTracking();

        IQueryable<Rewarddiscipline> rewardQuery =
            context.Rewarddisciplines.AsNoTracking();

        if (departmentId.HasValue)
        {
            leaveQuery = leaveQuery.Where(request =>
                request.Employee.DepartmentId == departmentId.Value);

            salaryQuery = salaryQuery.Where(salary =>
                salary.Employee.DepartmentId == departmentId.Value);

            rewardQuery = rewardQuery.Where(record =>
                record.Employee.DepartmentId == departmentId.Value);
        }

        if (employeeId.HasValue)
        {
            leaveQuery = leaveQuery.Where(request =>
                request.EmployeeId == employeeId.Value);

            salaryQuery = salaryQuery.Where(salary =>
                salary.EmployeeId == employeeId.Value);

            rewardQuery = rewardQuery.Where(record =>
                record.EmployeeId == employeeId.Value);
        }

        int leaveTotal = await leaveQuery.CountAsync();
        int leaveProcessed = await leaveQuery.CountAsync(request =>
            request.LeaveRequestStatus != "PENDING");

        int salaryTotal = await salaryQuery.CountAsync();
        int salaryProcessed = await salaryQuery.CountAsync(salary =>
            salary.SalaryStatus != "DRAFT");

        int rewardTotal = await rewardQuery.CountAsync();
        int rewardProcessed = await rewardQuery.CountAsync(record =>
            record.RewardDisciplineStatus != "DRAFT");

        TotalOperations = leaveTotal + salaryTotal + rewardTotal;
        ProcessedOperations =
            leaveProcessed + salaryProcessed + rewardProcessed;
        PendingOperations = TotalOperations - ProcessedOperations;
        ProcessingRatePercent = CalculatePercentage(
            ProcessedOperations,
            TotalOperations);
    }

    private void AddProgressItem(
        string title,
        int completed,
        int total,
        string color)
    {
        PerformanceItems.Add(new DashboardProgressItem
        {
            Title = title,
            Percentage = CalculatePercentage(completed, total),
            ValueText = total <= 0
                ? "0/0"
                : $"{completed:N0}/{total:N0}",
            AccentBrush = CreateBrush(color)
        });
    }

    private void AddChartItems(
        params (string Title, int Value, string Color)[] items)
    {
        int maxValue = Math.Max(1, items.Max(item => item.Value));

        foreach (var item in items)
        {
            double height = item.Value <= 0
                ? 8
                : Math.Max(18, item.Value * 112d / maxValue);

            WorkforceChartItems.Add(new DashboardChartItem
            {
                Title = item.Title,
                Value = item.Value.ToString("N0"),
                BarHeight = height,
                AccentBrush = CreateBrush(item.Color)
            });
        }
    }

    private void AddEmptyNoticeWhenNeeded()
    {
        if (SecondaryItems.Count == 0)
        {
            SecondaryItems.Add(CreateNotice(
                "Không có yêu cầu chờ xử lý",
                "Các nghiệp vụ hiện tại đã được xử lý hoặc chưa phát sinh.",
                "Hoàn tất",
                "#12B76A"));
        }
    }

    private void ClearDashboard()
    {
        KpiCards.Clear();
        PrimaryItems.Clear();
        SecondaryItems.Clear();
        WorkforceChartItems.Clear();
        PerformanceItems.Clear();

        ProcessingRatePercent = 0;
        ProcessedOperations = 0;
        PendingOperations = 0;
        TotalOperations = 0;
    }

    private static int CalculatePercentage(int value, int total)
    {
        if (total <= 0)
        {
            return 0;
        }

        return (int)Math.Round(value * 100d / total);
    }

    private static string FormatMoney(decimal? amount)
    {
        return amount.HasValue
            ? $"{amount.Value:N0} đ"
            : "Chưa có dữ liệu";
    }

    private static string TranslateAttendanceStatus(string status)
    {
        return status switch
        {
            "PRESENT" => "Có mặt",
            "LATE" => "Đi muộn",
            "REMOTE" => "Làm từ xa",
            "LEAVE" => "Nghỉ phép",
            "ABSENT" => "Vắng mặt",
            _ => status
        };
    }

    private static string TranslateEmploymentStatus(string status)
    {
        return status switch
        {
            "PROBATION" => "Thử việc",
            "WORKING" => "Đang làm việc",
            "ON_LEAVE" => "Đang nghỉ phép",
            "RESIGNED" => "Đã nghỉ việc",
            _ => status
        };
    }

    private static string TranslateLeaveType(string type)
    {
        return type switch
        {
            "ANNUAL" => "Nghỉ phép năm",
            "SICK" => "Nghỉ ốm",
            "PERSONAL" => "Nghỉ việc riêng",
            "UNPAID" => "Nghỉ không lương",
            _ => type
        };
    }

    private static string TranslateLeaveStatus(string status)
    {
        return status switch
        {
            "PENDING" => "Chờ duyệt",
            "APPROVED" => "Đã duyệt",
            "REJECTED" => "Từ chối",
            "CANCELLED" => "Đã hủy",
            _ => status
        };
    }

    private static string TranslateSalaryStatus(string status)
    {
        return status switch
        {
            "DRAFT" => "Bản nháp",
            "APPROVED" => "Đã duyệt",
            "PAID" => "Đã thanh toán",
            "CANCELLED" => "Đã hủy",
            _ => status
        };
    }

    private static string TranslateContractType(string type)
    {
        return type switch
        {
            "PROBATION" => "Hợp đồng thử việc",
            "FIXED_TERM" => "Hợp đồng có thời hạn",
            "INDEFINITE" => "Hợp đồng không thời hạn",
            _ => type
        };
    }

    private static string GetStatusColor(string status)
    {
        return status switch
        {
            "APPROVED" or "PAID" or "ACTIVE" => "#12B76A",
            "PENDING" or "DRAFT" => "#F79009",
            "REJECTED" or "CANCELLED" => "#D92D20",
            _ => "#155EEF"
        };
    }

    private static DashboardKpiItem CreateKpi(
        string title,
        string value,
        string subtitle,
        string glyph,
        string color)
    {
        return new DashboardKpiItem
        {
            Title = title,
            Value = value,
            Subtitle = subtitle,
            Glyph = glyph,
            AccentBrush = CreateBrush(color),
            BackgroundBrush = CreateBrushWithOpacity(color, 0.10)
        };
    }

    private static DashboardListItem CreateListItem(
        string title,
        string description,
        string value,
        string glyph,
        string color)
    {
        return new DashboardListItem
        {
            Title = title,
            Description = description,
            Value = value,
            Glyph = glyph,
            AccentBrush = CreateBrush(color),
            BackgroundBrush = CreateBrushWithOpacity(color, 0.08)
        };
    }

    private static DashboardNoticeItem CreateNotice(
        string title,
        string description,
        string badgeText,
        string color)
    {
        return new DashboardNoticeItem
        {
            Title = title,
            Description = description,
            BadgeText = badgeText,
            AccentBrush = CreateBrush(color),
            BadgeBackground = CreateBrushWithOpacity(color, 0.12)
        };
    }

    private static Brush CreateBrush(string color)
    {
        return new BrushConverter().ConvertFromString(color) as Brush
            ?? Brushes.SteelBlue;
    }

    private static Brush CreateBrushWithOpacity(
        string color,
        double opacity)
    {
        Brush brush = CreateBrush(color).Clone();
        brush.Opacity = opacity;
        return brush;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private bool SetProperty<T>(
        ref T field,
        T value,
        [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    private void OnPropertyChanged(
        [CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(
            this,
            new PropertyChangedEventArgs(propertyName));
    }
}

public sealed class DashboardKpiItem
{
    public string Title { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string Subtitle { get; set; } = string.Empty;
    public string Glyph { get; set; } = string.Empty;
    public Brush AccentBrush { get; set; } = Brushes.SteelBlue;
    public Brush BackgroundBrush { get; set; } = Brushes.Transparent;
}

public sealed class DashboardListItem
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string Glyph { get; set; } = string.Empty;
    public Brush AccentBrush { get; set; } = Brushes.SteelBlue;
    public Brush BackgroundBrush { get; set; } = Brushes.Transparent;
}

public sealed class DashboardNoticeItem
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string BadgeText { get; set; } = string.Empty;
    public Brush AccentBrush { get; set; } = Brushes.SteelBlue;
    public Brush BadgeBackground { get; set; } = Brushes.Transparent;
}

public sealed class DashboardChartItem
{
    public string Title { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public double BarHeight { get; set; }
    public Brush AccentBrush { get; set; } = Brushes.SteelBlue;
}

public sealed class DashboardProgressItem
{
    public string Title { get; set; } = string.Empty;
    public string ValueText { get; set; } = string.Empty;
    public int Percentage { get; set; }
    public Brush AccentBrush { get; set; } = Brushes.SteelBlue;
}