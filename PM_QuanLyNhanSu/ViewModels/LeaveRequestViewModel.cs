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

public sealed class LeaveRequestViewModel : INotifyPropertyChanged
{
    private readonly string _roleCode;
    private readonly long _currentEmployeeId;

    private LeaveRequestRowItem? _selectedRequest;
    private LeaveEmployeeOption? _selectedEmployee;
    private LeaveTypeOption? _selectedLeaveType;
    private LeaveDepartmentFilter? _selectedDepartmentFilter;
    private LeaveTypeFilter? _selectedTypeFilter;
    private LeaveStatusFilter? _selectedStatusFilter;

    private long _editingRequestId;
    private string _searchText = string.Empty;
    private DateTime? _searchFromDate;
    private DateTime? _searchToDate;
    private bool _pendingOnly;
    private DateTime? _startDate;
    private DateTime? _endDate;
    private string _requestedDaysText = string.Empty;
    private string _approvedDaysText = string.Empty;
    private string _reason = string.Empty;
    private string _rejectionReason = string.Empty;
    private int _totalRequests;
    private int _pendingRequests;
    private int _approvedRequests;
    private int _closedRequests;
    private bool _isBusy;
    private string _errorMessage = string.Empty;
    private string _successMessage = string.Empty;

    public LeaveRequestViewModel()
    {
        if (!App.CurrentUser.IsAuthenticated)
        {
            throw new InvalidOperationException("Chưa có tài khoản đăng nhập.");
        }

        _roleCode = App.CurrentUser.RoleCode.Trim().ToUpperInvariant();
        _currentEmployeeId = App.CurrentUser.EmployeeId;

        LeaveTypes = new List<LeaveTypeOption>
        {
            new("ANNUAL", "Nghỉ hằng năm"),
            new("SICK", "Nghỉ bệnh"),
            new("UNPAID", "Nghỉ không lương"),
            new("PERSONAL", "Nghỉ việc riêng")
        };

        TypeFilters = new List<LeaveTypeFilter>
        {
            new("Tất cả loại nghỉ", null),
            new("Nghỉ hằng năm", "ANNUAL"),
            new("Nghỉ bệnh", "SICK"),
            new("Nghỉ không lương", "UNPAID"),
            new("Nghỉ việc riêng", "PERSONAL")
        };

        StatusFilters = new List<LeaveStatusFilter>
        {
            new("Tất cả trạng thái", null),
            new("Chờ duyệt", "PENDING"),
            new("Đã duyệt", "APPROVED"),
            new("Bị từ chối", "REJECTED"),
            new("Đã hủy", "CANCELLED")
        };

        _selectedTypeFilter = TypeFilters[0];
        _selectedStatusFilter = StatusFilters[0];

        SearchCommand = new RelayCommand(async _ => await LoadRequestsAsync());
        ClearSearchCommand = new RelayCommand(async _ => await ClearSearchAsync());
        NewCommand = new RelayCommand(_ => StartNew());
        CalculateDaysCommand = new RelayCommand(_ => CalculateRequestedDays());
        SaveCommand = new RelayCommand(async _ => await SaveRequestAsync());
        CancelEditCommand = new RelayCommand(async _ => await CancelEditAsync());
        ApproveCommand = new RelayCommand(async _ => await ApproveAsync());
        RejectCommand = new RelayCommand(async _ => await RejectAsync());
        CancelRequestCommand = new RelayCommand(async _ => await CancelRequestAsync());
    }

    public ObservableCollection<LeaveRequestRowItem> Requests { get; } = [];
    public ObservableCollection<LeaveEmployeeOption> EmployeeOptions { get; } = [];
    public ObservableCollection<LeaveDepartmentFilter> DepartmentFilters { get; } = [];
    public IReadOnlyList<LeaveTypeOption> LeaveTypes { get; }
    public IReadOnlyList<LeaveTypeFilter> TypeFilters { get; }
    public IReadOnlyList<LeaveStatusFilter> StatusFilters { get; }

    public ICommand SearchCommand { get; }
    public ICommand ClearSearchCommand { get; }
    public ICommand NewCommand { get; }
    public ICommand CalculateDaysCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand CancelEditCommand { get; }
    public ICommand ApproveCommand { get; }
    public ICommand RejectCommand { get; }
    public ICommand CancelRequestCommand { get; }

    public bool CanView => _roleCode is "ADMIN" or "HR" or "MANAGER" or "EMPLOYEE";
    public bool CanManageAll => _roleCode is "ADMIN" or "HR";
    public bool CanCreateRequest => CanView;
    public bool IsManager => _roleCode == "MANAGER";

    public string PermissionText => _roleCode switch
    {
        "ADMIN" => "Quyền hiện tại: Toàn quyền quản lý và duyệt đơn nghỉ phép.",
        "HR" => "Quyền hiện tại: Quản lý và duyệt đơn nghỉ phép toàn hệ thống.",
        "MANAGER" => "Quyền hiện tại: Tạo đơn cá nhân và duyệt đơn của cấp dưới.",
        "EMPLOYEE" => "Quyền hiện tại: Tạo, hủy và xem đơn nghỉ cá nhân.",
        _ => "Tài khoản không có quyền truy cập phân hệ nghỉ phép."
    };

