using Microsoft.EntityFrameworkCore;
using PM_QuanLyNhanSu.Commands;
using PM_QuanLyNhanSu.Models;
using PM_QuanLyNhanSu.Services;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace PM_QuanLyNhanSu.ViewModels;

public sealed class AttendanceViewModel : INotifyPropertyChanged
{
    private readonly string _roleCode;
    private readonly long _currentEmployeeId;

    private AttendanceRowItem? _selectedAttendance;
    private AttendanceEmployeeOption? _selectedEmployee;
    private AttendanceStatusOption? _selectedFormStatus;
    private AttendanceStatusFilter? _selectedStatusFilter;
    private AttendanceDepartmentFilter? _selectedDepartmentFilter;

    private long _editingAttendanceId;

    private string _searchText = string.Empty;
    private DateTime? _fromDate;
    private DateTime? _toDate;
    private DateTime? _selectedSummaryMonth;

    private DateTime? _workDate;
    private string _checkInText = string.Empty;
    private string _checkOutText = string.Empty;
    private string _workingMinutesText = "0";
    private string _lateMinutesText = "0";
    private string _earlyLeaveMinutesText = "0";
    private string _overtimeMinutesText = "0";
    private string _note = string.Empty;

    private int _recordCount;
    private int _presentCount;
    private int _lateCount;
    private int _leaveOrAbsentCount;
    private int _overtimeTotalMinutes;

    private bool _isBusy;

    private AttendanceRowItem? _todayRecord;

    private string _errorMessage = string.Empty;
    private string _successMessage = string.Empty;

    public AttendanceViewModel()
    {
        if (!App.CurrentUser.IsAuthenticated)
        {
            throw new InvalidOperationException(
                "Chưa có tài khoản đăng nhập.");
        }

        _roleCode = App.CurrentUser.RoleCode
            .Trim()
            .ToUpperInvariant();

        _currentEmployeeId =
            App.CurrentUser.EmployeeId;

        DateTime today = DateTime.Today;

        _fromDate = new DateTime(
            today.Year,
            today.Month,
            1);

        _toDate = _fromDate.Value
            .AddMonths(1)
            .AddDays(-1);

        _selectedSummaryMonth = _fromDate;

        FormStatuses =
        [
            new AttendanceStatusOption(
                "PRESENT",
                "Có mặt"),

            new AttendanceStatusOption(
                "LATE",
                "Đi muộn"),

            new AttendanceStatusOption(
                "REMOTE",
                "Làm việc từ xa"),

            new AttendanceStatusOption(
                "ABSENT",
                "Vắng mặt"),

            new AttendanceStatusOption(
                "LEAVE",
                "Nghỉ phép"),

            new AttendanceStatusOption(
                "HOLIDAY",
                "Nghỉ lễ")
        ];

        StatusFilters =
        [
            new AttendanceStatusFilter(
                "Tất cả trạng thái",
                null),

            .. FormStatuses.Select(status =>
                new AttendanceStatusFilter(
                    status.DisplayName,
                    status.Code))
        ];

        _selectedStatusFilter =
            StatusFilters[0];

        SearchCommand =
            new RelayCommand(
                async _ => await LoadAttendanceAsync());

        ClearSearchCommand =
            new RelayCommand(
                async _ => await ClearSearchAsync());

        NewCommand =
            new RelayCommand(
                _ => StartNewAttendance());

        SaveCommand =
            new RelayCommand(
                async _ => await SaveAttendanceAsync());

        CancelEditCommand =
            new RelayCommand(
                _ => CancelEdit());

        RecalculateCommand =
            new RelayCommand(
                _ => RecalculateMetrics());

        LoadMonthlySummaryCommand =
            new RelayCommand(
                async _ => await LoadMonthlySummaryAsync());

        CheckInCommand =
            new RelayCommand(
                async _ => await CheckInAsync());

        CheckOutCommand =
            new RelayCommand(
                async _ => await CheckOutAsync());
    }

    public ObservableCollection<AttendanceRowItem> Attendances { get; } = [];

    public ObservableCollection<AttendanceMonthlySummaryItem> MonthlySummaries { get; } = [];

    public ObservableCollection<AttendanceEmployeeOption> EmployeeOptions { get; } = [];

    public ObservableCollection<AttendanceDepartmentFilter> DepartmentFilters { get; } = [];

    public IReadOnlyList<AttendanceStatusOption> FormStatuses { get; }

    public IReadOnlyList<AttendanceStatusFilter> StatusFilters { get; }

    public ICommand SearchCommand { get; }

    public ICommand ClearSearchCommand { get; }

    public ICommand NewCommand { get; }

    public ICommand SaveCommand { get; }

    public ICommand CancelEditCommand { get; }

    public ICommand RecalculateCommand { get; }

    public ICommand LoadMonthlySummaryCommand { get; }

    public ICommand CheckInCommand { get; }

    public ICommand CheckOutCommand { get; }

    public bool CanView =>
        _roleCode is
            "ADMIN"
            or "HR"
            or "MANAGER"
            or "EMPLOYEE";

    public bool CanManage =>
        _roleCode is "ADMIN" or "HR";

    public bool CanSelfCheckInOut =>
        _roleCode == "EMPLOYEE";

    public bool ShowReadOnlyNotice =>
        CanView && !CanManage;

    public string PermissionText =>
        _roleCode switch
        {
            "ADMIN" =>
                "Quyền hiện tại: Toàn quyền quản lý chấm công.",

            "HR" =>
                "Quyền hiện tại: Quản lý và xem chấm công toàn hệ thống.",

            "MANAGER" =>
                "Quyền hiện tại: Xem chấm công của cấp dưới/phòng ban phụ trách.",

            "EMPLOYEE" =>
                "Quyền hiện tại: Check-in/out và xem chấm công cá nhân.",

            _ =>
                "Tài khoản không có quyền truy cập phân hệ chấm công."
        };

    public string ReadOnlyNoticeText =>
        _roleCode switch
        {
            "MANAGER" =>
                "Bạn chỉ được xem dữ liệu của cấp dưới hoặc phòng ban đang phụ trách.",

            "EMPLOYEE" =>
                "Bạn chỉ được xem dữ liệu cá nhân. Check-in/out chỉ áp dụng cho ngày hiện tại.",

            _ =>
                "Bạn chỉ có quyền xem dữ liệu chấm công."
        };

    public string SearchText
    {
        get => _searchText;
        set => SetProperty(
            ref _searchText,
            value);
    }

    public DateTime? FromDate
    {
        get => _fromDate;
        set => SetProperty(
            ref _fromDate,
            value);
    }

    public DateTime? ToDate
    {
        get => _toDate;
        set => SetProperty(
            ref _toDate,
            value);
    }

    public DateTime? SelectedSummaryMonth
    {
        get => _selectedSummaryMonth;
        set
        {
            if (SetProperty(
                    ref _selectedSummaryMonth,
                    value))
            {
                OnPropertyChanged(
                    nameof(SummaryMonthText));
            }
        }
    }

    public AttendanceDepartmentFilter? SelectedDepartmentFilter
    {
        get => _selectedDepartmentFilter;
        set => SetProperty(
            ref _selectedDepartmentFilter,
            value);
    }

