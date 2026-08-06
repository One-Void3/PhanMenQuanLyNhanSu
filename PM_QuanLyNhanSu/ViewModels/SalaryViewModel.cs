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

public sealed class SalaryViewModel : INotifyPropertyChanged
{
    private readonly string _roleCode;
    private readonly long _currentEmployeeId;
    private readonly SalaryCalculationService _calculationService = new();

    private SalaryRowItem? _selectedSalary;
    private SalaryDepartmentOption? _selectedGenerationDepartment;
    private SalaryDepartmentOption? _selectedDepartmentFilter;
    private SalaryStatusOption? _selectedStatusFilter;
    private PaymentMethodOption? _selectedPaymentMethod;

    private DateTime? _generationPeriod;
    private DateTime? _filterPeriod;
    private DateTime? _paymentDate;
    private string _searchText = string.Empty;

    private string _generationStandardWorkDaysText = "26";
    private string _generationAllowanceText = "0";
    private string _generationInsuranceText = "0";
    private string _generationTaxText = "0";
    private string _generationOtherDeductionText = "0";

    private string _standardWorkDaysText = string.Empty;
    private string _actualWorkDaysText = string.Empty;
    private string _paidLeaveDaysText = string.Empty;
    private string _basicSalaryText = string.Empty;
    private string _allowanceAmountText = string.Empty;
    private string _overtimePayText = string.Empty;
    private string _rewardAmountText = string.Empty;
    private string _disciplineDeductionText = string.Empty;
    private string _insuranceDeductionText = string.Empty;
    private string _taxDeductionText = string.Empty;
    private string _otherDeductionText = string.Empty;
    private string _paymentReference = string.Empty;
    private string _note = string.Empty;

    private int _totalSalaryCount;
    private int _draftCount;
    private int _approvedCount;
    private int _paidCount;
    private decimal _totalNetAmount;

    private bool _isBusy;
    private string _errorMessage = string.Empty;
    private string _successMessage = string.Empty;

    public SalaryViewModel()
    {
        if (!App.CurrentUser.IsAuthenticated)
        {
            throw new InvalidOperationException("Chưa có tài khoản đăng nhập.");
        }

        _roleCode = App.CurrentUser.RoleCode.Trim().ToUpperInvariant();
        _currentEmployeeId = App.CurrentUser.EmployeeId;

        StatusFilters = new List<SalaryStatusOption>
        {
            new("Tất cả trạng thái", null),
            new("Bản nháp", "DRAFT"),
            new("Đã duyệt", "APPROVED"),
            new("Đã thanh toán", "PAID"),
            new("Đã hủy", "CANCELLED")
        };

        PaymentMethods = new List<PaymentMethodOption>
        {
            new("Tiền mặt", "CASH"),
            new("Chuyển khoản", "BANK_TRANSFER")
        };

        _selectedStatusFilter = StatusFilters[0];
        _selectedPaymentMethod = PaymentMethods[1];
        _generationPeriod = FirstDayAsDateTime(DateTime.Today);
        _filterPeriod = FirstDayAsDateTime(DateTime.Today);
        _paymentDate = DateTime.Today;

        SearchCommand = new RelayCommand(async _ => await LoadSalariesAsync());
        ClearSearchCommand = new RelayCommand(async _ => await ClearSearchAsync());
        GeneratePeriodCommand = new RelayCommand(async _ => await GeneratePeriodAsync());
        SaveDraftCommand = new RelayCommand(async _ => await SaveDraftAsync());
        RecalculateCommand = new RelayCommand(async _ => await RecalculateSelectedAsync());
        ApproveCommand = new RelayCommand(async _ => await ApproveSelectedAsync());
        PayCommand = new RelayCommand(async _ => await PaySelectedAsync());
        CancelSalaryCommand = new RelayCommand(async _ => await CancelSelectedAsync());
        ReloadCommand = new RelayCommand(async _ => await LoadSalariesAsync(SelectedSalary?.SalaryId));
    }

    public ObservableCollection<SalaryRowItem> Salaries { get; } = [];
    public ObservableCollection<SalaryDepartmentOption> Departments { get; } = [];
    public IReadOnlyList<SalaryStatusOption> StatusFilters { get; }
    public IReadOnlyList<PaymentMethodOption> PaymentMethods { get; }

    public ICommand SearchCommand { get; }
    public ICommand ClearSearchCommand { get; }
    public ICommand GeneratePeriodCommand { get; }
    public ICommand SaveDraftCommand { get; }
    public ICommand RecalculateCommand { get; }
    public ICommand ApproveCommand { get; }
    public ICommand PayCommand { get; }
    public ICommand CancelSalaryCommand { get; }
    public ICommand ReloadCommand { get; }

    public bool CanView => _roleCode is "ADMIN" or "HR" or "MANAGER" or "EMPLOYEE";
    public bool CanManage => _roleCode is "ADMIN" or "HR";
    public bool IsManagerView => _roleCode == "MANAGER";
    public bool IsEmployeeView => _roleCode == "EMPLOYEE";

    public string PermissionText => _roleCode switch
    {
        "ADMIN" => "Quyền hiện tại: Toàn quyền tạo, sửa, duyệt, thanh toán và hủy bảng lương.",
        "HR" => "Quyền hiện tại: Tạo, duyệt và thanh toán bảng lương toàn hệ thống.",
        "MANAGER" => "Quyền hiện tại: Chỉ xem tổng hợp bảng lương của phòng ban phụ trách.",
        "EMPLOYEE" => "Quyền hiện tại: Chỉ xem phiếu lương cá nhân.",
        _ => "Không có quyền truy cập bảng lương."
    };

