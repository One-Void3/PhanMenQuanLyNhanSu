using PM_QuanLyNhanSu.Commands;
using PM_QuanLyNhanSu.Models.Reports;
using PM_QuanLyNhanSu.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PM_QuanLyNhanSu.ViewModels;

public sealed class DepartmentSalaryReportViewModel :
    INotifyPropertyChanged
{
    private readonly string _roleCode;
    private readonly long _currentEmployeeId;
    private readonly DepartmentSalaryReportService _reportService =
        new();

    private DateTime? _selectedMonth;
    private DepartmentSalaryFilterOption? _selectedDepartmentFilter;
    private DepartmentSalarySummaryRow? _selectedDepartmentSummary;
    private bool _includeDraft;
    private bool _isBusy;
    private bool _isLoadingDetails;
    private int _detailRequestVersion;

    private int _departmentCount;
    private int _employeeCount;
    private int _draftCount;
    private int _approvedCount;
    private int _paidCount;
    private decimal _totalBasicSalary;
    private decimal _totalAllowance;
    private decimal _totalOvertimePay;
    private decimal _totalReward;
    private decimal _totalGrossSalary;
    private decimal _totalDeduction;
    private decimal _totalNetSalary;

    private string _errorMessage =
        string.Empty;

    private string _successMessage =
        string.Empty;

    public DepartmentSalaryReportViewModel()
    {
        if (!App.CurrentUser.IsAuthenticated)
        {
            throw new InvalidOperationException(
                "Chưa có tài khoản đăng nhập.");
        }

        _roleCode =
            App.CurrentUser.RoleCode
                .Trim()
                .ToUpperInvariant();

        _currentEmployeeId =
            App.CurrentUser.EmployeeId;

        if (!CanAccessReport)
        {
            throw new UnauthorizedAccessException(
                "Tài khoản hiện tại không được truy cập thống kê lương theo phòng ban.");
        }

        _selectedMonth =
            new DateTime(
                DateTime.Today.Year,
                DateTime.Today.Month,
                1);

        LoadReportCommand =
            new RelayCommand(
                async _ => await LoadReportAsync());

        ClearFilterCommand =
            new RelayCommand(
                async _ => await ClearFilterAsync());

        ReloadCommand =
            new RelayCommand(
                async _ => await LoadAsync());
    }

    public ObservableCollection<DepartmentSalaryFilterOption>
        DepartmentFilters
    { get; } =
        [];

    public ObservableCollection<DepartmentSalarySummaryRow>
        DepartmentSummaries
    { get; } =
        [];

    public ObservableCollection<DepartmentSalaryEmployeeRow>
        EmployeeDetails
    { get; } =
        [];

    public ICommand LoadReportCommand { get; }

    public ICommand ClearFilterCommand { get; }

    public ICommand ReloadCommand { get; }

    public bool CanAccessReport =>
        _roleCode is
            "ADMIN"
            or "HR"
            or "MANAGER";

    public bool CanViewEmployeeDetails =>
        _roleCode is "ADMIN" or "HR";

    public bool CanIncludeDraft =>
        _roleCode is "ADMIN" or "HR";

    public bool IsManagerSummaryOnly =>
        _roleCode == "MANAGER";

    public string PermissionText =>
        _roleCode switch
        {
            "ADMIN" =>
                "Quyền hiện tại: Xem tổng hợp mọi phòng ban và chi tiết lương từng nhân viên.",

            "HR" =>
                "Quyền hiện tại: Xem tổng hợp mọi phòng ban và chi tiết lương từng nhân viên.",

            "MANAGER" =>
                "Quyền hiện tại: Chỉ xem tổng lương phòng ban mà bạn trực tiếp phụ trách; không xem lương từng người.",

            _ =>
                "Không có quyền truy cập."
        };

    public DateTime? SelectedMonth
    {
        get => _selectedMonth;
        set
        {
            if (SetProperty(
                    ref _selectedMonth,
                    value))
            {
                OnPropertyChanged(
                    nameof(SelectedMonthText));

                OnPropertyChanged(
                    nameof(StatusScopeText));
            }
        }
    }

    public string SelectedMonthText =>
        SelectedMonth.HasValue
            ? SelectedMonth.Value.ToString(
                "MM/yyyy",
                CultureInfo.CurrentCulture)
            : "Chưa chọn tháng";

    public DepartmentSalaryFilterOption?
        SelectedDepartmentFilter
    {
        get => _selectedDepartmentFilter;
        set
        {
            if (SetProperty(
                    ref _selectedDepartmentFilter,
                    value))
            {
                OnPropertyChanged(
                    nameof(FilterScopeText));
            }
        }
    }

    public DepartmentSalarySummaryRow?
        SelectedDepartmentSummary
    {
        get => _selectedDepartmentSummary;
        set
        {
            if (!SetProperty(
                    ref _selectedDepartmentSummary,
                    value))
            {
                return;
            }

            OnPropertyChanged(
                nameof(SelectedDepartmentTitle));

            OnPropertyChanged(
                nameof(SelectedDepartmentDescription));

            if (CanViewEmployeeDetails)
            {
                _ = LoadSelectedDepartmentDetailsAsync(
                    value?.DepartmentId);
            }
            else
            {
                EmployeeDetails.Clear();

                OnPropertyChanged(
                    nameof(EmployeeDetailCountText));
            }
        }
    }

    public bool IncludeDraft
    {
        get => _includeDraft;
        set
        {
            bool normalizedValue =
                CanIncludeDraft && value;

            if (SetProperty(
                    ref _includeDraft,
                    normalizedValue))
            {
                OnPropertyChanged(
                    nameof(StatusScopeText));
            }
        }
    }

    public string FilterScopeText =>
        SelectedDepartmentFilter?.DepartmentId is long
            ? $"Phạm vi: {SelectedDepartmentFilter.DisplayName}"
            : IsManagerSummaryOnly
                ? "Phạm vi: Tất cả phòng ban bạn đang làm trưởng phòng"
                : "Phạm vi: Tất cả phòng ban";

    public string StatusScopeText =>
        IncludeDraft
            ? $"Kỳ {SelectedMonthText}: tính DRAFT, APPROVED và PAID; loại CANCELLED."
            : $"Kỳ {SelectedMonthText}: chỉ tính APPROVED và PAID.";

    public string ManagerPrivacyNotice =>
        "MANAGER chỉ được xem số tổng hợp của phòng ban mà mình là trưởng phòng "
        + "(department.manager_employee_id). Danh sách và mức lương từng nhân viên được ẩn.";

    public string SelectedDepartmentTitle =>
        SelectedDepartmentSummary is null
            ? "Chi tiết lương nhân viên"
            : $"Chi tiết {SelectedDepartmentSummary.DepartmentName}";

    public string SelectedDepartmentDescription =>
        SelectedDepartmentSummary is null
            ? "Chọn một phòng ban trong bảng tổng hợp."
            : $"Kỳ {SelectedMonthText} · "
              + $"{SelectedDepartmentSummary.EmployeeCount:N0} bảng lương · "
              + $"Thực nhận {SelectedDepartmentSummary.NetSalaryText}";

    public string EmployeeDetailCountText =>
        IsLoadingDetails
            ? "Đang tải chi tiết..."
            : $"{EmployeeDetails.Count:N0} nhân viên";

    public string DepartmentCountText =>
        _departmentCount.ToString("N0");

    public string EmployeeCountText =>
        _employeeCount.ToString("N0");

    public string DraftCountText =>
        _draftCount.ToString("N0");

    public string ApprovedCountText =>
        _approvedCount.ToString("N0");

    public string PaidCountText =>
        _paidCount.ToString("N0");

    public string TotalBasicSalaryText =>
        FormatMoney(
            _totalBasicSalary);

    public string TotalAllowanceText =>
        FormatMoney(
            _totalAllowance);

    public string TotalOvertimePayText =>
        FormatMoney(
            _totalOvertimePay);

    public string TotalRewardText =>
        FormatMoney(
            _totalReward);

    public string TotalGrossSalaryText =>
        FormatMoney(
            _totalGrossSalary);

    public string TotalDeductionText =>
        FormatMoney(
            _totalDeduction);

    public string TotalNetSalaryText =>
        FormatMoney(
            _totalNetSalary);

    public string SummaryCountText =>
        $"{DepartmentSummaries.Count:N0} phòng ban";

    public string LoadingText =>
        IsBusy
            ? "Đang tổng hợp dữ liệu lương từ PostgreSQL..."
            : $"Đang hiển thị {DepartmentSummaries.Count:N0} phòng ban trong kỳ {SelectedMonthText}.";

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
            }
        }
    }

    public bool IsLoadingDetails
    {
        get => _isLoadingDetails;
        private set
        {
            if (SetProperty(
                    ref _isLoadingDetails,
                    value))
            {
                OnPropertyChanged(
                    nameof(EmployeeDetailCountText));
            }
        }
    }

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
        await LoadDepartmentFiltersAsync();
        await LoadReportAsync();
    }

    private async Task LoadDepartmentFiltersAsync()
    {
        try
        {
            long? previousDepartmentId =
                SelectedDepartmentFilter?.DepartmentId;

            await using var context =
                App.CreateDbContext();

            IReadOnlyList<DepartmentSalaryFilterOption>
                options =
                    await _reportService
                        .LoadDepartmentOptionsAsync(
                            context,
                            CreateAccess());

            DepartmentFilters.Clear();

            foreach (DepartmentSalaryFilterOption option
                     in options)
            {
                DepartmentFilters.Add(
                    option);
            }

            SelectedDepartmentFilter =
                DepartmentFilters.FirstOrDefault(option =>
                    option.DepartmentId ==
                        previousDepartmentId)
                ?? DepartmentFilters.FirstOrDefault();
        }
        catch (Exception exception)
        {
            ErrorMessage =
                "Không thể tải phòng ban được phép xem.\n"
                + GetReadableExceptionMessage(
                    exception);
        }
    }

    private async Task LoadReportAsync()
    {
        if (IsBusy)
        {
            return;
        }

        ClearMessages();

        if (!SelectedMonth.HasValue)
        {
            ErrorMessage =
                "Vui lòng chọn tháng cần thống kê.";

            return;
        }

        IsBusy = true;

        try
        {
            long? previouslySelectedDepartmentId =
                SelectedDepartmentSummary?.DepartmentId;

            DepartmentSalaryReportFilter filter =
                CreateFilter();

            await using var context =
                App.CreateDbContext();

            DepartmentSalaryReportResult result =
                await _reportService.LoadSummaryAsync(
                    context,
                    filter,
                    CreateAccess());

            ReplaceCollection(
                DepartmentSummaries,
                result.Departments);

            ApplyResult(
                result);

            SelectedDepartmentSummary =
                DepartmentSummaries.FirstOrDefault(row =>
                    row.DepartmentId ==
                        previouslySelectedDepartmentId)
                ?? DepartmentSummaries.FirstOrDefault();

            if (DepartmentSummaries.Count == 0)
            {
                EmployeeDetails.Clear();

                SuccessMessage =
                    IsManagerSummaryOnly
                        ? "Không có bảng lương APPROVED/PAID trong kỳ hoặc bạn chưa được gán làm trưởng phòng."
                        : "Không có bảng lương phù hợp với bộ lọc.";
            }
            else
            {
                SuccessMessage =
                    $"Đã tổng hợp lương kỳ {filter.SalaryPeriod:MM/yyyy}.";
            }
        }
        catch (Exception exception)
        {
            EmployeeDetails.Clear();

            ErrorMessage =
                "Không thể tổng hợp lương theo phòng ban.\n"
                + GetReadableExceptionMessage(
                    exception);
        }
        finally
        {
            IsBusy = false;

            OnPropertyChanged(
                nameof(SummaryCountText));

            OnPropertyChanged(
                nameof(LoadingText));

            OnPropertyChanged(
                nameof(EmployeeDetailCountText));
        }
    }

    private async Task LoadSelectedDepartmentDetailsAsync(
        long? departmentId)
    {
        int requestVersion =
            ++_detailRequestVersion;

        EmployeeDetails.Clear();

        OnPropertyChanged(
            nameof(EmployeeDetailCountText));

        if (!CanViewEmployeeDetails
            || !departmentId.HasValue
            || !SelectedMonth.HasValue)
        {
            return;
        }

        IsLoadingDetails = true;

        try
        {
            await using var context =
                App.CreateDbContext();

            IReadOnlyList<DepartmentSalaryEmployeeRow>
                details =
                    await _reportService
                        .LoadEmployeeDetailsAsync(
                            context,
                            CreateFilter(),
                            CreateAccess(),
                            departmentId.Value);

            if (requestVersion !=
                _detailRequestVersion)
            {
                return;
            }

            ReplaceCollection(
                EmployeeDetails,
                details);
        }
        catch (Exception exception)
        {
            if (requestVersion ==
                _detailRequestVersion)
            {
                ErrorMessage =
                    "Không thể tải chi tiết lương nhân viên.\n"
                    + GetReadableExceptionMessage(
                        exception);
            }
        }
        finally
        {
            if (requestVersion ==
                _detailRequestVersion)
            {
                IsLoadingDetails = false;

                OnPropertyChanged(
                    nameof(EmployeeDetailCountText));
            }
        }
    }

    private async Task ClearFilterAsync()
    {
        SelectedMonth =
            new DateTime(
                DateTime.Today.Year,
                DateTime.Today.Month,
                1);

        SelectedDepartmentFilter =
            DepartmentFilters.FirstOrDefault();

        IncludeDraft = false;

        await LoadReportAsync();
    }

    private DepartmentSalaryReportFilter CreateFilter()
    {
        if (!SelectedMonth.HasValue)
        {
            throw new InvalidOperationException(
                "Chưa chọn kỳ lương.");
        }

        return new DepartmentSalaryReportFilter(
            new DateOnly(
                SelectedMonth.Value.Year,
                SelectedMonth.Value.Month,
                1),
            SelectedDepartmentFilter?.DepartmentId,
            CanIncludeDraft && IncludeDraft);
    }

    private DepartmentSalaryReportAccess CreateAccess() =>
        new(
            _roleCode,
            _currentEmployeeId);

    private void ApplyResult(
        DepartmentSalaryReportResult result)
    {
        _departmentCount =
            result.DepartmentCount;

        _employeeCount =
            result.EmployeeCount;

        _draftCount =
            result.DraftCount;

        _approvedCount =
            result.ApprovedCount;

        _paidCount =
            result.PaidCount;

        _totalBasicSalary =
            result.TotalBasicSalary;

        _totalAllowance =
            result.TotalAllowance;

        _totalOvertimePay =
            result.TotalOvertimePay;

        _totalReward =
            result.TotalReward;

        _totalGrossSalary =
            result.TotalGrossSalary;

        _totalDeduction =
            result.TotalDeduction;

        _totalNetSalary =
            result.TotalNetSalary;

        string[] propertyNames =
        [
            nameof(DepartmentCountText),
            nameof(EmployeeCountText),
            nameof(DraftCountText),
            nameof(ApprovedCountText),
            nameof(PaidCountText),
            nameof(TotalBasicSalaryText),
            nameof(TotalAllowanceText),
            nameof(TotalOvertimePayText),
            nameof(TotalRewardText),
            nameof(TotalGrossSalaryText),
            nameof(TotalDeductionText),
            nameof(TotalNetSalaryText),
            nameof(SummaryCountText)
        ];

        foreach (string propertyName
                 in propertyNames)
        {
            OnPropertyChanged(
                propertyName);
        }
    }

    private static void ReplaceCollection<T>(
        ObservableCollection<T> target,
        IEnumerable<T> source)
    {
        target.Clear();

        foreach (T item in source)
        {
            target.Add(item);
        }
    }

    private void ClearMessages()
    {
        ErrorMessage =
            string.Empty;

        SuccessMessage =
            string.Empty;
    }

    private static string FormatMoney(
        decimal value) =>
        $"{value:N0} đ";

    private static string GetReadableExceptionMessage(
        Exception exception) =>
        exception.GetBaseException().Message;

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

        OnPropertyChanged(
            propertyName);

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