    public AttendanceStatusFilter? SelectedStatusFilter
    {
        get => _selectedStatusFilter;
        set => SetProperty(
            ref _selectedStatusFilter,
            value);
    }

    public AttendanceRowItem? SelectedAttendance
    {
        get => _selectedAttendance;
        set
        {
            if (!SetProperty(
                    ref _selectedAttendance,
                    value))
            {
                return;
            }

            if (value is not null)
            {
                ApplySelectedAttendance(
                    value);
            }
        }
    }

    public AttendanceEmployeeOption? SelectedEmployee
    {
        get => _selectedEmployee;
        set => SetProperty(
            ref _selectedEmployee,
            value);
    }

    public AttendanceStatusOption? SelectedFormStatus
    {
        get => _selectedFormStatus;
        set
        {
            if (!SetProperty(
                    ref _selectedFormStatus,
                    value))
            {
                return;
            }

            if (value is not null
                && IsNonWorkingStatus(
                    value.Code))
            {
                CheckInText = string.Empty;
                CheckOutText = string.Empty;
                WorkingMinutesText = "0";
                LateMinutesText = "0";
                EarlyLeaveMinutesText = "0";
                OvertimeMinutesText = "0";
            }

            NotifyFormStateChanged();
        }
    }

    public DateTime? WorkDate
    {
        get => _workDate;
        set => SetProperty(
            ref _workDate,
            value);
    }

    public string CheckInText
    {
        get => _checkInText;
        set => SetProperty(
            ref _checkInText,
            value);
    }

    public string CheckOutText
    {
        get => _checkOutText;
        set => SetProperty(
            ref _checkOutText,
            value);
    }

    public string WorkingMinutesText
    {
        get => _workingMinutesText;
        private set => SetProperty(
            ref _workingMinutesText,
            value);
    }

    public string LateMinutesText
    {
        get => _lateMinutesText;
        private set => SetProperty(
            ref _lateMinutesText,
            value);
    }

    public string EarlyLeaveMinutesText
    {
        get => _earlyLeaveMinutesText;
        private set => SetProperty(
            ref _earlyLeaveMinutesText,
            value);
    }

    public string OvertimeMinutesText
    {
        get => _overtimeMinutesText;
        private set => SetProperty(
            ref _overtimeMinutesText,
            value);
    }