    public SalaryRowItem? SelectedSalary
    {
        get => _selectedSalary;
        set
        {
            if (!SetProperty(ref _selectedSalary, value)) return;
            if (value is not null) ApplySelectedSalary(value);
            NotifyFormStateChanged();
        }
    }

    public SalaryDepartmentOption? SelectedGenerationDepartment
    {
        get => _selectedGenerationDepartment;
        set => SetProperty(ref _selectedGenerationDepartment, value);
    }

    public SalaryDepartmentOption? SelectedDepartmentFilter
    {
        get => _selectedDepartmentFilter;
        set => SetProperty(ref _selectedDepartmentFilter, value);
    }

    public SalaryStatusOption? SelectedStatusFilter
    {
        get => _selectedStatusFilter;
        set => SetProperty(ref _selectedStatusFilter, value);
    }

    public PaymentMethodOption? SelectedPaymentMethod
    {
        get => _selectedPaymentMethod;
        set
        {
            if (SetProperty(ref _selectedPaymentMethod, value))
                OnPropertyChanged(nameof(RequiresPaymentReference));
        }
    }

    public DateTime? GenerationPeriod
    {
        get => _generationPeriod;
        set => SetProperty(ref _generationPeriod, value);
    }

    public DateTime? FilterPeriod
    {
        get => _filterPeriod;
        set => SetProperty(ref _filterPeriod, value);
    }

    public DateTime? PaymentDate
    {
        get => _paymentDate;
        set => SetProperty(ref _paymentDate, value);
    }

    public string SearchText
    {
        get => _searchText;
        set => SetProperty(ref _searchText, value);
    }

    public string GenerationStandardWorkDaysText
    {
        get => _generationStandardWorkDaysText;
        set => SetProperty(ref _generationStandardWorkDaysText, value);
    }

    public string GenerationAllowanceText
    {
        get => _generationAllowanceText;
        set => SetProperty(ref _generationAllowanceText, value);
    }

    public string GenerationInsuranceText
    {
        get => _generationInsuranceText;
        set => SetProperty(ref _generationInsuranceText, value);
    }

    public string GenerationTaxText
    {
        get => _generationTaxText;
        set => SetProperty(ref _generationTaxText, value);
    }

    public string GenerationOtherDeductionText
    {
        get => _generationOtherDeductionText;
        set => SetProperty(ref _generationOtherDeductionText, value);
    }

    public string StandardWorkDaysText
    {
        get => _standardWorkDaysText;
        set
        {
            if (SetProperty(ref _standardWorkDaysText, value)) NotifyPreviewChanged();
        }
    }

    public string ActualWorkDaysText
    {
        get => _actualWorkDaysText;
        set
        {
            if (SetProperty(ref _actualWorkDaysText, value)) NotifyPreviewChanged();
        }
    }

    public string PaidLeaveDaysText
    {
        get => _paidLeaveDaysText;
        set
        {
            if (SetProperty(ref _paidLeaveDaysText, value)) NotifyPreviewChanged();
        }
    }

    public string BasicSalaryText
    {
        get => _basicSalaryText;
        set
        {
            if (SetProperty(ref _basicSalaryText, value)) NotifyPreviewChanged();
        }
    }

    public string AllowanceAmountText
    {
        get => _allowanceAmountText;
        set
        {
            if (SetProperty(ref _allowanceAmountText, value)) NotifyPreviewChanged();
        }
    }

    public string OvertimePayText
    {
        get => _overtimePayText;
        set
        {
            if (SetProperty(ref _overtimePayText, value)) NotifyPreviewChanged();
        }
    }

    public string RewardAmountText
    {
        get => _rewardAmountText;
        set
        {
            if (SetProperty(ref _rewardAmountText, value)) NotifyPreviewChanged();
        }
    }

    public string DisciplineDeductionText
    {
        get => _disciplineDeductionText;
        set
        {
            if (SetProperty(ref _disciplineDeductionText, value)) NotifyPreviewChanged();
        }
    }

    public string InsuranceDeductionText
    {
        get => _insuranceDeductionText;
        set
        {
            if (SetProperty(ref _insuranceDeductionText, value)) NotifyPreviewChanged();
        }
    }

    public string TaxDeductionText
    {
        get => _taxDeductionText;
        set
        {
            if (SetProperty(ref _taxDeductionText, value)) NotifyPreviewChanged();
        }
    }

    public string OtherDeductionText
    {
        get => _otherDeductionText;
        set
        {
            if (SetProperty(ref _otherDeductionText, value)) NotifyPreviewChanged();
        }
    }

    public string PaymentReference
    {
        get => _paymentReference;
        set => SetProperty(ref _paymentReference, value);
    }

    public string Note
    {
        get => _note;
        set => SetProperty(ref _note, value);
    }

    public bool HasSelection => SelectedSalary is not null;
    public bool IsDraft => SelectedSalary?.SalaryStatus == "DRAFT";
    public bool IsApproved => SelectedSalary?.SalaryStatus == "APPROVED";
    public bool IsPaid => SelectedSalary?.SalaryStatus == "PAID";
    public bool IsCancelled => SelectedSalary?.SalaryStatus == "CANCELLED";
    public bool CanEditDraft => CanManage && IsDraft && !IsBusy;
    public bool CanApprove => CanManage && IsDraft && !IsBusy && SelectedSalary?.EmployeeId != _currentEmployeeId;
    public bool CanPay => CanManage && IsApproved && !IsBusy;
    public bool CanCancel => CanManage && !IsBusy && SelectedSalary?.SalaryStatus is "DRAFT" or "APPROVED";
    public bool RequiresPaymentReference => SelectedPaymentMethod?.Code == "BANK_TRANSFER";