    public string ReadOnlyNoticeText => _roleCode switch
    {
        "MANAGER" => "Bạn chỉ được sửa đơn của mình khi còn PENDING; chỉ duyệt đơn thuộc phạm vi phụ trách.",
        "EMPLOYEE" => "Bạn chỉ được tạo, sửa hoặc hủy đơn cá nhân khi nghiệp vụ cho phép.",
        _ => "Chỉ đơn PENDING mới được sửa nội dung."
    };

    public bool ShowReadOnlyNotice => IsExistingRequest && !CanEditRequest;

    public string SearchText
    {
        get => _searchText;
        set => SetProperty(ref _searchText, value);
    }

    public DateTime? SearchFromDate
    {
        get => _searchFromDate;
        set => SetProperty(ref _searchFromDate, value);
    }

    public DateTime? SearchToDate
    {
        get => _searchToDate;
        set => SetProperty(ref _searchToDate, value);
    }

    public bool PendingOnly
    {
        get => _pendingOnly;
        set => SetProperty(ref _pendingOnly, value);
    }

    public LeaveDepartmentFilter? SelectedDepartmentFilter
    {
        get => _selectedDepartmentFilter;
        set => SetProperty(ref _selectedDepartmentFilter, value);
    }

    public LeaveTypeFilter? SelectedTypeFilter
    {
        get => _selectedTypeFilter;
        set => SetProperty(ref _selectedTypeFilter, value);
    }

    public LeaveStatusFilter? SelectedStatusFilter
    {
        get => _selectedStatusFilter;
        set => SetProperty(ref _selectedStatusFilter, value);
    }

    public LeaveRequestRowItem? SelectedRequest
    {
        get => _selectedRequest;
        set
        {
            if (!SetProperty(ref _selectedRequest, value)) return;
            if (value is not null) ApplySelectedRequest(value);
            NotifyFormStateChanged();
        }
    }

    public LeaveEmployeeOption? SelectedEmployee
    {
        get => _selectedEmployee;
        set => SetProperty(ref _selectedEmployee, value);
    }

    public LeaveTypeOption? SelectedLeaveType
    {
        get => _selectedLeaveType;
        set => SetProperty(ref _selectedLeaveType, value);
    }

    public DateTime? StartDate
    {
        get => _startDate;
        set
        {
            if (SetProperty(ref _startDate, value))
                OnPropertyChanged(nameof(RequestedDaysHint));
        }
    }

    public DateTime? EndDate
    {
        get => _endDate;
        set
        {
            if (SetProperty(ref _endDate, value))
                OnPropertyChanged(nameof(RequestedDaysHint));
        }
    }

    public string RequestedDaysText
    {
        get => _requestedDaysText;
        set => SetProperty(ref _requestedDaysText, value);
    }

    public string ApprovedDaysText
    {
        get => _approvedDaysText;
        set => SetProperty(ref _approvedDaysText, value);
    }

    public string Reason
    {
        get => _reason;
        set => SetProperty(ref _reason, value);
    }