    public string Note
    {
        get => _note;
        set => SetProperty(
            ref _note,
            value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(
                    ref _isBusy,
                    value))
            {
                OnPropertyChanged(
                    nameof(LoadingText));

                NotifyFormStateChanged();
                NotifyTodayStateChanged();
            }
        }
    }

    public bool IsExistingAttendance =>
        _editingAttendanceId > 0;

    public bool CanEditForm =>
        CanManage && !IsBusy;

    public bool CanSelectEmployeeAndDate =>
        CanEditForm && !IsExistingAttendance;

    public bool CanEditTimeFields =>
        CanEditForm
        && SelectedFormStatus is not null
        && !IsNonWorkingStatus(
            SelectedFormStatus.Code);

    public string FormTitle =>
        IsExistingAttendance
            ? "Chi tiết chấm công"
            : "Thêm chấm công thủ công";

    public string FormDescription =>
        IsExistingAttendance
            ? $"{SelectedAttendance?.EmployeeDisplayName} · "
              + $"{SelectedAttendance?.WorkDate:dd/MM/yyyy}"
            : "ADMIN/HR có thể bổ sung bản ghi thiếu hoặc điều chỉnh dữ liệu trước khi duyệt lương.";

    public string SaveButtonText =>
        IsExistingAttendance
            ? "Lưu thay đổi"
            : "Thêm bản ghi";

    public string RecordCountText =>
        _recordCount.ToString("N0");

    public string PresentCountText =>
        _presentCount.ToString("N0");

    public string LateCountText =>
        _lateCount.ToString("N0");

    public string LeaveOrAbsentCountText =>
        _leaveOrAbsentCount.ToString("N0");

    public string OvertimeHoursText =>
        (_overtimeTotalMinutes / 60m)
            .ToString(
                "N1",
                CultureInfo.CurrentCulture);

    public string AttendanceCountText =>
        $"{Attendances.Count:N0} bản ghi";

    public string LoadingText =>
        IsBusy
            ? "Đang xử lý dữ liệu..."
            : $"Đang hiển thị {Attendances.Count:N0} bản ghi chấm công.";

    public string SummaryMonthText =>
        SelectedSummaryMonth.HasValue
            ? $"Tổng hợp tháng {SelectedSummaryMonth.Value:MM/yyyy}"
            : "Chưa chọn tháng";

    public string TodayDateText =>
        DateTime.Today.ToString(
            "dddd, dd/MM/yyyy",
            new CultureInfo("vi-VN"));

    public string TodayStatusText =>
        _todayRecord?.AttendanceStatusText
        ?? "Chưa chấm công";

    public string TodayCheckInText =>
        _todayRecord?.CheckInDisplay
        ?? "--:--";

    public string TodayCheckOutText =>
        _todayRecord?.CheckOutDisplay
        ?? "--:--";

    public string TodayWorkingTimeText =>
        _todayRecord is null
            ? "0 giờ 0 phút"
            : FormatMinutes(
                _todayRecord.WorkingMinutes);

    public bool CanCheckInToday =>
        CanSelfCheckInOut
        && !IsBusy
        && (
            _todayRecord is null
            || _todayRecord.CheckInAt is null
        )
        && (
            _todayRecord is null
            || !IsNonWorkingStatus(
                _todayRecord.AttendanceStatus)
        );

    public bool CanCheckOutToday =>
        CanSelfCheckInOut
        && !IsBusy
        && _todayRecord?.CheckInAt is not null
        && _todayRecord.CheckOutAt is null;

    public string ErrorMessage
    {
        get => _errorMessage;
        private set
        {
            if (SetProperty(
                    ref _errorMessage,
                    value))
            {
                OnPropertyChanged(
                    nameof(HasError));
            }
        }
    }

    public bool HasError =>
        !string.IsNullOrWhiteSpace(
            ErrorMessage);

    public string SuccessMessage
    {
        get => _successMessage;
        private set
        {
            if (SetProperty(
                    ref _successMessage,
                    value))
            {
                OnPropertyChanged(
                    nameof(HasSuccess));
            }
        }
    }

    public bool HasSuccess =>
        !string.IsNullOrWhiteSpace(
            SuccessMessage);

    public async Task LoadAsync()
    {
        if (!CanView)
        {
            ErrorMessage =
                "Tài khoản hiện tại không có quyền truy cập chấm công.";

            return;
        }

        await LoadLookupDataAsync();
        await LoadAttendanceAsync();
        await LoadMonthlySummaryAsync();
        await LoadTodayAttendanceAsync();
    }

    private async Task LoadLookupDataAsync()
    {
        await using QuanLyNhanSuContext context =
            App.CreateDbContext();

        IQueryable<Employee> scopedEmployees =
            ApplyEmployeeRoleScope(
                context.Employees
                    .AsNoTracking());

        List<AttendanceEmployeeOption> employees =
            await scopedEmployees
                .OrderBy(employee =>
                    employee.FullName)
                .Select(employee =>
                    new AttendanceEmployeeOption(
                        employee.EmployeeId,
                        employee.EmployeeCode,
                        employee.FullName,
                        employee.DepartmentId,
                        employee.DepartmentNavigation.DepartmentName,
                        employee.Position.PositionName,
                        employee.EmploymentStatus))
                .ToListAsync();

        EmployeeOptions.Clear();

        foreach (AttendanceEmployeeOption employee
                 in employees)
        {
            EmployeeOptions.Add(
                employee);
        }

        List<AttendanceDepartmentFilter> departments =
            employees
                .GroupBy(employee =>
                    new
                    {
                        employee.DepartmentId,
                        employee.DepartmentName
                    })
                .Select(group =>
                    new AttendanceDepartmentFilter(
                        group.Key.DepartmentName,
                        group.Key.DepartmentId))
                .OrderBy(department =>
                    department.DisplayName)
                .ToList();

        DepartmentFilters.Clear();

        DepartmentFilters.Add(
            new AttendanceDepartmentFilter(
                "Tất cả phòng ban",
                null));

        foreach (AttendanceDepartmentFilter department
                 in departments)
        {
            DepartmentFilters.Add(
                department);
        }

        _selectedDepartmentFilter ??=
            DepartmentFilters[0];

        OnPropertyChanged(
            nameof(SelectedDepartmentFilter));
    }

    private async Task LoadAttendanceAsync(
        long? selectAttendanceId = null)
    {
        if (IsBusy)
        {
            return;
        }

        if (FromDate.HasValue
            && ToDate.HasValue
            && FromDate.Value.Date >
               ToDate.Value.Date)
        {
            ErrorMessage =
                "Ngày bắt đầu lọc không được sau ngày kết thúc.";

            return;
        }

        IsBusy = true;
        ClearMessages();

        try
        {
            await using QuanLyNhanSuContext context =
                App.CreateDbContext();

            IQueryable<Attendance> query =
                ApplyAttendanceRoleScope(
                    context.Attendances
                        .AsNoTracking());

            string keyword =
                SearchText.Trim();

            if (!string.IsNullOrWhiteSpace(
                    keyword))
            {
                string pattern =
                    $"%{keyword}%";

                query = query.Where(attendance =>
                    EF.Functions.ILike(
                        attendance.Employee.EmployeeCode,
                        pattern)
                    || EF.Functions.ILike(
                        attendance.Employee.FullName,
                        pattern)
                    || EF.Functions.ILike(
                        attendance.Employee.DepartmentNavigation.DepartmentName,
                        pattern));
            }

            if (SelectedDepartmentFilter?.DepartmentId
                is long departmentId)
            {
                query = query.Where(attendance =>
                    attendance.Employee.DepartmentId ==
                    departmentId);
            }

            if (SelectedStatusFilter?.Code
                is string statusCode)
            {
                query = query.Where(attendance =>
                    attendance.AttendanceStatus ==
                    statusCode);
            }

            if (FromDate.HasValue)
            {
                DateOnly fromDate =
                    DateOnly.FromDateTime(
                        FromDate.Value);

                query = query.Where(attendance =>
                    attendance.WorkDate >=
                    fromDate);
            }

            if (ToDate.HasValue)
            {
                DateOnly toDate =
                    DateOnly.FromDateTime(
                        ToDate.Value);

                query = query.Where(attendance =>
                    attendance.WorkDate <=
                    toDate);
            }

            await LoadKpiAsync(
                query);

            List<AttendanceRowItem> rows =
                await query
                    .OrderByDescending(attendance =>
                        attendance.WorkDate)
                    .ThenBy(attendance =>
                        attendance.Employee.FullName)
                    .Select(attendance =>
                        new AttendanceRowItem
                        {
                            AttendanceId =
                                attendance.AttendanceId,

                            EmployeeId =
                                attendance.EmployeeId,

                            EmployeeCode =
                                attendance.Employee.EmployeeCode,

                            EmployeeFullName =
                                attendance.Employee.FullName,

                            EmployeeDisplayName =
                                attendance.Employee.EmployeeCode
                                + " - "
                                + attendance.Employee.FullName,

                            DepartmentId =
                                attendance.Employee.DepartmentId,

                            DepartmentName =
                                attendance.Employee.DepartmentNavigation.DepartmentName,

                            PositionName =
                                attendance.Employee.Position.PositionName,

                            WorkDate =
                                attendance.WorkDate,

                            CheckInAt =
                                attendance.CheckInAt,

                            CheckOutAt =
                                attendance.CheckOutAt,

                            WorkingMinutes =
                                attendance.WorkingMinutes,

                            LateMinutes =
                                attendance.LateMinutes,

                            EarlyLeaveMinutes =
                                attendance.EarlyLeaveMinutes,

                            OvertimeMinutes =
                                attendance.OvertimeMinutes,

                            AttendanceStatus =
                                attendance.AttendanceStatus,

                            Note =
                                attendance.Note,

                            CreatedAt =
                                attendance.CreatedAt,

                            UpdatedAt =
                                attendance.UpdatedAt
                        })
                    .ToListAsync();

            foreach (AttendanceRowItem row
                     in rows)
            {
                ApplyRowAppearance(
                    row);
            }

            Attendances.Clear();

            foreach (AttendanceRowItem row
                     in rows)
            {
                Attendances.Add(
                    row);
            }

            NotifyCountProperties();

            if (selectAttendanceId.HasValue)
            {
                SelectedAttendance =
                    Attendances.FirstOrDefault(item =>
                        item.AttendanceId ==
                        selectAttendanceId.Value);
            }
            else if (SelectedAttendance is not null)
            {
                SelectedAttendance =
                    Attendances.FirstOrDefault(item =>
                        item.AttendanceId ==
                        SelectedAttendance.AttendanceId);
            }
            else
            {
                SelectedAttendance =
                    Attendances.FirstOrDefault();
            }
        }
        catch (Exception exception)
        {
            ErrorMessage =
                "Không thể tải dữ liệu chấm công.\n"
                + GetReadableExceptionMessage(
                    exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task LoadKpiAsync(
        IQueryable<Attendance> query)
    {
        _recordCount =
            await query.CountAsync();

        _presentCount =
            await query.CountAsync(attendance =>
                attendance.AttendanceStatus ==
                    "PRESENT"
                || attendance.AttendanceStatus ==
                    "REMOTE"
                || attendance.AttendanceStatus ==
                    "LATE");

        _lateCount =
            await query.CountAsync(attendance =>
                attendance.LateMinutes > 0
                || attendance.AttendanceStatus ==
                    "LATE");

        _leaveOrAbsentCount =
            await query.CountAsync(attendance =>
                attendance.AttendanceStatus ==
                    "LEAVE"
                || attendance.AttendanceStatus ==
                    "ABSENT");

        _overtimeTotalMinutes =
            await query.SumAsync(attendance =>
                (int?)attendance.OvertimeMinutes)
            ?? 0;

        OnPropertyChanged(
            nameof(RecordCountText));

        OnPropertyChanged(
            nameof(PresentCountText));

        OnPropertyChanged(
            nameof(LateCountText));

        OnPropertyChanged(
            nameof(LeaveOrAbsentCountText));

        OnPropertyChanged(
            nameof(OvertimeHoursText));
    }

    private async Task LoadMonthlySummaryAsync()
    {
        if (!SelectedSummaryMonth.HasValue)
        {
            ErrorMessage =
                "Vui lòng chọn tháng cần tổng hợp.";

            return;
        }

        DateOnly monthStart =
            new(
                SelectedSummaryMonth.Value.Year,
                SelectedSummaryMonth.Value.Month,
                1);

        DateOnly nextMonthStart =
            monthStart.AddMonths(1);

        try
        {
            await using QuanLyNhanSuContext context =
                App.CreateDbContext();

            IQueryable<Attendance> query =
                ApplyAttendanceRoleScope(
                    context.Attendances
                        .AsNoTracking())
                .Where(attendance =>
                    attendance.WorkDate >=
                        monthStart
                    && attendance.WorkDate <
                        nextMonthStart);

            if (SelectedDepartmentFilter?.DepartmentId
                is long departmentId)
            {
                query = query.Where(attendance =>
                    attendance.Employee.DepartmentId ==
                    departmentId);
            }

            List<AttendanceMonthlySummaryItem> summaries =
                await query
                    .GroupBy(attendance =>
                        new
                        {
                            attendance.EmployeeId,
                            attendance.Employee.EmployeeCode,
                            attendance.Employee.FullName,
                            attendance.Employee.DepartmentNavigation.DepartmentName
                        })
                    .Select(group =>
                        new AttendanceMonthlySummaryItem
                        {
                            EmployeeId =
                                group.Key.EmployeeId,

                            EmployeeCode =
                                group.Key.EmployeeCode,

                            FullName =
                                group.Key.FullName,

                            DepartmentName =
                                group.Key.DepartmentName,

                            RecordedDays =
                                group.Count(),

                            PresentDays =
                                group.Count(attendance =>
                                    attendance.AttendanceStatus ==
                                        "PRESENT"
                                    || attendance.AttendanceStatus ==
                                        "LATE"
                                    || attendance.AttendanceStatus ==
                                        "REMOTE"),

                            LateDays =
                                group.Count(attendance =>
                                    attendance.LateMinutes > 0
                                    || attendance.AttendanceStatus ==
                                        "LATE"),

                            LeaveDays =
                                group.Count(attendance =>
                                    attendance.AttendanceStatus ==
                                        "LEAVE"),

                            AbsentDays =
                                group.Count(attendance =>
                                    attendance.AttendanceStatus ==
                                        "ABSENT"),

                            RemoteDays =
                                group.Count(attendance =>
                                    attendance.AttendanceStatus ==
                                        "REMOTE"),

                            TotalWorkingMinutes =
                                group.Sum(attendance =>
                                    attendance.WorkingMinutes),

                            TotalEarlyLeaveMinutes =
                                group.Sum(attendance =>
                                    attendance.EarlyLeaveMinutes),

                            TotalOvertimeMinutes =
                                group.Sum(attendance =>
                                    attendance.OvertimeMinutes)
                        })
                    .OrderBy(summary =>
                        summary.FullName)
                    .ToListAsync();

            MonthlySummaries.Clear();

            foreach (AttendanceMonthlySummaryItem summary
                     in summaries)
            {
                MonthlySummaries.Add(
                    summary);
            }

            OnPropertyChanged(
                nameof(SummaryMonthText));
        }
        catch (Exception exception)
        {
            ErrorMessage =
                "Không thể tổng hợp chấm công theo tháng.\n"
                + GetReadableExceptionMessage(
                    exception);
        }
    }

    private async Task LoadTodayAttendanceAsync()
    {
        if (!CanSelfCheckInOut)
        {
            _todayRecord = null;
            NotifyTodayStateChanged();
            return;
        }

        await using QuanLyNhanSuContext context =
            App.CreateDbContext();

        DateOnly today =
            DateOnly.FromDateTime(
                DateTime.Today);

        _todayRecord =
            await context.Attendances
                .AsNoTracking()
                .Where(attendance =>
                    attendance.EmployeeId ==
                        _currentEmployeeId
                    && attendance.WorkDate ==
                        today)
                .Select(attendance =>
                    new AttendanceRowItem
                    {
                        AttendanceId =
                            attendance.AttendanceId,

                        EmployeeId =
                            attendance.EmployeeId,

                        EmployeeCode =
                            attendance.Employee.EmployeeCode,

                        EmployeeFullName =
                            attendance.Employee.FullName,

                        EmployeeDisplayName =
                            attendance.Employee.EmployeeCode
                            + " - "
                            + attendance.Employee.FullName,

                        DepartmentId =
                            attendance.Employee.DepartmentId,

                        DepartmentName =
                            attendance.Employee.DepartmentNavigation.DepartmentName,

                        PositionName =
                            attendance.Employee.Position.PositionName,

                        WorkDate =
                            attendance.WorkDate,

                        CheckInAt =
                            attendance.CheckInAt,

                        CheckOutAt =
                            attendance.CheckOutAt,

                        WorkingMinutes =
                            attendance.WorkingMinutes,

                        LateMinutes =
                            attendance.LateMinutes,

                        EarlyLeaveMinutes =
                            attendance.EarlyLeaveMinutes,

                        OvertimeMinutes =
                            attendance.OvertimeMinutes,

                        AttendanceStatus =
                            attendance.AttendanceStatus,

                        Note =
                            attendance.Note
                    })
                .SingleOrDefaultAsync();

        if (_todayRecord is not null)
        {
            ApplyRowAppearance(
                _todayRecord);
        }

        NotifyTodayStateChanged();
    }

    private async Task CheckInAsync()
    {
        if (!CanCheckInToday)
        {
            return;
        }

        IsBusy = true;
        ClearMessages();

        try
        {
            await using QuanLyNhanSuContext context =
                App.CreateDbContext();

            Employee employee =
                await context.Employees
                    .SingleOrDefaultAsync(item =>
                        item.EmployeeId ==
                        _currentEmployeeId)
                ?? throw new InvalidOperationException(
                    "Không tìm thấy hồ sơ nhân viên của tài khoản đang đăng nhập.");

            if (employee.EmploymentStatus ==
                "RESIGNED")
            {
                throw new InvalidOperationException(
                    "Nhân viên đã nghỉ việc không thể check-in.");
            }

            DateTime nowLocal =
                DateTime.Now;

            DateTime nowUtc =
                DateTime.UtcNow;

            DateOnly today =
                DateOnly.FromDateTime(
                    nowLocal);

            await EnsureSalaryPeriodEditableAsync(
                context,
                employee.EmployeeId,
                today);

            Attendance? attendance =
                await context.Attendances
                    .SingleOrDefaultAsync(item =>
                        item.EmployeeId ==
                            employee.EmployeeId
                        && item.WorkDate ==
                            today);

            if (attendance is not null
                && attendance.CheckInAt.HasValue)
            {
                throw new InvalidOperationException(
                    "Bạn đã check-in hôm nay.");
            }

            if (attendance is not null
                && IsNonWorkingStatus(
                    attendance.AttendanceStatus))
            {
                throw new InvalidOperationException(
                    $"Hôm nay đang được ghi nhận là "
                    + $"{TranslateStatus(attendance.AttendanceStatus)}. "
                    + "Vui lòng liên hệ HR nếu dữ liệu chưa đúng.");
            }

            AttendanceMetrics metrics =
                AttendanceWorkPolicy.Calculate(
                    nowLocal,
                    checkOutLocal: null);

            if (attendance is null)
            {
                attendance =
                    new Attendance
                    {
                        EmployeeId =
                            employee.EmployeeId,

                        WorkDate =
                            today,

                        CheckInAt =
                            nowUtc,

                        CheckOutAt =
                            null,

                        WorkingMinutes =
                            0,

                        LateMinutes =
                            metrics.LateMinutes,

                        EarlyLeaveMinutes =
                            0,

                        OvertimeMinutes =
                            0,

                        AttendanceStatus =
                            metrics.SuggestedStatus,

                        Note =
                            "Nhân viên tự check-in trên ứng dụng."
                    };

                context.Attendances.Add(
                    attendance);
            }
            else
            {
                attendance.CheckInAt =
                    nowUtc;

                attendance.CheckOutAt =
                    null;

                attendance.WorkingMinutes =
                    0;

                attendance.LateMinutes =
                    metrics.LateMinutes;

                attendance.EarlyLeaveMinutes =
                    0;

                attendance.OvertimeMinutes =
                    0;

                attendance.AttendanceStatus =
                    metrics.SuggestedStatus;
            }

            await context.SaveChangesAsync();

            IsBusy = false;

            await RefreshAfterChangeAsync(
                attendance.AttendanceId);

            SuccessMessage =
                $"Check-in thành công lúc {nowLocal:HH:mm:ss}.";
        }
        catch (Exception exception)
        {
            ErrorMessage =
                "Không thể check-in.\n"
                + GetReadableExceptionMessage(
                    exception);
        }
        finally
        {
            IsBusy = false;
            NotifyTodayStateChanged();
        }
    }

    private async Task CheckOutAsync()
    {
        if (!CanCheckOutToday)
        {
            return;
        }

        IsBusy = true;
        ClearMessages();

        try
        {
            await using QuanLyNhanSuContext context =
                App.CreateDbContext();

            DateTime nowLocal =
                DateTime.Now;

            DateTime nowUtc =
                DateTime.UtcNow;

            DateOnly today =
                DateOnly.FromDateTime(
                    nowLocal);

            await EnsureSalaryPeriodEditableAsync(
                context,
                _currentEmployeeId,
                today);

            Attendance attendance =
                await context.Attendances
                    .SingleOrDefaultAsync(item =>
                        item.EmployeeId ==
                            _currentEmployeeId
                        && item.WorkDate ==
                            today)
                ?? throw new InvalidOperationException(
                    "Chưa có bản ghi check-in hôm nay.");

            if (!attendance.CheckInAt.HasValue)
            {
                throw new InvalidOperationException(
                    "Bạn chưa check-in hôm nay.");
            }

            if (attendance.CheckOutAt.HasValue)
            {
                throw new InvalidOperationException(
                    "Bạn đã check-out hôm nay.");
            }

            DateTime checkInLocal =
                ToLocalTime(
                    attendance.CheckInAt.Value);

            AttendanceMetrics metrics =
                AttendanceWorkPolicy.Calculate(
                    checkInLocal,
                    nowLocal,
                    attendance.AttendanceStatus);

            attendance.CheckOutAt =
                nowUtc;

            attendance.WorkingMinutes =
                metrics.WorkingMinutes;

            attendance.LateMinutes =
                metrics.LateMinutes;

            attendance.EarlyLeaveMinutes =
                metrics.EarlyLeaveMinutes;

            attendance.OvertimeMinutes =
                metrics.OvertimeMinutes;

            attendance.AttendanceStatus =
                metrics.SuggestedStatus;

            await context.SaveChangesAsync();

            IsBusy = false;

            await RefreshAfterChangeAsync(
                attendance.AttendanceId);

            SuccessMessage =
                $"Check-out thành công lúc {nowLocal:HH:mm:ss}. "
                + $"Thời gian làm việc: "
                + $"{FormatMinutes(metrics.WorkingMinutes)}.";
        }
        catch (Exception exception)
        {
            ErrorMessage =
                "Không thể check-out.\n"
                + GetReadableExceptionMessage(
                    exception);
        }
        finally
        {
            IsBusy = false;
            NotifyTodayStateChanged();
        }
    }

    private void StartNewAttendance()
    {
        if (!CanManage)
        {
            return;
        }

        SelectedAttendance = null;
        _editingAttendanceId = 0;

        SelectedEmployee = null;
        WorkDate = DateTime.Today;

        SelectedFormStatus =
            FormStatuses.First(status =>
                status.Code ==
                "PRESENT");

        CheckInText = "08:00";
        CheckOutText = "17:00";
        Note = string.Empty;

        RecalculateMetrics();
        ClearMessages();
        NotifyFormStateChanged();
    }

    private void CancelEdit()
    {
        ClearMessages();

        if (SelectedAttendance is not null)
        {
            ApplySelectedAttendance(
                SelectedAttendance);
            return;
        }

        StartNewAttendance();
    }

    private void ApplySelectedAttendance(
        AttendanceRowItem attendance)
    {
        _editingAttendanceId =
            attendance.AttendanceId;

        AttendanceEmployeeOption? employee =
            EmployeeOptions.FirstOrDefault(item =>
                item.EmployeeId ==
                attendance.EmployeeId);

        if (employee is null)
        {
            employee =
                new AttendanceEmployeeOption(
                    attendance.EmployeeId,
                    attendance.EmployeeCode,
                    attendance.EmployeeFullName,
                    attendance.DepartmentId,
                    attendance.DepartmentName,
                    attendance.PositionName,
                    "RESIGNED");

            EmployeeOptions.Add(
                employee);
        }

        SelectedEmployee =
            employee;

        WorkDate =
            attendance.WorkDate.ToDateTime(
                TimeOnly.MinValue);

        SelectedFormStatus =
            FormStatuses.FirstOrDefault(status =>
                status.Code ==
                attendance.AttendanceStatus);

        CheckInText =
            attendance.CheckInAt.HasValue
                ? ToLocalTime(
                    attendance.CheckInAt.Value)
                    .ToString("HH:mm")
                : string.Empty;

        CheckOutText =
            attendance.CheckOutAt.HasValue
                ? ToLocalTime(
                    attendance.CheckOutAt.Value)
                    .ToString("HH:mm")
                : string.Empty;

        WorkingMinutesText =
            attendance.WorkingMinutes.ToString(
                CultureInfo.InvariantCulture);

        LateMinutesText =
            attendance.LateMinutes.ToString(
                CultureInfo.InvariantCulture);

        EarlyLeaveMinutesText =
            attendance.EarlyLeaveMinutes.ToString(
                CultureInfo.InvariantCulture);

        OvertimeMinutesText =
            attendance.OvertimeMinutes.ToString(
                CultureInfo.InvariantCulture);

        Note = attendance.Note
            ?? string.Empty;

        ClearMessages();
        NotifyFormStateChanged();
    }

    private void RecalculateMetrics()
    {
        ClearMessages();

        if (SelectedFormStatus is null)
        {
            ErrorMessage =
                "Vui lòng chọn trạng thái chấm công.";
            return;
        }

        if (IsNonWorkingStatus(
                SelectedFormStatus.Code))
        {
            WorkingMinutesText = "0";
            LateMinutesText = "0";
            EarlyLeaveMinutesText = "0";
            OvertimeMinutesText = "0";
            return;
        }

        if (!WorkDate.HasValue)
        {
            ErrorMessage =
                "Vui lòng chọn ngày làm việc.";
            return;
        }

        if (!TryParseTime(
                CheckInText,
                out TimeSpan checkInTime))
        {
            ErrorMessage =
                "Giờ check-in phải có định dạng HH:mm.";
            return;
        }

        DateTime checkInLocal =
            WorkDate.Value.Date
            + checkInTime;

        DateTime? checkOutLocal =
            null;

        if (!string.IsNullOrWhiteSpace(
                CheckOutText))
        {
            if (!TryParseTime(
                    CheckOutText,
                    out TimeSpan checkOutTime))
            {
                ErrorMessage =
                    "Giờ check-out phải có định dạng HH:mm.";
                return;
            }

            checkOutLocal =
                WorkDate.Value.Date
                + checkOutTime;
        }

        try
        {
            AttendanceMetrics metrics =
                AttendanceWorkPolicy.Calculate(
                    checkInLocal,
                    checkOutLocal,
                    SelectedFormStatus.Code);

            WorkingMinutesText =
                metrics.WorkingMinutes.ToString(
                    CultureInfo.InvariantCulture);

            LateMinutesText =
                metrics.LateMinutes.ToString(
                    CultureInfo.InvariantCulture);

            EarlyLeaveMinutesText =
                metrics.EarlyLeaveMinutes.ToString(
                    CultureInfo.InvariantCulture);

            OvertimeMinutesText =
                metrics.OvertimeMinutes.ToString(
                    CultureInfo.InvariantCulture);

            if (SelectedFormStatus.Code !=
                "REMOTE")
            {
                SelectedFormStatus =
                    FormStatuses.First(status =>
                        status.Code ==
                        metrics.SuggestedStatus);
            }
        }
        catch (Exception exception)
        {
            ErrorMessage =
                GetReadableExceptionMessage(
                    exception);
        }
    }

    private async Task SaveAttendanceAsync()
    {
        if (!CanEditForm
            || IsBusy)
        {
            return;
        }

        IsBusy = true;
        ClearMessages();

        try
        {
            await using QuanLyNhanSuContext context =
                App.CreateDbContext();

            AttendanceInputData? input =
                await ValidateAndBuildInputAsync(
                    context);

            if (input is null)
            {
                return;
            }

            await EnsureSalaryPeriodEditableAsync(
                context,
                input.EmployeeId,
                input.WorkDate);

            bool wasExisting =
                IsExistingAttendance;

            Attendance attendance;

            if (wasExisting)
            {
                attendance =
                    await context.Attendances
                        .SingleOrDefaultAsync(item =>
                            item.AttendanceId ==
                            _editingAttendanceId)
                    ?? throw new InvalidOperationException(
                        "Bản ghi chấm công cần sửa không còn tồn tại.");
            }
            else
            {
                attendance =
                    new Attendance();

                context.Attendances.Add(
                    attendance);
            }

            attendance.EmployeeId =
                input.EmployeeId;

            attendance.WorkDate =
                input.WorkDate;

            attendance.CheckInAt =
                input.CheckInAtUtc;

            attendance.CheckOutAt =
                input.CheckOutAtUtc;

            attendance.WorkingMinutes =
                input.WorkingMinutes;

            attendance.LateMinutes =
                input.LateMinutes;

            attendance.EarlyLeaveMinutes =
                input.EarlyLeaveMinutes;

            attendance.OvertimeMinutes =
                input.OvertimeMinutes;

            attendance.AttendanceStatus =
                input.AttendanceStatus;

            attendance.Note =
                input.Note!;

            await context.SaveChangesAsync();

            long savedAttendanceId =
                attendance.AttendanceId;

            IsBusy = false;

            await RefreshAfterChangeAsync(
                savedAttendanceId);

            SuccessMessage =
                wasExisting
                    ? "Cập nhật chấm công thành công."
                    : "Thêm chấm công thành công.";
        }
        catch (Exception exception)
        {
            ErrorMessage =
                "Không thể lưu chấm công.\n"
                + GetReadableExceptionMessage(
                    exception);
        }
        finally
        {
            IsBusy = false;
            NotifyFormStateChanged();
        }
    }

    private async Task<AttendanceInputData?>
        ValidateAndBuildInputAsync(
            QuanLyNhanSuContext context)
    {
        List<string> errors = [];

        if (SelectedEmployee is null)
        {
            errors.Add(
                "Vui lòng chọn nhân viên.");
        }
        else if (!IsExistingAttendance
                 && SelectedEmployee.EmploymentStatus ==
                 "RESIGNED")
        {
            errors.Add(
                "Không thể tạo chấm công mới cho nhân viên đã nghỉ việc.");
        }

        if (!WorkDate.HasValue)
        {
            errors.Add(
                "Vui lòng chọn ngày làm việc.");
        }

        if (SelectedFormStatus is null)
        {
            errors.Add(
                "Vui lòng chọn trạng thái.");
        }

        DateOnly? workDate =
            WorkDate.HasValue
                ? DateOnly.FromDateTime(
                    WorkDate.Value)
                : null;

        if (workDate.HasValue
            && workDate.Value >
               DateOnly.FromDateTime(
                   DateTime.Today)
            && SelectedFormStatus?.Code
               is "PRESENT" or "LATE" or "REMOTE")
        {
            errors.Add(
                "Không thể ghi nhận có mặt cho ngày trong tương lai.");
        }

        if (SelectedEmployee is not null
            && workDate.HasValue)
        {
            bool duplicate =
                await context.Attendances
                    .AsNoTracking()
                    .AnyAsync(attendance =>
                        attendance.AttendanceId !=
                            _editingAttendanceId
                        && attendance.EmployeeId ==
                            SelectedEmployee.EmployeeId
                        && attendance.WorkDate ==
                            workDate.Value);

            if (duplicate)
            {
                errors.Add(
                    "Nhân viên đã có bản ghi chấm công trong ngày này.");
            }
        }

        DateTime? checkInAtUtc = null;
        DateTime? checkOutAtUtc = null;

        int workingMinutes = 0;
        int lateMinutes = 0;
        int earlyLeaveMinutes = 0;
        int overtimeMinutes = 0;

        string finalStatus =
            SelectedFormStatus?.Code
            ?? string.Empty;

        if (SelectedFormStatus is not null
            && !IsNonWorkingStatus(
                SelectedFormStatus.Code)
            && WorkDate.HasValue)
        {
            if (!TryParseTime(
                    CheckInText,
                    out TimeSpan checkInTime))
            {
                errors.Add(
                    "Giờ check-in phải có định dạng HH:mm.");
            }
            else
            {
                DateTime checkInLocal =
                    WorkDate.Value.Date
                    + checkInTime;

                DateTime? checkOutLocal =
                    null;

                if (!string.IsNullOrWhiteSpace(
                        CheckOutText))
                {
                    if (!TryParseTime(
                            CheckOutText,
                            out TimeSpan checkOutTime))
                    {
                        errors.Add(
                            "Giờ check-out phải có định dạng HH:mm.");
                    }
                    else
                    {
                        checkOutLocal =
                            WorkDate.Value.Date
                            + checkOutTime;
                    }
                }

                if (errors.Count == 0)
                {
                    try
                    {
                        AttendanceMetrics metrics =
                            AttendanceWorkPolicy.Calculate(
                                checkInLocal,
                                checkOutLocal,
                                SelectedFormStatus.Code);

                        checkInAtUtc =
                            LocalToUtc(
                                checkInLocal);

                        checkOutAtUtc =
                            checkOutLocal.HasValue
                                ? LocalToUtc(
                                    checkOutLocal.Value)
                                : null;

                        workingMinutes =
                            metrics.WorkingMinutes;

                        lateMinutes =
                            metrics.LateMinutes;

                        earlyLeaveMinutes =
                            metrics.EarlyLeaveMinutes;

                        overtimeMinutes =
                            metrics.OvertimeMinutes;

                        finalStatus =
                            metrics.SuggestedStatus;
                    }
                    catch (Exception exception)
                    {
                        errors.Add(
                            GetReadableExceptionMessage(
                                exception));
                    }
                }
            }
        }

        if (SelectedFormStatus is not null
            && IsNonWorkingStatus(
                SelectedFormStatus.Code)
            && (
                !string.IsNullOrWhiteSpace(
                    CheckInText)
                || !string.IsNullOrWhiteSpace(
                    CheckOutText)
            ))
        {
            errors.Add(
                "Vắng mặt, nghỉ phép và nghỉ lễ không được có giờ check-in/out.");
        }

        if (errors.Count > 0)
        {
            ErrorMessage = string.Join(
                Environment.NewLine,
                errors.Select(error =>
                    "• " + error));

            return null;
        }

        return new AttendanceInputData(
            SelectedEmployee!.EmployeeId,
            workDate!.Value,
            checkInAtUtc,
            checkOutAtUtc,
            workingMinutes,
            lateMinutes,
            earlyLeaveMinutes,
            overtimeMinutes,
            finalStatus,
            NullIfWhiteSpace(
                Note));
    }

    private async Task EnsureSalaryPeriodEditableAsync(
        QuanLyNhanSuContext context,
        long employeeId,
        DateOnly workDate)
    {
        DateOnly salaryPeriod =
            new(
                workDate.Year,
                workDate.Month,
                1);

        string? lockedSalaryStatus =
            await context.Salaries
                .AsNoTracking()
                .Where(salary =>
                    salary.EmployeeId ==
                        employeeId
                    && salary.SalaryPeriod ==
                        salaryPeriod
                    && (
                        salary.SalaryStatus ==
                            "APPROVED"
                        || salary.SalaryStatus ==
                            "PAID"
                    ))
                .Select(salary =>
                    salary.SalaryStatus)
                .FirstOrDefaultAsync();

        if (lockedSalaryStatus is not null)
        {
            throw new InvalidOperationException(
                $"Không thể thay đổi chấm công tháng "
                + $"{salaryPeriod:MM/yyyy}, vì bảng lương đã "
                + $"{lockedSalaryStatus}.");
        }
    }

    private async Task RefreshAfterChangeAsync(
        long? attendanceId = null)
    {
        await LoadAttendanceAsync(
            attendanceId);

        await LoadMonthlySummaryAsync();
        await LoadTodayAttendanceAsync();
    }

    private async Task ClearSearchAsync()
    {
        SearchText = string.Empty;
        SelectedStatusFilter = StatusFilters[0];

        if (DepartmentFilters.Count > 0)
        {
            SelectedDepartmentFilter =
                DepartmentFilters[0];
        }

        DateTime today =
            DateTime.Today;

        FromDate =
            new DateTime(
                today.Year,
                today.Month,
                1);

        ToDate =
            FromDate.Value
                .AddMonths(1)
                .AddDays(-1);

        await LoadAttendanceAsync();
        await LoadMonthlySummaryAsync();
    }

    private IQueryable<Attendance>
        ApplyAttendanceRoleScope(
            IQueryable<Attendance> query)
    {
        return _roleCode switch
        {
            "ADMIN" or "HR" =>
                query,

            "MANAGER" =>
                query.Where(attendance =>
                    attendance.Employee.ManagerId ==
                        _currentEmployeeId
                    || attendance.Employee.DepartmentNavigation.ManagerEmployeeId ==
                        _currentEmployeeId),

            "EMPLOYEE" =>
                query.Where(attendance =>
                    attendance.EmployeeId ==
                    _currentEmployeeId),

            _ =>
                query.Where(_ => false)
        };
    }

    private IQueryable<Employee>
        ApplyEmployeeRoleScope(
            IQueryable<Employee> query)
    {
        return _roleCode switch
        {
            "ADMIN" or "HR" =>
                query,

            "MANAGER" =>
                query.Where(employee =>
                    employee.ManagerId ==
                        _currentEmployeeId
                    || employee.DepartmentNavigation.ManagerEmployeeId ==
                        _currentEmployeeId),

            "EMPLOYEE" =>
                query.Where(employee =>
                    employee.EmployeeId ==
                    _currentEmployeeId),

            _ =>
                query.Where(_ => false)
        };
    }

    private static void ApplyRowAppearance(
        AttendanceRowItem row)
    {
        (
            row.StatusForeground,
            row.StatusBackground
        ) = row.AttendanceStatus switch
        {
            "PRESENT" =>
                (
                    CreateBrush("#027A48"),
                    CreateBrush("#D1FADF")
                ),

            "REMOTE" =>
                (
                    CreateBrush("#175CD3"),
                    CreateBrush("#D1E9FF")
                ),

            "LATE" =>
                (
                    CreateBrush("#B54708"),
                    CreateBrush("#FEF0C7")
                ),

            "LEAVE" =>
                (
                    CreateBrush("#6941C6"),
                    CreateBrush("#E9D7FE")
                ),

            "ABSENT" =>
                (
                    CreateBrush("#B42318"),
                    CreateBrush("#FEE4E2")
                ),

            "HOLIDAY" =>
                (
                    CreateBrush("#475467"),
                    CreateBrush("#F2F4F7")
                ),

            _ =>
                (
                    CreateBrush("#475467"),
                    CreateBrush("#F2F4F7")
                )
        };
    }

    private static bool IsNonWorkingStatus(
        string status)
    {
        return status is
            "ABSENT"
            or "LEAVE"
            or "HOLIDAY";
    }

    private static string TranslateStatus(
        string status)
    {
        return status switch
        {
            "PRESENT" => "Có mặt",
            "LATE" => "Đi muộn",
            "REMOTE" => "Làm việc từ xa",
            "ABSENT" => "Vắng mặt",
            "LEAVE" => "Nghỉ phép",
            "HOLIDAY" => "Nghỉ lễ",
            _ => status
        };
    }

    private void NotifyCountProperties()
    {
        OnPropertyChanged(
            nameof(AttendanceCountText));

        OnPropertyChanged(
            nameof(LoadingText));
    }

    private void NotifyFormStateChanged()
    {
        OnPropertyChanged(
            nameof(IsExistingAttendance));

        OnPropertyChanged(
            nameof(CanEditForm));

        OnPropertyChanged(
            nameof(CanSelectEmployeeAndDate));

        OnPropertyChanged(
            nameof(CanEditTimeFields));

        OnPropertyChanged(
            nameof(FormTitle));

        OnPropertyChanged(
            nameof(FormDescription));

        OnPropertyChanged(
            nameof(SaveButtonText));
    }

    private void NotifyTodayStateChanged()
    {
        OnPropertyChanged(
            nameof(TodayStatusText));

        OnPropertyChanged(
            nameof(TodayCheckInText));

        OnPropertyChanged(
            nameof(TodayCheckOutText));

        OnPropertyChanged(
            nameof(TodayWorkingTimeText));

        OnPropertyChanged(
            nameof(CanCheckInToday));

        OnPropertyChanged(
            nameof(CanCheckOutToday));
    }

    private void ClearMessages()
    {
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;
    }

    private static bool TryParseTime(
        string? value,
        out TimeSpan time)
    {
        string normalized =
            value?.Trim()
            ?? string.Empty;

        return TimeSpan.TryParseExact(
                   normalized,
                   ["h\\:mm", "hh\\:mm"],
                   CultureInfo.InvariantCulture,
                   out time)
               || TimeSpan.TryParse(
                   normalized,
                   CultureInfo.CurrentCulture,
                   out time);
    }

    private static DateTime LocalToUtc(
        DateTime localDateTime)
    {
        DateTime local =
            DateTime.SpecifyKind(
                localDateTime,
                DateTimeKind.Local);

        return local.ToUniversalTime();
    }

    private static DateTime ToLocalTime(
        DateTime value)
    {
        return value.Kind switch
        {
            DateTimeKind.Local => value,
            DateTimeKind.Utc => value.ToLocalTime(),
            _ => DateTime.SpecifyKind(
                    value,
                    DateTimeKind.Utc)
                .ToLocalTime()
        };
    }

    private static string FormatMinutes(
        int minutes)
    {
        int safeMinutes =
            Math.Max(0, minutes);

        return $"{safeMinutes / 60} giờ "
               + $"{safeMinutes % 60} phút";
    }

    private static string? NullIfWhiteSpace(
        string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }

    private static string GetReadableExceptionMessage(
        Exception exception)
    {
        return exception
            .GetBaseException()
            .Message;
    }

    private static Brush CreateBrush(
        string color)
    {
        return new BrushConverter()
                   .ConvertFromString(color)
               as Brush
               ?? Brushes.SteelBlue;
    }

    public event PropertyChangedEventHandler?
        PropertyChanged;

    private bool SetProperty<T>(
        ref T field,
        T value,
        [CallerMemberName]
        string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(
                field,
                value))
        {
            return false;
        }

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    private void OnPropertyChanged(
        [CallerMemberName]
        string? propertyName = null)
    {
        PropertyChanged?.Invoke(
            this,
            new PropertyChangedEventArgs(
                propertyName));
    }
}

public sealed class AttendanceRowItem
{
    public long AttendanceId { get; init; }

    public long EmployeeId { get; init; }

    public string EmployeeCode { get; init; } =
        string.Empty;

    public string EmployeeFullName { get; init; } =
        string.Empty;

    public string EmployeeDisplayName { get; init; } =
        string.Empty;

    public long DepartmentId { get; init; }

    public string DepartmentName { get; init; } =
        string.Empty;

    public string PositionName { get; init; } =
        string.Empty;

    public DateOnly WorkDate { get; init; }

    public DateTime? CheckInAt { get; init; }

    public DateTime? CheckOutAt { get; init; }

    public int WorkingMinutes { get; init; }

    public int LateMinutes { get; init; }

    public int EarlyLeaveMinutes { get; init; }

    public int OvertimeMinutes { get; init; }

    public string AttendanceStatus { get; init; } =
        string.Empty;

    public string? Note { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime UpdatedAt { get; init; }

    public Brush StatusForeground { get; set; } =
        Brushes.SteelBlue;

    public Brush StatusBackground { get; set; } =
        Brushes.Transparent;

    public string CheckInDisplay =>
        CheckInAt.HasValue
            ? ConvertToLocal(CheckInAt.Value)
                .ToString("HH:mm")
            : "--:--";

    public string CheckOutDisplay =>
        CheckOutAt.HasValue
            ? ConvertToLocal(CheckOutAt.Value)
                .ToString("HH:mm")
            : "--:--";

    public string WorkingTimeText =>
        $"{WorkingMinutes / 60}h {WorkingMinutes % 60}m";

    public string AdjustmentText =>
        $"Muộn {LateMinutes} · Sớm {EarlyLeaveMinutes} · OT {OvertimeMinutes}";

    public string AttendanceStatusText =>
        AttendanceStatus switch
        {
            "PRESENT" => "Có mặt",
            "LATE" => "Đi muộn",
            "REMOTE" => "Từ xa",
            "ABSENT" => "Vắng mặt",
            "LEAVE" => "Nghỉ phép",
            "HOLIDAY" => "Nghỉ lễ",
            _ => AttendanceStatus
        };

    private static DateTime ConvertToLocal(
        DateTime value)
    {
        return value.Kind switch
        {
            DateTimeKind.Local => value,
            DateTimeKind.Utc => value.ToLocalTime(),
            _ => DateTime.SpecifyKind(
                    value,
                    DateTimeKind.Utc)
                .ToLocalTime()
        };
    }
}

public sealed class AttendanceMonthlySummaryItem
{
    public long EmployeeId { get; init; }

    public string EmployeeCode { get; init; } =
        string.Empty;

    public string FullName { get; init; } =
        string.Empty;

    public string DepartmentName { get; init; } =
        string.Empty;

    public int RecordedDays { get; init; }

    public int PresentDays { get; init; }

    public int LateDays { get; init; }

    public int LeaveDays { get; init; }

    public int AbsentDays { get; init; }

    public int RemoteDays { get; init; }

    public int TotalWorkingMinutes { get; init; }

    public int TotalEarlyLeaveMinutes { get; init; }

    public int TotalOvertimeMinutes { get; init; }

    public string EmployeeDisplayName =>
        $"{EmployeeCode} - {FullName}";

    public string TotalWorkingTimeText =>
        $"{TotalWorkingMinutes / 60}h {TotalWorkingMinutes % 60}m";

    public string TotalOvertimeText =>
        $"{TotalOvertimeMinutes / 60}h {TotalOvertimeMinutes % 60}m";
}

public sealed record AttendanceEmployeeOption(
    long EmployeeId,
    string EmployeeCode,
    string FullName,
    long DepartmentId,
    string DepartmentName,
    string PositionName,
    string EmploymentStatus)
{
    public string DisplayName =>
        $"{EmployeeCode} - {FullName} ({DepartmentName})";
}

public sealed record AttendanceDepartmentFilter(
    string DisplayName,
    long? DepartmentId);

public sealed record AttendanceStatusOption(
    string Code,
    string DisplayName);

public sealed record AttendanceStatusFilter(
    string DisplayName,
    string? Code);

internal sealed record AttendanceInputData(
    long EmployeeId,
    DateOnly WorkDate,
    DateTime? CheckInAtUtc,
    DateTime? CheckOutAtUtc,
    int WorkingMinutes,
    int LateMinutes,
    int EarlyLeaveMinutes,
    int OvertimeMinutes,
    string AttendanceStatus,
    string? Note);