    public string FormTitle => SelectedSalary is null
        ? "Chi tiết phiếu lương"
        : $"Phiếu lương {SelectedSalary.EmployeeCode} · {SelectedSalary.PeriodText}";

    public string FormDescription => SelectedSalary is null
        ? "Chọn một bảng lương để xem chi tiết."
        : $"{SelectedSalary.EmployeeFullName} · {SelectedSalary.DepartmentName} · {SelectedSalary.StatusText}";

    public string EmployeeDisplayText => SelectedSalary?.EmployeeDisplayName ?? "Chưa chọn phiếu lương";
    public string DepartmentDisplayText => SelectedSalary?.DepartmentName ?? "Chưa có dữ liệu";
    public string PositionDisplayText => SelectedSalary?.PositionName ?? "Chưa có dữ liệu";
    public string PeriodDisplayText => SelectedSalary?.PeriodText ?? "Chưa có dữ liệu";
    public string ApprovedByText => SelectedSalary?.ApprovedByDisplayName ?? "Chưa duyệt";
    public string ApprovedAtText => SelectedSalary?.ApprovedAt is DateTime approved ? ToLocalDisplay(approved) : "Chưa duyệt";
    public string PaidAtText => SelectedSalary?.PaymentDate is DateOnly paid ? paid.ToString("dd/MM/yyyy") : "Chưa thanh toán";
    public string EmployeeBankText => SelectedSalary is null
        ? "Chưa có dữ liệu"
        : string.IsNullOrWhiteSpace(SelectedSalary.BankAccountNumber)
            ? "Nhân viên chưa khai báo tài khoản ngân hàng"
            : $"{SelectedSalary.BankName} · {SelectedSalary.BankAccountNumber}";