    public string RejectionReason
    {
        get => _rejectionReason;
        set => SetProperty(ref _rejectionReason, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                OnPropertyChanged(nameof(LoadingText));
                NotifyFormStateChanged();
            }
        }
    }

    public bool IsExistingRequest => _editingRequestId > 0;
    public bool IsPending => SelectedRequest?.Status == "PENDING";
    public bool IsOwnSelectedRequest => SelectedRequest?.EmployeeId == _currentEmployeeId;
    public bool CanSelectEmployee => CanManageAll && !IsExistingRequest && !IsBusy;

    public bool CanEditRequest
    {
        get
        {
            if (IsBusy) return false;
            if (!IsExistingRequest) return CanCreateRequest;
            if (!IsPending) return false;
            return CanManageAll || IsOwnSelectedRequest;
        }
    }

    public bool CanReviewSelected
    {
        get
        {
            if (IsBusy || SelectedRequest is null || SelectedRequest.Status != "PENDING" || IsOwnSelectedRequest)
                return false;
            if (CanManageAll) return true;
            if (!IsManager) return false;
            return SelectedRequest.EmployeeManagerId == _currentEmployeeId
                   || SelectedRequest.DepartmentManagerEmployeeId == _currentEmployeeId;
        }
    }

    public bool CanCancelSelected
    {
        get
        {
            if (IsBusy || SelectedRequest is null || SelectedRequest.Status is not ("PENDING" or "APPROVED"))
                return false;
            return CanManageAll || IsOwnSelectedRequest;
        }
    }

    public string FormTitle => IsExistingRequest ? "Chi tiết đơn nghỉ phép" : "Tạo đơn nghỉ phép";
    public string FormDescription => IsExistingRequest
        ? $"{SelectedRequest?.EmployeeDisplayName} · {SelectedRequest?.StatusText}"
        : "Đơn mới được gửi trực tiếp ở trạng thái PENDING.";
    public string SaveButtonText => IsExistingRequest ? "Lưu thay đổi" : "Gửi đơn nghỉ";

    public string RequestedDaysHint
    {
        get
        {
            if (!StartDate.HasValue || !EndDate.HasValue || EndDate.Value.Date < StartDate.Value.Date)
                return "Chọn khoảng ngày hợp lệ; requested_days phải lớn hơn 0.";
            int calendarDays = (EndDate.Value.Date - StartDate.Value.Date).Days + 1;
            return $"Khoảng đã chọn có {calendarDays:N0} ngày theo lịch. Database chưa có lịch làm việc/ngày lễ nên số ngày đề nghị có thể nhỏ hơn khoảng ngày.";
        }
    }

    public string AttendanceIntegrationText =>
        "Khi approved_days bằng toàn bộ số ngày theo lịch, hệ thống tự tạo attendance_status = LEAVE. "
        + "Duyệt một phần không xác định được chính xác ngày nào nên HR phải cập nhật chấm công thủ công.";

    public string ReviewStatusDescription => SelectedRequest is null
        ? "Chưa chọn đơn nghỉ."
        : $"{SelectedRequest.StatusText}. Đề nghị {FormatDays(SelectedRequest.RequestedDays)} ngày; "
          + $"đã duyệt {FormatNullableDays(SelectedRequest.ApprovedDays)}.";

    public string CreatorDisplayText => SelectedRequest?.EmployeeDisplayName ?? "Chưa có dữ liệu";
    public string CreatedAtText => SelectedRequest is null ? "Chưa có dữ liệu" : ToLocalDisplay(SelectedRequest.CreatedAt);
    public string ReviewerDisplayText => SelectedRequest?.ReviewerDisplayName ?? "Chưa được duyệt";
    public string ReviewedAtText => SelectedRequest?.ReviewedAt is DateTime reviewed ? ToLocalDisplay(reviewed) : "Chưa được duyệt";
    public string CancelledAtText => SelectedRequest?.CancelledAt is DateTime cancelled ? ToLocalDisplay(cancelled) : "Chưa hủy";

    public string FinalResultText => SelectedRequest switch
    {
        null => "Chưa chọn đơn nghỉ.",
        { Status: "APPROVED" } request => $"Đã duyệt {FormatNullableDays(request.ApprovedDays)} ngày.",
        { Status: "REJECTED" } request => $"Bị từ chối. Lý do: {request.RejectionReason}",
        { Status: "CANCELLED" } => "Đơn đã được hủy.",
        _ => "Đơn đang chờ xử lý."
    };

    public string TotalRequestsText => _totalRequests.ToString("N0");
    public string PendingRequestsText => _pendingRequests.ToString("N0");
    public string ApprovedRequestsText => _approvedRequests.ToString("N0");
    public string ClosedRequestsText => _closedRequests.ToString("N0");
    public string RequestCountText => $"{Requests.Count:N0} đơn";
    public string LoadingText => IsBusy ? "Đang xử lý dữ liệu..." : $"Đang hiển thị {Requests.Count:N0} đơn nghỉ.";

    public string ErrorMessage
    {
        get => _errorMessage;
        private set
        {
            if (SetProperty(ref _errorMessage, value)) OnPropertyChanged(nameof(HasError));
        }
    }
    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public string SuccessMessage
    {
        get => _successMessage;
        private set
        {
            if (SetProperty(ref _successMessage, value)) OnPropertyChanged(nameof(HasSuccess));
        }
    }
    public bool HasSuccess => !string.IsNullOrWhiteSpace(SuccessMessage);

    public async Task LoadAsync()
    {
        if (!CanView)
        {
            ErrorMessage = "Tài khoản hiện tại không có quyền truy cập nghỉ phép.";
            return;
        }
        await LoadLookupDataAsync();
        await LoadRequestsAsync();
    }

    private async Task LoadLookupDataAsync()
    {
        await using QuanLyNhanSuContext context = App.CreateDbContext();

        IQueryable<Employee> employeeQuery = context.Employees
            .AsNoTracking()
            .Where(employee => employee.EmploymentStatus != "RESIGNED");

        if (!CanManageAll)
            employeeQuery = employeeQuery.Where(employee => employee.EmployeeId == _currentEmployeeId);

        List<LeaveEmployeeOption> employees = await employeeQuery
            .OrderBy(employee => employee.FullName)
            .Select(employee => new LeaveEmployeeOption(
                employee.EmployeeId,
                employee.EmployeeCode,
                employee.FullName,
                employee.DepartmentId,
                employee.DepartmentNavigation.DepartmentName,
                employee.ManagerId,
                employee.EmploymentStatus))
            .ToListAsync();

        EmployeeOptions.Clear();
        foreach (LeaveEmployeeOption employee in employees) EmployeeOptions.Add(employee);

        List<LeaveDepartmentFilter> departments = await context.Departments
            .AsNoTracking()
            .OrderBy(department => department.DepartmentName)
            .Select(department => new LeaveDepartmentFilter(department.DepartmentName, department.DepartmentId))
            .ToListAsync();

        DepartmentFilters.Clear();
        DepartmentFilters.Add(new LeaveDepartmentFilter("Tất cả phòng ban", null));
        foreach (LeaveDepartmentFilter department in departments) DepartmentFilters.Add(department);
        SelectedDepartmentFilter = DepartmentFilters[0];
    }

    private async Task LoadRequestsAsync(long? selectRequestId = null)
    {
        if (IsBusy) return;
        IsBusy = true;
        ClearMessages();

        try
        {
            await using QuanLyNhanSuContext context = App.CreateDbContext();
            IQueryable<Leaverequest> scopedQuery = ApplyRoleScope(context.Leaverequests.AsNoTracking());
            await LoadSummaryAsync(scopedQuery);
            IQueryable<Leaverequest> query = scopedQuery;

            string keyword = SearchText.Trim();
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                string pattern = $"%{keyword}%";
                query = query.Where(request =>
                    EF.Functions.ILike(request.Employee.EmployeeCode, pattern)
                    || EF.Functions.ILike(request.Employee.FullName, pattern)
                    || EF.Functions.ILike(request.Employee.DepartmentNavigation.DepartmentName, pattern)
                    || EF.Functions.ILike(request.Reason, pattern)
                    || (request.ReviewedByNavigation != null
                        && EF.Functions.ILike(request.ReviewedByNavigation.FullName, pattern)));
            }

            if (SelectedDepartmentFilter?.DepartmentId is long departmentId)
                query = query.Where(request => request.Employee.DepartmentId == departmentId);
            if (SelectedTypeFilter?.Code is string typeCode)
                query = query.Where(request => request.LeaveType == typeCode);
            if (PendingOnly)
                query = query.Where(request => request.LeaveRequestStatus == "PENDING");
            else if (SelectedStatusFilter?.Code is string statusCode)
                query = query.Where(request => request.LeaveRequestStatus == statusCode);

            DateOnly? fromDate = SearchFromDate.HasValue ? DateOnly.FromDateTime(SearchFromDate.Value) : null;
            DateOnly? toDate = SearchToDate.HasValue ? DateOnly.FromDateTime(SearchToDate.Value) : null;
            if (fromDate.HasValue) query = query.Where(request => request.EndDate >= fromDate.Value);
            if (toDate.HasValue) query = query.Where(request => request.StartDate <= toDate.Value);

            List<LeaveRequestRowItem> rows = await query
                .OrderBy(request => request.LeaveRequestStatus != "PENDING")
                .ThenByDescending(request => request.CreatedAt)
                .Select(request => new LeaveRequestRowItem
                {
                    LeaveRequestId = request.LeaveRequestId,
                    EmployeeId = request.EmployeeId,
                    EmployeeCode = request.Employee.EmployeeCode,
                    EmployeeFullName = request.Employee.FullName,
                    EmployeeDisplayName = request.Employee.EmployeeCode + " - " + request.Employee.FullName,
                    DepartmentId = request.Employee.DepartmentId,
                    DepartmentName = request.Employee.DepartmentNavigation.DepartmentName,
                    EmployeeManagerId = request.Employee.ManagerId,
                    DepartmentManagerEmployeeId = request.Employee.DepartmentNavigation.ManagerEmployeeId,
                    LeaveType = request.LeaveType,
                    StartDate = request.StartDate,
                    EndDate = request.EndDate,
                    RequestedDays = request.RequestedDays,
                    ApprovedDays = request.ApprovedDays,
                    Reason = request.Reason,
                    Status = request.LeaveRequestStatus,
                    ReviewedBy = request.ReviewedBy,
                    ReviewerDisplayName = request.ReviewedByNavigation == null
                        ? "Chưa duyệt"
                        : request.ReviewedByNavigation.EmployeeCode + " - " + request.ReviewedByNavigation.FullName,
                    ReviewedAt = request.ReviewedAt,
                    RejectionReason = request.RejectionReason,
                    CancelledAt = request.CancelledAt,
                    CreatedAt = request.CreatedAt,
                    UpdatedAt = request.UpdatedAt
                })
                .ToListAsync();

            foreach (LeaveRequestRowItem row in rows) ApplyRowAppearance(row);
            Requests.Clear();
            foreach (LeaveRequestRowItem row in rows) Requests.Add(row);
            NotifyCountProperties();

            if (selectRequestId.HasValue)
                SelectedRequest = Requests.FirstOrDefault(request => request.LeaveRequestId == selectRequestId.Value);
            else if (SelectedRequest is not null)
                SelectedRequest = Requests.FirstOrDefault(request => request.LeaveRequestId == SelectedRequest.LeaveRequestId);
            else
                SelectedRequest = Requests.FirstOrDefault();
        }
        catch (Exception exception)
        {
            ErrorMessage = "Không thể tải danh sách đơn nghỉ.\n" + GetReadableExceptionMessage(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private IQueryable<Leaverequest> ApplyRoleScope(IQueryable<Leaverequest> query) => _roleCode switch
    {
        "ADMIN" or "HR" => query,
        "MANAGER" => query.Where(request =>
            request.EmployeeId == _currentEmployeeId
            || request.Employee.ManagerId == _currentEmployeeId
            || request.Employee.DepartmentNavigation.ManagerEmployeeId == _currentEmployeeId),
        "EMPLOYEE" => query.Where(request => request.EmployeeId == _currentEmployeeId),
        _ => query.Where(_ => false)
    };

    private async Task LoadSummaryAsync(IQueryable<Leaverequest> query)
    {
        _totalRequests = await query.CountAsync();
        _pendingRequests = await query.CountAsync(request => request.LeaveRequestStatus == "PENDING");
        _approvedRequests = await query.CountAsync(request => request.LeaveRequestStatus == "APPROVED");
        _closedRequests = await query.CountAsync(request =>
            request.LeaveRequestStatus == "REJECTED" || request.LeaveRequestStatus == "CANCELLED");

        OnPropertyChanged(nameof(TotalRequestsText));
        OnPropertyChanged(nameof(PendingRequestsText));
        OnPropertyChanged(nameof(ApprovedRequestsText));
        OnPropertyChanged(nameof(ClosedRequestsText));
    }

    private async Task ClearSearchAsync()
    {
        SearchText = string.Empty;
        SearchFromDate = null;
        SearchToDate = null;
        PendingOnly = false;
        SelectedDepartmentFilter = DepartmentFilters.FirstOrDefault();
        SelectedTypeFilter = TypeFilters[0];
        SelectedStatusFilter = StatusFilters[0];
        await LoadRequestsAsync();
    }

    private void StartNew()
    {
        if (!CanCreateRequest) return;
        SelectedRequest = null;
        _editingRequestId = 0;
        SelectedEmployee = CanManageAll
            ? null
            : EmployeeOptions.FirstOrDefault(employee => employee.EmployeeId == _currentEmployeeId);
        SelectedLeaveType = LeaveTypes[0];
        StartDate = DateTime.Today.AddDays(1);
        EndDate = DateTime.Today.AddDays(1);
        RequestedDaysText = "1";
        ApprovedDaysText = string.Empty;
        Reason = string.Empty;
        RejectionReason = string.Empty;
        ClearMessages();
        NotifyFormStateChanged();
    }

    private void CalculateRequestedDays()
    {
        ClearMessages();
        if (!StartDate.HasValue || !EndDate.HasValue)
        {
            ErrorMessage = "Vui lòng chọn ngày bắt đầu và ngày kết thúc.";
            return;
        }
        int days = (EndDate.Value.Date - StartDate.Value.Date).Days + 1;
        if (days <= 0)
        {
            ErrorMessage = "Ngày kết thúc không được trước ngày bắt đầu.";
            return;
        }
        RequestedDaysText = days.ToString(CultureInfo.CurrentCulture);
    }

    private void ApplySelectedRequest(LeaveRequestRowItem request)
    {
        _editingRequestId = request.LeaveRequestId;
        LeaveEmployeeOption? employeeOption =
            EmployeeOptions.FirstOrDefault(employee =>
                employee.EmployeeId == request.EmployeeId);

        if (employeeOption is null)
        {
            employeeOption = new LeaveEmployeeOption(
                request.EmployeeId,
                request.EmployeeCode,
                request.EmployeeFullName,
                request.DepartmentId,
                request.DepartmentName,
                request.EmployeeManagerId,
                "RESIGNED");

            EmployeeOptions.Add(employeeOption);
        }

        SelectedEmployee = employeeOption;
        SelectedLeaveType = LeaveTypes.FirstOrDefault(type => type.Code == request.LeaveType);
        StartDate = request.StartDate.ToDateTime(TimeOnly.MinValue);
        EndDate = request.EndDate.ToDateTime(TimeOnly.MinValue);
        RequestedDaysText = request.RequestedDays.ToString("0.##", CultureInfo.CurrentCulture);
        ApprovedDaysText = request.ApprovedDays?.ToString("0.##", CultureInfo.CurrentCulture)
            ?? request.RequestedDays.ToString("0.##", CultureInfo.CurrentCulture);
        Reason = request.Reason;
        RejectionReason = request.RejectionReason ?? string.Empty;
        ClearMessages();
        NotifyFormStateChanged();
    }

    private async Task CancelEditAsync()
    {
        ClearMessages();
        if (SelectedRequest is not null)
            ApplySelectedRequest(SelectedRequest);
        else
            StartNew();
        await Task.CompletedTask;
    }

    private async Task SaveRequestAsync()
    {
        if (!CanEditRequest || IsBusy) return;
        IsBusy = true;
        ClearMessages();

        try
        {
            await using QuanLyNhanSuContext context = App.CreateDbContext();
            LeaveRequestInputData? input = await ValidateAndBuildInputAsync(context);
            if (input is null) return;

            bool wasExisting = IsExistingRequest;
            Leaverequest request;

            if (wasExisting)
            {
                request = await context.Leaverequests.SingleOrDefaultAsync(item => item.LeaveRequestId == _editingRequestId)
                    ?? throw new InvalidOperationException("Đơn nghỉ cần cập nhật không còn tồn tại.");
                if (request.LeaveRequestStatus != "PENDING")
                    throw new InvalidOperationException("Chỉ đơn PENDING mới được sửa nội dung.");
                if (!CanManageAll && request.EmployeeId != _currentEmployeeId)
                    throw new UnauthorizedAccessException("Bạn không có quyền sửa đơn nghỉ này.");
            }
            else
            {
                request = new Leaverequest { LeaveRequestStatus = "PENDING" };
                context.Leaverequests.Add(request);
            }

            request.EmployeeId = input.EmployeeId;
            request.LeaveType = input.LeaveType;
            request.StartDate = input.StartDate;
            request.EndDate = input.EndDate;
            request.RequestedDays = input.RequestedDays;
            request.Reason = input.Reason;
            request.LeaveRequestStatus = "PENDING";
            request.ApprovedDays = null;
            request.ReviewedBy = null;
            request.ReviewedAt = null;
            request.RejectionReason = null!;
            request.CancelledAt = null;

            await context.SaveChangesAsync();
            long requestId = request.LeaveRequestId;
            IsBusy = false;
            await LoadRequestsAsync(requestId);
            SuccessMessage = wasExisting
                ? "Cập nhật đơn nghỉ thành công."
                : "Gửi đơn nghỉ thành công; trạng thái hiện tại là PENDING.";
        }
        catch (Exception exception)
        {
            ErrorMessage = "Không thể lưu đơn nghỉ.\n" + GetReadableExceptionMessage(exception);
        }
        finally
        {
            IsBusy = false;
            NotifyFormStateChanged();
        }
    }

    private async Task ApproveAsync()
    {
        if (!CanReviewSelected || SelectedRequest is null || IsBusy) return;

        if (!TryParseDecimal(ApprovedDaysText, out decimal approvedDays)
            || approvedDays <= 0
            || approvedDays > SelectedRequest.RequestedDays)
        {
            ErrorMessage = "Số ngày duyệt phải lớn hơn 0 và không vượt quá số ngày đề nghị.";
            return;
        }

        string approvalKind = approvedDays < SelectedRequest.RequestedDays ? "duyệt một phần" : "duyệt";
        MessageBoxResult confirmation = MessageBox.Show(
            $"Xác nhận {approvalKind} đơn nghỉ của {SelectedRequest.EmployeeDisplayName}?\n\n"
            + $"Số ngày được duyệt: {FormatDays(approvedDays)}.",
            "Xác nhận duyệt đơn",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);
        if (confirmation != MessageBoxResult.Yes) return;

        IsBusy = true;
        ClearMessages();
        try
        {
            await using QuanLyNhanSuContext context = App.CreateDbContext();
            Leaverequest request = await context.Leaverequests
                .SingleOrDefaultAsync(item => item.LeaveRequestId == SelectedRequest.LeaveRequestId)
                ?? throw new InvalidOperationException("Đơn nghỉ không còn tồn tại.");

            await EnsureMayReviewAsync(context, request);
            if (request.LeaveRequestStatus != "PENDING")
                throw new InvalidOperationException("Đơn nghỉ đã được xử lý bởi người khác.");

            request.LeaveRequestStatus = "APPROVED";
            request.ApprovedDays = approvedDays;
            request.ReviewedBy = _currentEmployeeId;
            request.ReviewedAt = DateTime.UtcNow;
            request.RejectionReason = null!;
            request.CancelledAt = null;

            LeaveAttendanceSyncResult syncResult = await LeaveAttendanceSynchronizer
                .ApplyApprovedLeaveAsync(context, request, approvedDays);

            await context.SaveChangesAsync();
            long requestId = request.LeaveRequestId;
            IsBusy = false;
            await LoadRequestsAsync(requestId);
            SuccessMessage = approvedDays < request.RequestedDays
                ? "Đã duyệt một phần đơn nghỉ. " + syncResult.Message
                : "Đã duyệt đơn nghỉ. " + syncResult.Message;
        }
        catch (Exception exception)
        {
            ErrorMessage = "Không thể duyệt đơn nghỉ.\n" + GetReadableExceptionMessage(exception);
        }
        finally
        {
            IsBusy = false;
            NotifyFormStateChanged();
        }
    }

    private async Task RejectAsync()
    {
        if (!CanReviewSelected || SelectedRequest is null || IsBusy) return;
        string rejectionReason = RejectionReason.Trim();
        if (string.IsNullOrWhiteSpace(rejectionReason))
        {
            ErrorMessage = "Vui lòng nhập lý do từ chối.";
            return;
        }

        MessageBoxResult confirmation = MessageBox.Show(
            $"Từ chối đơn nghỉ của {SelectedRequest.EmployeeDisplayName}?",
            "Xác nhận từ chối",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (confirmation != MessageBoxResult.Yes) return;

        IsBusy = true;
        ClearMessages();
        try
        {
            await using QuanLyNhanSuContext context = App.CreateDbContext();
            Leaverequest request = await context.Leaverequests
                .SingleOrDefaultAsync(item => item.LeaveRequestId == SelectedRequest.LeaveRequestId)
                ?? throw new InvalidOperationException("Đơn nghỉ không còn tồn tại.");

            await EnsureMayReviewAsync(context, request);
            if (request.LeaveRequestStatus != "PENDING")
                throw new InvalidOperationException("Đơn nghỉ đã được xử lý bởi người khác.");

            request.LeaveRequestStatus = "REJECTED";
            request.ApprovedDays = null;
            request.ReviewedBy = _currentEmployeeId;
            request.ReviewedAt = DateTime.UtcNow;
            request.RejectionReason = rejectionReason;
            request.CancelledAt = null;

            await context.SaveChangesAsync();
            long requestId = request.LeaveRequestId;
            IsBusy = false;
            await LoadRequestsAsync(requestId);
            SuccessMessage = "Đã từ chối đơn nghỉ và lưu lý do xử lý.";
        }
        catch (Exception exception)
        {
            ErrorMessage = "Không thể từ chối đơn nghỉ.\n" + GetReadableExceptionMessage(exception);
        }
        finally
        {
            IsBusy = false;
            NotifyFormStateChanged();
        }
    }

    private async Task CancelRequestAsync()
    {
        if (!CanCancelSelected || SelectedRequest is null || IsBusy) return;
        MessageBoxResult confirmation = MessageBox.Show(
            $"Hủy đơn nghỉ của {SelectedRequest.EmployeeDisplayName}?\n\nĐơn không bị xóa mà chuyển sang CANCELLED.",
            "Xác nhận hủy đơn",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (confirmation != MessageBoxResult.Yes) return;

        IsBusy = true;
        ClearMessages();
        try
        {
            await using QuanLyNhanSuContext context = App.CreateDbContext();
            Leaverequest request = await context.Leaverequests
                .SingleOrDefaultAsync(item => item.LeaveRequestId == SelectedRequest.LeaveRequestId)
                ?? throw new InvalidOperationException("Đơn nghỉ không còn tồn tại.");

            if (!CanManageAll && request.EmployeeId != _currentEmployeeId)
                throw new UnauthorizedAccessException("Bạn không có quyền hủy đơn nghỉ này.");
            if (request.LeaveRequestStatus is not ("PENDING" or "APPROVED"))
                throw new InvalidOperationException("Chỉ đơn PENDING hoặc APPROVED mới được hủy.");

            LeaveAttendanceSyncResult? syncResult = null;
            if (request.LeaveRequestStatus == "APPROVED")
                syncResult = await LeaveAttendanceSynchronizer.RemoveCancelledApprovedLeaveAsync(context, request);

            request.LeaveRequestStatus = "CANCELLED";
            request.CancelledAt = DateTime.UtcNow;
            request.RejectionReason = null!;

            await context.SaveChangesAsync();
            long requestId = request.LeaveRequestId;
            IsBusy = false;
            await LoadRequestsAsync(requestId);
            SuccessMessage = syncResult is null
                ? "Đã hủy đơn nghỉ đang chờ duyệt."
                : "Đã hủy đơn nghỉ đã duyệt. " + syncResult.Message;
        }
        catch (Exception exception)
        {
            ErrorMessage = "Không thể hủy đơn nghỉ.\n" + GetReadableExceptionMessage(exception);
        }
        finally
        {
            IsBusy = false;
            NotifyFormStateChanged();
        }
    }

    private async Task<LeaveRequestInputData?> ValidateAndBuildInputAsync(QuanLyNhanSuContext context)
    {
        List<string> errors = [];
        if (SelectedEmployee is null) errors.Add("Vui lòng chọn nhân viên.");
        else if (!IsExistingRequest && SelectedEmployee.EmploymentStatus == "RESIGNED")
            errors.Add("Nhân viên đã nghỉ việc không thể tạo đơn nghỉ mới.");
        if (SelectedLeaveType is null) errors.Add("Vui lòng chọn loại nghỉ.");
        if (!StartDate.HasValue) errors.Add("Vui lòng chọn ngày bắt đầu.");
        if (!EndDate.HasValue) errors.Add("Vui lòng chọn ngày kết thúc.");

        DateOnly? startDate = StartDate.HasValue ? DateOnly.FromDateTime(StartDate.Value) : null;
        DateOnly? endDate = EndDate.HasValue ? DateOnly.FromDateTime(EndDate.Value) : null;
        int calendarDays = 0;
        if (startDate.HasValue && endDate.HasValue)
        {
            calendarDays = endDate.Value.DayNumber - startDate.Value.DayNumber + 1;
            if (calendarDays <= 0) errors.Add("Ngày kết thúc không được trước ngày bắt đầu.");
        }

        bool parsedRequestedDays = TryParseDecimal(RequestedDaysText, out decimal requestedDays);
        if (!parsedRequestedDays || requestedDays <= 0)
            errors.Add("Số ngày đề nghị phải là số lớn hơn 0.");
        else if (calendarDays > 0 && requestedDays > calendarDays)
            errors.Add("Số ngày đề nghị không được vượt quá số ngày trong khoảng đã chọn.");

        string reason = Reason.Trim();
        if (string.IsNullOrWhiteSpace(reason)) errors.Add("Lý do nghỉ không được để trống.");

        if (SelectedEmployee is not null && startDate.HasValue && endDate.HasValue && calendarDays > 0)
        {
            long currentRequestId = _editingRequestId;
            bool overlaps = await context.Leaverequests.AsNoTracking().AnyAsync(request =>
                request.LeaveRequestId != currentRequestId
                && request.EmployeeId == SelectedEmployee.EmployeeId
                && (request.LeaveRequestStatus == "PENDING" || request.LeaveRequestStatus == "APPROVED")
                && request.StartDate <= endDate.Value
                && request.EndDate >= startDate.Value);
            if (overlaps) errors.Add("Nhân viên đã có đơn PENDING hoặc APPROVED giao với khoảng ngày này.");
        }

        if (errors.Count > 0)
        {
            ErrorMessage = string.Join(Environment.NewLine, errors.Select(error => "• " + error));
            return null;
        }

        return new LeaveRequestInputData(
            SelectedEmployee!.EmployeeId,
            SelectedLeaveType!.Code,
            startDate!.Value,
            endDate!.Value,
            requestedDays,
            reason);
    }

    private async Task EnsureMayReviewAsync(QuanLyNhanSuContext context, Leaverequest request)
    {
        if (request.EmployeeId == _currentEmployeeId)
            throw new InvalidOperationException("Người tạo không được tự duyệt đơn của chính mình.");
        if (CanManageAll) return;
        if (!IsManager)
            throw new UnauthorizedAccessException("Tài khoản hiện tại không có quyền duyệt đơn.");

        bool inScope = await context.Employees.AsNoTracking().AnyAsync(employee =>
            employee.EmployeeId == request.EmployeeId
            && (employee.ManagerId == _currentEmployeeId
                || employee.DepartmentNavigation.ManagerEmployeeId == _currentEmployeeId));
        if (!inScope)
            throw new UnauthorizedAccessException("Đơn nghỉ không thuộc cấp dưới hoặc phòng ban bạn phụ trách.");
    }

    private static void ApplyRowAppearance(LeaveRequestRowItem row)
    {
        (row.StatusForeground, row.StatusBackground) = row.Status switch
        {
            "PENDING" => (CreateBrush("#B54708"), CreateBrush("#FEF0C7")),
            "APPROVED" => (CreateBrush("#027A48"), CreateBrush("#D1FADF")),
            "REJECTED" => (CreateBrush("#B42318"), CreateBrush("#FEE4E2")),
            "CANCELLED" => (CreateBrush("#475467"), CreateBrush("#F2F4F7")),
            _ => (CreateBrush("#475467"), CreateBrush("#F2F4F7"))
        };
    }

    private void NotifyCountProperties()
    {
        OnPropertyChanged(nameof(RequestCountText));
        OnPropertyChanged(nameof(LoadingText));
    }

    private void NotifyFormStateChanged()
    {
        OnPropertyChanged(nameof(IsExistingRequest));
        OnPropertyChanged(nameof(IsPending));
        OnPropertyChanged(nameof(IsOwnSelectedRequest));
        OnPropertyChanged(nameof(CanSelectEmployee));
        OnPropertyChanged(nameof(CanEditRequest));
        OnPropertyChanged(nameof(CanReviewSelected));
        OnPropertyChanged(nameof(CanCancelSelected));
        OnPropertyChanged(nameof(ShowReadOnlyNotice));
        OnPropertyChanged(nameof(FormTitle));
        OnPropertyChanged(nameof(FormDescription));
        OnPropertyChanged(nameof(SaveButtonText));
        OnPropertyChanged(nameof(ReviewStatusDescription));
        OnPropertyChanged(nameof(CreatorDisplayText));
        OnPropertyChanged(nameof(CreatedAtText));
        OnPropertyChanged(nameof(ReviewerDisplayText));
        OnPropertyChanged(nameof(ReviewedAtText));
        OnPropertyChanged(nameof(CancelledAtText));
        OnPropertyChanged(nameof(FinalResultText));
    }

    private void ClearMessages()
    {
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;
    }

    private static bool TryParseDecimal(string? value, out decimal result) =>
        decimal.TryParse(value, NumberStyles.Number, CultureInfo.CurrentCulture, out result)
        || decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out result);

    private static string FormatDays(decimal value) => value.ToString("0.##", CultureInfo.CurrentCulture);
    private static string FormatNullableDays(decimal? value) => value.HasValue ? FormatDays(value.Value) : "chưa có";

    private static string ToLocalDisplay(DateTime value)
    {
        DateTime local = value.Kind switch
        {
            DateTimeKind.Utc => value.ToLocalTime(),
            DateTimeKind.Local => value,
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc).ToLocalTime()
        };
        return local.ToString("dd/MM/yyyy HH:mm");
    }

    private static string GetReadableExceptionMessage(Exception exception) =>
        exception.GetBaseException().Message;

    private static Brush CreateBrush(string color) =>
        new BrushConverter().ConvertFromString(color) as Brush ?? Brushes.SteelBlue;

    public event PropertyChangedEventHandler? PropertyChanged;

    private bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}

public sealed class LeaveRequestRowItem
{
    public long LeaveRequestId { get; init; }
    public long EmployeeId { get; init; }
    public string EmployeeCode { get; init; } = string.Empty;
    public string EmployeeFullName { get; init; } = string.Empty;
    public string EmployeeDisplayName { get; init; } = string.Empty;
    public long DepartmentId { get; init; }
    public string DepartmentName { get; init; } = string.Empty;
    public long? EmployeeManagerId { get; init; }
    public long? DepartmentManagerEmployeeId { get; init; }
    public string LeaveType { get; init; } = string.Empty;
    public DateOnly StartDate { get; init; }
    public DateOnly EndDate { get; init; }
    public decimal RequestedDays { get; init; }
    public decimal? ApprovedDays { get; init; }
    public string Reason { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public long? ReviewedBy { get; init; }
    public string ReviewerDisplayName { get; init; } = string.Empty;
    public DateTime? ReviewedAt { get; init; }
    public string? RejectionReason { get; init; }
    public DateTime? CancelledAt { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }
    public Brush StatusForeground { get; set; } = Brushes.SteelBlue;
    public Brush StatusBackground { get; set; } = Brushes.Transparent;

    public string LeaveTypeText => LeaveType switch
    {
        "ANNUAL" => "Nghỉ năm",
        "SICK" => "Nghỉ bệnh",
        "UNPAID" => "Không lương",
        "PERSONAL" => "Việc riêng",
        _ => LeaveType
    };

    public string StatusText => Status switch
    {
        "PENDING" => "Chờ duyệt",
        "APPROVED" => "Đã duyệt",
        "REJECTED" => "Từ chối",
        "CANCELLED" => "Đã hủy",
        _ => Status
    };

    public string LeavePeriodText => $"{StartDate:dd/MM/yyyy} - {EndDate:dd/MM/yyyy}";
    public string DaysText => ApprovedDays.HasValue
        ? $"{RequestedDays:0.##} / {ApprovedDays.Value:0.##}"
        : $"{RequestedDays:0.##} / --";
}

public sealed record LeaveEmployeeOption(
    long EmployeeId,
    string EmployeeCode,
    string FullName,
    long DepartmentId,
    string DepartmentName,
    long? ManagerId,
    string EmploymentStatus)
{
    public string DisplayName => $"{EmployeeCode} - {FullName} ({DepartmentName})";
}

public sealed record LeaveTypeOption(string Code, string DisplayName);
public sealed record LeaveDepartmentFilter(string DisplayName, long? DepartmentId);
public sealed record LeaveTypeFilter(string DisplayName, string? Code);
public sealed record LeaveStatusFilter(string DisplayName, string? Code);

internal sealed record LeaveRequestInputData(
    long EmployeeId,
    string LeaveType,
    DateOnly StartDate,
    DateOnly EndDate,
    decimal RequestedDays,
    string Reason);