    public string GrossPreviewText => FormatMoney(CalculateFormPreview().Gross);
    public string NetPreviewText => FormatMoney(CalculateFormPreview().Net);
    public string TotalSalaryCountText => _totalSalaryCount.ToString("N0");
    public string DraftCountText => _draftCount.ToString("N0");
    public string ApprovedCountText => _approvedCount.ToString("N0");
    public string PaidCountText => _paidCount.ToString("N0");
    public string TotalNetAmountText => FormatMoney(_totalNetAmount);
    public string SalaryCountText => $"{Salaries.Count:N0} phiếu";
    public string LoadingText => IsBusy ? "Đang xử lý dữ liệu..." : $"Đang hiển thị {Salaries.Count:N0} phiếu lương.";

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
            ErrorMessage = "Tài khoản hiện tại không có quyền truy cập bảng lương.";
            return;
        }

        await LoadDepartmentsAsync();
        await LoadSalariesAsync();
    }

    private async Task LoadDepartmentsAsync()
    {
        await using QuanLyNhanSuContext context = App.CreateDbContext();

        IQueryable<Department> query = context.Departments.AsNoTracking();

        if (_roleCode == "MANAGER")
        {
            query = query.Where(department =>
                department.ManagerEmployeeId == _currentEmployeeId);
        }
        else if (_roleCode == "EMPLOYEE")
        {
            long currentDepartmentId = App.CurrentUser.DepartmentId;
            query = query.Where(department => department.DepartmentId == currentDepartmentId);
        }

        List<SalaryDepartmentOption> departments = await query
            .OrderBy(department => department.DepartmentName)
            .Select(department => new SalaryDepartmentOption(
                department.DepartmentId,
                department.DepartmentCode,
                department.DepartmentName))
            .ToListAsync();

        Departments.Clear();
        Departments.Add(new SalaryDepartmentOption(null, string.Empty, "Tất cả phòng ban"));
        foreach (SalaryDepartmentOption department in departments) Departments.Add(department);

        SelectedGenerationDepartment = Departments[0];
        SelectedDepartmentFilter = Departments[0];
    }

    private async Task LoadSalariesAsync(long? selectSalaryId = null)
    {
        if (IsBusy) return;
        IsBusy = true;
        ClearMessages();

        try
        {
            await using QuanLyNhanSuContext context = App.CreateDbContext();
            IQueryable<Salary> scopedQuery = ApplyRoleScope(context.Salaries.AsNoTracking());
            await LoadKpiAsync(scopedQuery);

            IQueryable<Salary> query = scopedQuery;
            string keyword = SearchText.Trim();

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                string pattern = $"%{keyword}%";
                query = query.Where(salary =>
                    EF.Functions.ILike(salary.Employee.EmployeeCode, pattern)
                    || EF.Functions.ILike(salary.Employee.FullName, pattern)
                    || EF.Functions.ILike(salary.Employee.DepartmentNavigation.DepartmentName, pattern)
                    || (salary.PaymentReference != null
                        && EF.Functions.ILike(salary.PaymentReference, pattern)));
            }

            if (FilterPeriod.HasValue)
            {
                DateOnly period = new(FilterPeriod.Value.Year, FilterPeriod.Value.Month, 1);
                query = query.Where(salary => salary.SalaryPeriod == period);
            }

            if (SelectedDepartmentFilter?.DepartmentId is long departmentId)
                query = query.Where(salary => salary.Employee.DepartmentId == departmentId);

            if (SelectedStatusFilter?.Code is string statusCode)
                query = query.Where(salary => salary.SalaryStatus == statusCode);

            List<SalaryRowItem> rows = await query
                .OrderByDescending(salary => salary.SalaryPeriod)
                .ThenBy(salary => salary.Employee.FullName)
                .Select(salary => new SalaryRowItem
                {
                    SalaryId = salary.SalaryId,
                    EmployeeId = salary.EmployeeId,
                    EmployeeCode = salary.Employee.EmployeeCode,
                    EmployeeFullName = salary.Employee.FullName,
                    EmployeeDisplayName = salary.Employee.EmployeeCode + " - " + salary.Employee.FullName,
                    DepartmentId = salary.Employee.DepartmentId,
                    DepartmentName = salary.Employee.DepartmentNavigation.DepartmentName,
                    PositionName = salary.Employee.Position.PositionName,
                    BankName = salary.Employee.BankName,
                    BankAccountNumber = salary.Employee.BankAccountNumber,
                    SalaryPeriod = salary.SalaryPeriod,
                    StandardWorkDays = salary.StandardWorkDays,
                    ActualWorkDays = salary.ActualWorkDays,
                    PaidLeaveDays = salary.PaidLeaveDays,
                    BasicSalary = salary.BasicSalary,
                    AllowanceAmount = salary.AllowanceAmount,
                    OvertimePay = salary.OvertimePay,
                    RewardAmount = salary.RewardAmount,
                    DisciplineDeduction = salary.DisciplineDeduction,
                    InsuranceDeduction = salary.InsuranceDeduction,
                    TaxDeduction = salary.TaxDeduction,
                    OtherDeduction = salary.OtherDeduction,
                    GrossSalary = salary.GrossSalary,
                    NetSalary = salary.NetSalary,
                    ApprovedBy = salary.ApprovedBy,
                    ApprovedByDisplayName = salary.ApprovedByNavigation == null
                        ? "Chưa duyệt"
                        : salary.ApprovedByNavigation.EmployeeCode + " - " + salary.ApprovedByNavigation.FullName,
                    ApprovedAt = salary.ApprovedAt,
                    PaymentMethod = salary.PaymentMethod,
                    PaymentReference = salary.PaymentReference,
                    SalaryStatus = salary.SalaryStatus,
                    PaymentDate = salary.PaymentDate,
                    Note = salary.Note,
                    CreatedAt = salary.CreatedAt,
                    UpdatedAt = salary.UpdatedAt
                })
                .ToListAsync();

            foreach (SalaryRowItem row in rows) ApplyRowAppearance(row);

            Salaries.Clear();
            foreach (SalaryRowItem row in rows) Salaries.Add(row);
            NotifyCountChanged();

            if (selectSalaryId.HasValue)
                SelectedSalary = Salaries.FirstOrDefault(item => item.SalaryId == selectSalaryId.Value);
            else if (SelectedSalary is not null)
                SelectedSalary = Salaries.FirstOrDefault(item => item.SalaryId == SelectedSalary.SalaryId);
            else
                SelectedSalary = Salaries.FirstOrDefault();
        }
        catch (Exception exception)
        {
            ErrorMessage = "Không thể tải danh sách bảng lương.\n" + GetReadableExceptionMessage(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private IQueryable<Salary> ApplyRoleScope(IQueryable<Salary> query) => _roleCode switch
    {
        "ADMIN" or "HR" => query,
        "MANAGER" => query.Where(salary =>
            salary.Employee.ManagerId == _currentEmployeeId
            || salary.Employee.DepartmentNavigation.ManagerEmployeeId == _currentEmployeeId),
        "EMPLOYEE" => query.Where(salary => salary.EmployeeId == _currentEmployeeId),
        _ => query.Where(_ => false)
    };

    private async Task LoadKpiAsync(IQueryable<Salary> query)
    {
        _totalSalaryCount = await query.CountAsync();
        _draftCount = await query.CountAsync(salary => salary.SalaryStatus == "DRAFT");
        _approvedCount = await query.CountAsync(salary => salary.SalaryStatus == "APPROVED");
        _paidCount = await query.CountAsync(salary => salary.SalaryStatus == "PAID");
        _totalNetAmount = await query
            .Where(salary => salary.SalaryStatus != "CANCELLED")
            .SumAsync(salary => (decimal?)salary.NetSalary) ?? 0m;

        OnPropertyChanged(nameof(TotalSalaryCountText));
        OnPropertyChanged(nameof(DraftCountText));
        OnPropertyChanged(nameof(ApprovedCountText));
        OnPropertyChanged(nameof(PaidCountText));
        OnPropertyChanged(nameof(TotalNetAmountText));
    }

    private async Task ClearSearchAsync()
    {
        SearchText = string.Empty;
        FilterPeriod = FirstDayAsDateTime(DateTime.Today);
        SelectedDepartmentFilter = Departments.FirstOrDefault();
        SelectedStatusFilter = StatusFilters[0];
        await LoadSalariesAsync();
    }

    private async Task GeneratePeriodAsync()
    {
        if (!CanManage || IsBusy) return;
        ClearMessages();

        if (!GenerationPeriod.HasValue)
        {
            ErrorMessage = "Vui lòng chọn kỳ lương.";
            return;
        }

        if (!TryParseDecimal(GenerationStandardWorkDaysText, out decimal standardWorkDays)
            || !TryParseNonnegativeMoney(GenerationAllowanceText, out decimal allowance)
            || !TryParseNonnegativeMoney(GenerationInsuranceText, out decimal insurance)
            || !TryParseNonnegativeMoney(GenerationTaxText, out decimal tax)
            || !TryParseNonnegativeMoney(GenerationOtherDeductionText, out decimal other))
        {
            ErrorMessage = "Ngày công chuẩn và các khoản tiền mặc định phải là số hợp lệ, không âm.";
            return;
        }

        DateOnly period = new(GenerationPeriod.Value.Year, GenerationPeriod.Value.Month, 1);
        string departmentText = SelectedGenerationDepartment?.DepartmentName ?? "tất cả phòng ban";

        MessageBoxResult confirmation = MessageBox.Show(
            $"Tạo bảng lương kỳ {period:MM/yyyy} cho {departmentText}?\n\n"
            + "Dữ liệu được lấy từ hợp đồng có hiệu lực trong kỳ, chấm công và nghỉ hằng năm đã duyệt. "
            + "Nhân viên đã có bảng lương trong kỳ sẽ được bỏ qua.",
            "Xác nhận tạo bảng lương",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (confirmation != MessageBoxResult.Yes) return;

        IsBusy = true;
        try
        {
            await using QuanLyNhanSuContext context = App.CreateDbContext();
            SalaryGenerationResult result = await _calculationService.GeneratePeriodAsync(
                context,
                period,
                SelectedGenerationDepartment?.DepartmentId,
                standardWorkDays,
                allowance,
                insurance,
                tax,
                other);

            FilterPeriod = period.ToDateTime(TimeOnly.MinValue);
            IsBusy = false;
            await LoadSalariesAsync();

            string skippedDetails = result.SkippedMessages.Count == 0
                ? string.Empty
                : "\n\nBỏ qua:\n" + string.Join("\n", result.SkippedMessages.Take(10).Select(message => "• " + message));

            SuccessMessage = $"Đã tạo {result.CreatedCount:N0} bảng lương DRAFT; bỏ qua {result.SkippedCount:N0}. "
                + $"Tổng thực nhận ước tính: {FormatMoney(result.EstimatedNetTotal)}."
                + skippedDetails;
        }
        catch (Exception exception)
        {
            ErrorMessage = "Không thể tạo bảng lương theo kỳ.\n" + GetReadableExceptionMessage(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ApplySelectedSalary(SalaryRowItem salary)
    {
        StandardWorkDaysText = FormatDecimal(salary.StandardWorkDays);
        ActualWorkDaysText = FormatDecimal(salary.ActualWorkDays);
        PaidLeaveDaysText = FormatDecimal(salary.PaidLeaveDays);
        BasicSalaryText = FormatDecimal(salary.BasicSalary);
        AllowanceAmountText = FormatDecimal(salary.AllowanceAmount);
        OvertimePayText = FormatDecimal(salary.OvertimePay);
        RewardAmountText = FormatDecimal(salary.RewardAmount);
        DisciplineDeductionText = FormatDecimal(salary.DisciplineDeduction);
        InsuranceDeductionText = FormatDecimal(salary.InsuranceDeduction);
        TaxDeductionText = FormatDecimal(salary.TaxDeduction);
        OtherDeductionText = FormatDecimal(salary.OtherDeduction);
        SelectedPaymentMethod = PaymentMethods.FirstOrDefault(method => method.Code == salary.PaymentMethod)
            ?? PaymentMethods[1];
        PaymentDate = salary.PaymentDate?.ToDateTime(TimeOnly.MinValue) ?? DateTime.Today;
        PaymentReference = salary.PaymentReference ?? string.Empty;
        Note = salary.Note ?? string.Empty;
        ClearMessages();
        NotifyFormStateChanged();
        NotifyPreviewChanged();
    }

    private async Task SaveDraftAsync()
    {
        if (!CanEditDraft || SelectedSalary is null || IsBusy) return;
        IsBusy = true;
        ClearMessages();

        try
        {
            await using QuanLyNhanSuContext context = App.CreateDbContext();
            Salary salary = await context.Salaries.SingleOrDefaultAsync(item => item.SalaryId == SelectedSalary.SalaryId)
                ?? throw new InvalidOperationException("Bảng lương không còn tồn tại.");

            if (salary.SalaryStatus != "DRAFT")
                throw new InvalidOperationException("Chỉ bảng lương DRAFT mới được sửa.");

            ApplyFormValues(salary);
            SalaryCalculationService.ValidateFinancialValues(salary);
            await context.SaveChangesAsync();

            long salaryId = salary.SalaryId;
            IsBusy = false;
            await LoadSalariesAsync(salaryId);
            SuccessMessage = "Đã lưu thay đổi bảng lương DRAFT.";
        }
        catch (Exception exception)
        {
            ErrorMessage = "Không thể lưu bảng lương.\n" + GetReadableExceptionMessage(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task RecalculateSelectedAsync()
    {
        if (!CanEditDraft || SelectedSalary is null || IsBusy) return;
        IsBusy = true;
        ClearMessages();

        try
        {
            await using QuanLyNhanSuContext context = App.CreateDbContext();
            Salary salary = await context.Salaries.SingleOrDefaultAsync(item => item.SalaryId == SelectedSalary.SalaryId)
                ?? throw new InvalidOperationException("Bảng lương không còn tồn tại.");

            SalaryRecalculationResult result = await _calculationService.RecalculateDraftAsync(context, salary);
            long salaryId = salary.SalaryId;
            IsBusy = false;
            await LoadSalariesAsync(salaryId);

            SuccessMessage = "Đã tính lại từ dữ liệu hợp đồng, chấm công và nghỉ phép: "
                + $"{FormatDecimal(result.Inputs.ActualWorkDays)} ngày công; "
                + $"{FormatDecimal(result.Inputs.PaidLeaveDays)} ngày nghỉ hưởng lương; "
                + $"{result.Inputs.OvertimeMinutes:N0} phút tăng ca.";
        }
        catch (Exception exception)
        {
            ErrorMessage = "Không thể tính lại bảng lương.\n" + GetReadableExceptionMessage(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ApproveSelectedAsync()
    {
        if (!CanApprove || SelectedSalary is null || IsBusy) return;

        MessageBoxResult confirmation = MessageBox.Show(
            $"Duyệt phiếu lương {SelectedSalary.EmployeeDisplayName} kỳ {SelectedSalary.PeriodText}?\n\n"
            + $"Thực nhận dự kiến: {NetPreviewText}.",
            "Xác nhận duyệt bảng lương",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);
        if (confirmation != MessageBoxResult.Yes) return;

        IsBusy = true;
        ClearMessages();

        try
        {
            await using QuanLyNhanSuContext context = App.CreateDbContext();
            Salary salary = await context.Salaries.SingleOrDefaultAsync(item => item.SalaryId == SelectedSalary.SalaryId)
                ?? throw new InvalidOperationException("Bảng lương không còn tồn tại.");

            if (salary.SalaryStatus != "DRAFT")
                throw new InvalidOperationException("Chỉ bảng lương DRAFT mới được duyệt.");
            if (salary.EmployeeId == _currentEmployeeId)
                throw new InvalidOperationException("Nhân viên không được tự duyệt bảng lương của chính mình.");

            ApplyFormValues(salary);
            SalaryCalculationService.ValidateFinancialValues(salary);

            DateOnly monthStart = salary.SalaryPeriod;
            DateOnly monthEnd = monthStart.AddMonths(1).AddDays(-1);

            int pendingDecisionCount = await context.Rewarddisciplines
                .AsNoTracking()
                .CountAsync(decision =>
                    decision.EmployeeId == salary.EmployeeId
                    && decision.RewardDisciplineStatus == "APPROVED"
                    && decision.AppliedSalaryId == null
                    && decision.EffectiveDate >= monthStart
                    && decision.EffectiveDate <= monthEnd);

            if (pendingDecisionCount > 0)
            {
                throw new InvalidOperationException(
                    $"Nhân viên còn {pendingDecisionCount:N0} quyết định thưởng/kỷ luật APPROVED chưa áp dụng vào kỳ lương. "
                    + "Hãy áp dụng trước khi duyệt bảng lương.");
            }

            salary.SalaryStatus = "APPROVED";
            salary.ApprovedBy = _currentEmployeeId;
            salary.ApprovedAt = DateTime.UtcNow;
            salary.PaymentMethod = null!;
            salary.PaymentReference = null!;
            salary.PaymentDate = null;

            await context.SaveChangesAsync();
            long salaryId = salary.SalaryId;
            IsBusy = false;
            await LoadSalariesAsync(salaryId);
            SuccessMessage = "Đã duyệt bảng lương. Dữ liệu chấm công và nghỉ phép của kỳ này không nên tiếp tục thay đổi.";
        }
        catch (Exception exception)
        {
            ErrorMessage = "Không thể duyệt bảng lương.\n" + GetReadableExceptionMessage(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task PaySelectedAsync()
    {
        if (!CanPay || SelectedSalary is null || IsBusy) return;

        if (SelectedPaymentMethod is null)
        {
            ErrorMessage = "Vui lòng chọn phương thức thanh toán.";
            return;
        }

        if (!PaymentDate.HasValue)
        {
            ErrorMessage = "Vui lòng chọn ngày thanh toán.";
            return;
        }

        string? reference = NullIfWhiteSpace(PaymentReference);
        if (SelectedPaymentMethod.Code == "BANK_TRANSFER" && reference is null)
        {
            ErrorMessage = "Thanh toán chuyển khoản bắt buộc có mã giao dịch.";
            return;
        }

        MessageBoxResult confirmation = MessageBox.Show(
            $"Xác nhận thanh toán {SelectedSalary.EmployeeDisplayName}?\n\n"
            + $"Số tiền: {SelectedSalary.NetSalaryText}\n"
            + $"Phương thức: {SelectedPaymentMethod.DisplayName}\n"
            + $"Ngày: {PaymentDate.Value:dd/MM/yyyy}",
            "Xác nhận thanh toán lương",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);
        if (confirmation != MessageBoxResult.Yes) return;

        IsBusy = true;
        ClearMessages();

        try
        {
            await using QuanLyNhanSuContext context = App.CreateDbContext();
            Salary salary = await context.Salaries.SingleOrDefaultAsync(item => item.SalaryId == SelectedSalary.SalaryId)
                ?? throw new InvalidOperationException("Bảng lương không còn tồn tại.");

            if (salary.SalaryStatus != "APPROVED")
                throw new InvalidOperationException("Chỉ bảng lương APPROVED mới được thanh toán.");

            DateOnly paymentDate = DateOnly.FromDateTime(PaymentDate.Value);
            DateOnly approvalDate = DateOnly.FromDateTime(
                salary.ApprovedAt?.ToLocalTime() ?? throw new InvalidOperationException("Bảng lương chưa có thời điểm duyệt."));

            if (paymentDate < salary.SalaryPeriod || paymentDate < approvalDate)
                throw new InvalidOperationException("Ngày thanh toán không được trước kỳ lương hoặc trước ngày duyệt.");

            salary.SalaryStatus = "PAID";
            salary.PaymentMethod = SelectedPaymentMethod.Code;
            salary.PaymentDate = paymentDate;
            salary.PaymentReference = SelectedPaymentMethod.Code == "BANK_TRANSFER" ? reference! : null!;

            await context.SaveChangesAsync();
            long salaryId = salary.SalaryId;
            IsBusy = false;
            await LoadSalariesAsync(salaryId);
            SuccessMessage = "Đã ghi nhận thanh toán bảng lương thành công.";
        }
        catch (Exception exception)
        {
            ErrorMessage = "Không thể thanh toán bảng lương.\n" + GetReadableExceptionMessage(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task CancelSelectedAsync()
    {
        if (!CanCancel || SelectedSalary is null || IsBusy) return;

        MessageBoxResult confirmation = MessageBox.Show(
            $"Hủy bảng lương {SelectedSalary.EmployeeDisplayName} kỳ {SelectedSalary.PeriodText}?\n\n"
            + "Bản ghi không bị xóa mà chuyển sang CANCELLED.",
            "Xác nhận hủy bảng lương",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (confirmation != MessageBoxResult.Yes) return;

        IsBusy = true;
        ClearMessages();

        try
        {
            await using QuanLyNhanSuContext context = App.CreateDbContext();
            Salary salary = await context.Salaries.SingleOrDefaultAsync(item => item.SalaryId == SelectedSalary.SalaryId)
                ?? throw new InvalidOperationException("Bảng lương không còn tồn tại.");

            if (salary.SalaryStatus is not ("DRAFT" or "APPROVED"))
                throw new InvalidOperationException("Chỉ bảng lương DRAFT hoặc APPROVED mới được hủy.");

            bool hasAppliedDecisions = await context.Rewarddisciplines
                .AsNoTracking()
                .AnyAsync(decision => decision.AppliedSalaryId == salary.SalaryId);

            if (hasAppliedDecisions)
                throw new InvalidOperationException("Không thể hủy vì bảng lương đã liên kết quyết định thưởng/kỷ luật APPLIED.");

            salary.SalaryStatus = "CANCELLED";
            salary.PaymentMethod = null!;
            salary.PaymentReference = null!;
            salary.PaymentDate = null;

            await context.SaveChangesAsync();
            long salaryId = salary.SalaryId;
            IsBusy = false;
            await LoadSalariesAsync(salaryId);
            SuccessMessage = "Đã chuyển bảng lương sang CANCELLED.";
        }
        catch (Exception exception)
        {
            ErrorMessage = "Không thể hủy bảng lương.\n" + GetReadableExceptionMessage(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ApplyFormValues(Salary salary)
    {
        if (!TryParseDecimal(StandardWorkDaysText, out decimal standardWorkDays)
            || !TryParseDecimal(ActualWorkDaysText, out decimal actualWorkDays)
            || !TryParseDecimal(PaidLeaveDaysText, out decimal paidLeaveDays)
            || !TryParseNonnegativeMoney(BasicSalaryText, out decimal basicSalary)
            || !TryParseNonnegativeMoney(AllowanceAmountText, out decimal allowance)
            || !TryParseNonnegativeMoney(OvertimePayText, out decimal overtimePay)
            || !TryParseNonnegativeMoney(RewardAmountText, out decimal reward)
            || !TryParseNonnegativeMoney(DisciplineDeductionText, out decimal discipline)
            || !TryParseNonnegativeMoney(InsuranceDeductionText, out decimal insurance)
            || !TryParseNonnegativeMoney(TaxDeductionText, out decimal tax)
            || !TryParseNonnegativeMoney(OtherDeductionText, out decimal other))
        {
            throw new InvalidOperationException("Các trường ngày công và số tiền phải là số hợp lệ, không âm.");
        }

        salary.StandardWorkDays = standardWorkDays;
        salary.ActualWorkDays = actualWorkDays;
        salary.PaidLeaveDays = paidLeaveDays;
        salary.BasicSalary = basicSalary;
        salary.AllowanceAmount = allowance;
        salary.OvertimePay = overtimePay;
        salary.RewardAmount = reward;
        salary.DisciplineDeduction = discipline;
        salary.InsuranceDeduction = insurance;
        salary.TaxDeduction = tax;
        salary.OtherDeduction = other;
        salary.Note = NullIfWhiteSpace(Note);
    }

    private (decimal Gross, decimal Net) CalculateFormPreview()
    {
        if (!TryParseDecimal(StandardWorkDaysText, out decimal standard)
            || !TryParseDecimal(ActualWorkDaysText, out decimal actual)
            || !TryParseDecimal(PaidLeaveDaysText, out decimal paidLeave)
            || !TryParseDecimal(BasicSalaryText, out decimal basic)
            || !TryParseDecimal(AllowanceAmountText, out decimal allowance)
            || !TryParseDecimal(OvertimePayText, out decimal overtime)
            || !TryParseDecimal(RewardAmountText, out decimal reward)
            || !TryParseDecimal(DisciplineDeductionText, out decimal discipline)
            || !TryParseDecimal(InsuranceDeductionText, out decimal insurance)
            || !TryParseDecimal(TaxDeductionText, out decimal tax)
            || !TryParseDecimal(OtherDeductionText, out decimal other)
            || standard <= 0)
        {
            return (0m, 0m);
        }

        decimal byDays = Math.Round(basic * (actual + paidLeave) / standard, 2, MidpointRounding.AwayFromZero);
        decimal gross = byDays + allowance + overtime + reward;
        decimal net = gross - discipline - insurance - tax - other;
        return (gross, net);
    }

    private static void ApplyRowAppearance(SalaryRowItem row)
    {
        (row.StatusForeground, row.StatusBackground) = row.SalaryStatus switch
        {
            "DRAFT" => (CreateBrush("#B54708"), CreateBrush("#FEF0C7")),
            "APPROVED" => (CreateBrush("#175CD3"), CreateBrush("#D1E9FF")),
            "PAID" => (CreateBrush("#027A48"), CreateBrush("#D1FADF")),
            "CANCELLED" => (CreateBrush("#475467"), CreateBrush("#F2F4F7")),
            _ => (CreateBrush("#475467"), CreateBrush("#F2F4F7"))
        };
    }

    private void NotifyFormStateChanged()
    {
        OnPropertyChanged(nameof(HasSelection));
        OnPropertyChanged(nameof(IsDraft));
        OnPropertyChanged(nameof(IsApproved));
        OnPropertyChanged(nameof(IsPaid));
        OnPropertyChanged(nameof(IsCancelled));
        OnPropertyChanged(nameof(CanEditDraft));
        OnPropertyChanged(nameof(CanApprove));
        OnPropertyChanged(nameof(CanPay));
        OnPropertyChanged(nameof(CanCancel));
        OnPropertyChanged(nameof(FormTitle));
        OnPropertyChanged(nameof(FormDescription));
        OnPropertyChanged(nameof(EmployeeDisplayText));
        OnPropertyChanged(nameof(DepartmentDisplayText));
        OnPropertyChanged(nameof(PositionDisplayText));
        OnPropertyChanged(nameof(PeriodDisplayText));
        OnPropertyChanged(nameof(ApprovedByText));
        OnPropertyChanged(nameof(ApprovedAtText));
        OnPropertyChanged(nameof(PaidAtText));
        OnPropertyChanged(nameof(EmployeeBankText));
    }

    private void NotifyPreviewChanged()
    {
        OnPropertyChanged(nameof(GrossPreviewText));
        OnPropertyChanged(nameof(NetPreviewText));
    }

    private void NotifyCountChanged()
    {
        OnPropertyChanged(nameof(SalaryCountText));
        OnPropertyChanged(nameof(LoadingText));
    }

    private void ClearMessages()
    {
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;
    }

    private static DateTime FirstDayAsDateTime(DateTime value) =>
        new(value.Year, value.Month, 1);

    private static bool TryParseDecimal(string? value, out decimal result) =>
        decimal.TryParse(value, NumberStyles.Number, CultureInfo.CurrentCulture, out result)
        || decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out result);

    private static bool TryParseNonnegativeMoney(string? value, out decimal result) =>
        TryParseDecimal(value, out result) && result >= 0;

    private static string FormatDecimal(decimal value) =>
        value.ToString("0.##", CultureInfo.CurrentCulture);

    private static string FormatMoney(decimal value) =>
        $"{value:N0} đ";

    private static string? NullIfWhiteSpace(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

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

public sealed class SalaryRowItem
{
    public long SalaryId { get; init; }
    public long EmployeeId { get; init; }
    public string EmployeeCode { get; init; } = string.Empty;
    public string EmployeeFullName { get; init; } = string.Empty;
    public string EmployeeDisplayName { get; init; } = string.Empty;
    public long DepartmentId { get; init; }
    public string DepartmentName { get; init; } = string.Empty;
    public string PositionName { get; init; } = string.Empty;
    public string? BankName { get; init; }
    public string? BankAccountNumber { get; init; }
    public DateOnly SalaryPeriod { get; init; }
    public decimal StandardWorkDays { get; init; }
    public decimal ActualWorkDays { get; init; }
    public decimal PaidLeaveDays { get; init; }
    public decimal BasicSalary { get; init; }
    public decimal AllowanceAmount { get; init; }
    public decimal OvertimePay { get; init; }
    public decimal RewardAmount { get; init; }
    public decimal DisciplineDeduction { get; init; }
    public decimal InsuranceDeduction { get; init; }
    public decimal TaxDeduction { get; init; }
    public decimal OtherDeduction { get; init; }
    public decimal? GrossSalary { get; init; }
    public decimal? NetSalary { get; init; }
    public long? ApprovedBy { get; init; }
    public string ApprovedByDisplayName { get; init; } = string.Empty;
    public DateTime? ApprovedAt { get; init; }
    public string? PaymentMethod { get; init; }
    public string? PaymentReference { get; init; }
    public string SalaryStatus { get; init; } = string.Empty;
    public DateOnly? PaymentDate { get; init; }
    public string? Note { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }
    public Brush StatusForeground { get; set; } = Brushes.SteelBlue;
    public Brush StatusBackground { get; set; } = Brushes.Transparent;

    public string PeriodText => SalaryPeriod.ToString("MM/yyyy");
    public string PayableDaysText => $"{ActualWorkDays:0.##} + {PaidLeaveDays:0.##} / {StandardWorkDays:0.##}";
    public string GrossSalaryText => $"{(GrossSalary ?? 0m):N0} đ";
    public string NetSalaryText => $"{(NetSalary ?? 0m):N0} đ";
    public string StatusText => SalaryStatus switch
    {
        "DRAFT" => "Bản nháp",
        "APPROVED" => "Đã duyệt",
        "PAID" => "Đã thanh toán",
        "CANCELLED" => "Đã hủy",
        _ => SalaryStatus
    };
    public string PaymentMethodText => PaymentMethod switch
    {
        "CASH" => "Tiền mặt",
        "BANK_TRANSFER" => "Chuyển khoản",
        _ => "Chưa thanh toán"
    };
}

public sealed record SalaryDepartmentOption(
    long? DepartmentId,
    string DepartmentCode,
    string DepartmentName)
{
    public string DisplayName => DepartmentId.HasValue
        ? $"{DepartmentCode} - {DepartmentName}"
        : DepartmentName;
}

public sealed record SalaryStatusOption(string DisplayName, string? Code);
public sealed record PaymentMethodOption(string DisplayName, string Code);