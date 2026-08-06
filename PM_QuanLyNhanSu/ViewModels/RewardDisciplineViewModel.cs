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

public sealed class RewardDisciplineViewModel : INotifyPropertyChanged
{
    private readonly string _roleCode;
    private readonly long _currentEmployeeId;
    private readonly RewardDisciplineApplicationService _applicationService = new();

    private RewardDisciplineRowItem? _selectedDecision;
    private RewardEmployeeOption? _selectedEmployee;
    private RewardRecordTypeOption? _selectedRecordType;
    private RewardDepartmentOption? _selectedDepartmentFilter;
    private RewardRecordTypeFilter? _selectedTypeFilter;
    private RewardStatusFilter? _selectedStatusFilter;
    private RewardSalaryOption? _selectedSalaryOption;

    private long _editingDecisionId;
    private string _searchText = string.Empty;
    private DateTime? _effectiveMonth;
    private string _decisionCode = string.Empty;
    private string _title = string.Empty;
    private string _reason = string.Empty;
    private string _amountText = string.Empty;
    private DateTime? _decisionDate;
    private DateTime? _effectiveDate;
    private string _note = string.Empty;

    private int _totalCount;
    private int _draftCount;
    private int _approvedCount;
    private int _appliedCount;
    private int _cancelledCount;
    private decimal _rewardTotal;
    private decimal _disciplineTotal;

    private bool _isBusy;
    private string _errorMessage = string.Empty;
    private string _successMessage = string.Empty;

    public RewardDisciplineViewModel()
    {
        if (!App.CurrentUser.IsAuthenticated)
        {
            throw new InvalidOperationException(
                "Chưa có tài khoản đăng nhập.");
        }

        _roleCode = App.CurrentUser.RoleCode
            .Trim()
            .ToUpperInvariant();

        _currentEmployeeId = App.CurrentUser.EmployeeId;

        RecordTypes = new List<RewardRecordTypeOption>
        {
            new("REWARD", "Khen thưởng"),
            new("DISCIPLINE", "Kỷ luật")
        };

        TypeFilters = new List<RewardRecordTypeFilter>
        {
            new("Tất cả loại quyết định", null),
            new("Khen thưởng", "REWARD"),
            new("Kỷ luật", "DISCIPLINE")
        };

        StatusFilters = new List<RewardStatusFilter>
        {
            new("Tất cả trạng thái", null),
            new("Bản nháp", "DRAFT"),
            new("Đã duyệt", "APPROVED"),
            new("Đã áp dụng", "APPLIED"),
            new("Đã hủy", "CANCELLED")
        };

        _selectedRecordType = RecordTypes[0];
        _selectedTypeFilter = TypeFilters[0];
        _selectedStatusFilter = StatusFilters[0];
        _decisionDate = DateTime.Today;
        _effectiveDate = DateTime.Today;

        SearchCommand = new RelayCommand(
            async _ => await LoadDecisionsAsync());

        ClearSearchCommand = new RelayCommand(
            async _ => await ClearSearchAsync());

        NewCommand = new RelayCommand(
            _ => StartNew());

        GenerateDecisionCodeCommand = new RelayCommand(
            async _ => await GenerateDecisionCodeAsync());

        SaveCommand = new RelayCommand(
            async _ => await SaveDecisionAsync());

        ApproveCommand = new RelayCommand(
            async _ => await ApproveDecisionAsync());

        CancelDecisionCommand = new RelayCommand(
            async _ => await CancelDecisionAsync());

        SelectMatchingForApplyCommand = new RelayCommand(
            _ => SelectMatchingForApply());

        ClearApplySelectionCommand = new RelayCommand(
            _ => ClearApplySelection());

        ApplyToSalaryCommand = new RelayCommand(
            async _ => await ApplyToSalaryAsync());

        ReloadCommand = new RelayCommand(
            async _ => await ReloadAllAsync());
    }

    public ObservableCollection<RewardDisciplineRowItem> Decisions { get; } = [];
    public ObservableCollection<RewardEmployeeOption> EmployeeOptions { get; } = [];
    public ObservableCollection<RewardDepartmentOption> DepartmentFilters { get; } = [];
    public ObservableCollection<RewardSalaryOption> SalaryOptions { get; } = [];

    public IReadOnlyList<RewardRecordTypeOption> RecordTypes { get; }
    public IReadOnlyList<RewardRecordTypeFilter> TypeFilters { get; }
    public IReadOnlyList<RewardStatusFilter> StatusFilters { get; }

    public ICommand SearchCommand { get; }
    public ICommand ClearSearchCommand { get; }
    public ICommand NewCommand { get; }
    public ICommand GenerateDecisionCodeCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand ApproveCommand { get; }
    public ICommand CancelDecisionCommand { get; }
    public ICommand SelectMatchingForApplyCommand { get; }
    public ICommand ClearApplySelectionCommand { get; }
    public ICommand ApplyToSalaryCommand { get; }
    public ICommand ReloadCommand { get; }

    public bool CanView =>
        _roleCode is "ADMIN" or "HR" or "MANAGER" or "EMPLOYEE";

    public bool CanCreate =>
        _roleCode is "ADMIN" or "HR" or "MANAGER";

    public bool CanApproveAndApply =>
        _roleCode is "ADMIN" or "HR";

    public bool IsManager => _roleCode == "MANAGER";
    public bool IsEmployee => _roleCode == "EMPLOYEE";

    public string PermissionText => _roleCode switch
    {
        "ADMIN" => "Quyền hiện tại: Toàn quyền tạo, duyệt, áp dụng và hủy quyết định.",
        "HR" => "Quyền hiện tại: Tạo, duyệt và áp dụng quyết định vào bảng lương.",
        "MANAGER" => "Quyền hiện tại: Đề xuất quyết định cho cấp dưới và theo dõi phạm vi phụ trách.",
        "EMPLOYEE" => "Quyền hiện tại: Chỉ xem quyết định khen thưởng/kỷ luật cá nhân.",
        _ => "Không có quyền truy cập phân hệ thưởng/kỷ luật."
    };

    public RewardDisciplineRowItem? SelectedDecision
    {
        get => _selectedDecision;
        set
        {
            if (!SetProperty(ref _selectedDecision, value))
            {
                return;
            }

            if (value is not null)
            {
                ApplySelectedDecision(value);
            }

            NotifyFormStateChanged();
        }
    }

    public RewardEmployeeOption? SelectedEmployee
    {
        get => _selectedEmployee;
        set => SetProperty(ref _selectedEmployee, value);
    }

    public RewardRecordTypeOption? SelectedRecordType
    {
        get => _selectedRecordType;
        set => SetProperty(ref _selectedRecordType, value);
    }

    public RewardDepartmentOption? SelectedDepartmentFilter
    {
        get => _selectedDepartmentFilter;
        set => SetProperty(ref _selectedDepartmentFilter, value);
    }

    public RewardRecordTypeFilter? SelectedTypeFilter
    {
        get => _selectedTypeFilter;
        set => SetProperty(ref _selectedTypeFilter, value);
    }

    public RewardStatusFilter? SelectedStatusFilter
    {
        get => _selectedStatusFilter;
        set => SetProperty(ref _selectedStatusFilter, value);
    }

    public RewardSalaryOption? SelectedSalaryOption
    {
        get => _selectedSalaryOption;
        set
        {
            if (SetProperty(ref _selectedSalaryOption, value))
            {
                OnPropertyChanged(nameof(SelectedSalaryDescription));
                OnPropertyChanged(nameof(CanApplySelected));
            }
        }
    }

    public string SearchText
    {
        get => _searchText;
        set => SetProperty(ref _searchText, value);
    }

    public DateTime? EffectiveMonth
    {
        get => _effectiveMonth;
        set => SetProperty(ref _effectiveMonth, value);
    }

    public string DecisionCode
    {
        get => _decisionCode;
        set => SetProperty(ref _decisionCode, value);
    }

    public string Title
    {
        get => _title;
        set => SetProperty(ref _title, value);
    }

    public string Reason
    {
        get => _reason;
        set => SetProperty(ref _reason, value);
    }

    public string AmountText
    {
        get => _amountText;
        set
        {
            if (SetProperty(ref _amountText, value))
            {
                OnPropertyChanged(nameof(AmountPreviewText));
            }
        }
    }

    public DateTime? DecisionDate
    {
        get => _decisionDate;
        set => SetProperty(ref _decisionDate, value);
    }

    public DateTime? EffectiveDate
    {
        get => _effectiveDate;
        set => SetProperty(ref _effectiveDate, value);
    }

    public string Note
    {
        get => _note;
        set => SetProperty(ref _note, value);
    }

    public bool IsExistingDecision => _editingDecisionId > 0;
    public bool IsDraft => SelectedDecision?.Status == "DRAFT";
    public bool IsApproved => SelectedDecision?.Status == "APPROVED";
    public bool IsApplied => SelectedDecision?.Status == "APPLIED";
    public bool IsCancelled => SelectedDecision?.Status == "CANCELLED";

    public bool IsManagerTargetInScope =>
        SelectedDecision is not null
        && SelectedDecision.EmployeeId != _currentEmployeeId
        && (SelectedDecision.EmployeeManagerId == _currentEmployeeId
            || SelectedDecision.DepartmentManagerEmployeeId == _currentEmployeeId);

    public bool CanEditDraft
    {
        get
        {
            if (IsBusy)
            {
                return false;
            }

            if (!IsExistingDecision)
            {
                return CanCreate;
            }

            if (!IsDraft)
            {
                return false;
            }

            if (CanApproveAndApply)
            {
                return true;
            }

            return IsManager && IsManagerTargetInScope;
        }
    }

    public bool CanSelectEmployee =>
        CanEditDraft && !IsExistingDecision;

    public bool CanApproveSelected =>
        CanApproveAndApply
        && IsDraft
        && !IsBusy
        && SelectedDecision?.EmployeeId != _currentEmployeeId;

    public bool CanCancelSelected
    {
        get
        {
            if (IsBusy || SelectedDecision is null)
            {
                return false;
            }

            if (CanApproveAndApply)
            {
                return SelectedDecision.Status is "DRAFT" or "APPROVED";
            }

            return IsManager
                   && SelectedDecision.Status == "DRAFT"
                   && IsManagerTargetInScope;
        }
    }

    public bool ShowApplicationPanel => CanApproveAndApply;

    public int SelectedForApplyCount =>
        Decisions.Count(item => item.IsSelectedForApply);

    public bool CanApplySelected =>
        CanApproveAndApply
        && !IsBusy
        && SelectedSalaryOption is not null
        && SelectedForApplyCount > 0;

    public string SelectedForApplyCountText =>
        $"Đã chọn {SelectedForApplyCount:N0} quyết định";

    public string SelectedSalaryDescription =>
        SelectedSalaryOption is null
            ? "Chưa chọn bảng lương DRAFT."
            : $"{SelectedSalaryOption.EmployeeDisplayName} · kỳ "
              + $"{SelectedSalaryOption.PeriodText} · thực nhận hiện tại "
              + $"{SelectedSalaryOption.NetSalaryText}.";

    public string FormTitle =>
        IsExistingDecision
            ? "Chi tiết quyết định"
            : "Lập quyết định thưởng/kỷ luật";

    public string FormDescription =>
        IsExistingDecision
            ? $"{SelectedDecision?.DecisionCode} · {SelectedDecision?.StatusText}"
            : "Quyết định mới được lưu ở trạng thái DRAFT.";

    public string SaveButtonText =>
        IsExistingDecision
            ? "Lưu thay đổi"
            : "Tạo bản nháp";

    public string AmountPreviewText =>
        TryParseDecimal(AmountText, out decimal amount)
            ? FormatMoney(amount)
            : "Chưa nhập số tiền hợp lệ";

    public string ApprovedByText =>
        SelectedDecision?.ApprovedByDisplayName ?? "Chưa được duyệt";

    public string ApprovedAtText =>
        SelectedDecision?.ApprovedAt is DateTime approvedAt
            ? ToLocalDisplay(approvedAt)
            : "Chưa được duyệt";

    public string AppliedSalaryText =>
        SelectedDecision?.AppliedSalaryId is null
            ? "Chưa áp dụng vào bảng lương"
            : $"Bảng lương #{SelectedDecision.AppliedSalaryId} · kỳ "
              + $"{SelectedDecision.AppliedSalaryPeriod!.Value:MM/yyyy}";

    public string CreatedAtText =>
        SelectedDecision is null
            ? "Chưa có dữ liệu"
            : ToLocalDisplay(SelectedDecision.CreatedAt);

    public string UpdatedAtText =>
        SelectedDecision is null
            ? "Chưa có dữ liệu"
            : ToLocalDisplay(SelectedDecision.UpdatedAt);

    public string TotalCountText => _totalCount.ToString("N0");
    public string DraftCountText => _draftCount.ToString("N0");
    public string ApprovedCountText => _approvedCount.ToString("N0");
    public string AppliedCountText => _appliedCount.ToString("N0");
    public string CancelledCountText => _cancelledCount.ToString("N0");
    public string RewardTotalText => FormatMoney(_rewardTotal);
    public string DisciplineTotalText => FormatMoney(_disciplineTotal);
    public string DecisionCountText => $"{Decisions.Count:N0} quyết định";

    public string LoadingText =>
        IsBusy
            ? "Đang xử lý dữ liệu..."
            : $"Đang hiển thị {Decisions.Count:N0} quyết định.";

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
            if (SetProperty(ref _errorMessage, value))
            {
                OnPropertyChanged(nameof(HasError));
            }
        }
    }

    public bool HasError =>
        !string.IsNullOrWhiteSpace(ErrorMessage);

    public string SuccessMessage
    {
        get => _successMessage;
        private set
        {
            if (SetProperty(ref _successMessage, value))
            {
                OnPropertyChanged(nameof(HasSuccess));
            }
        }
    }

    public bool HasSuccess =>
        !string.IsNullOrWhiteSpace(SuccessMessage);

    public async Task LoadAsync()
    {
        if (!CanView)
        {
            ErrorMessage =
                "Tài khoản hiện tại không có quyền truy cập thưởng/kỷ luật.";
            return;
        }

        await LoadLookupDataAsync();
        await LoadSalaryOptionsAsync();
        await LoadDecisionsAsync();
    }

    private async Task ReloadAllAsync()
    {
        await LoadLookupDataAsync();
        await LoadSalaryOptionsAsync();
        await LoadDecisionsAsync(SelectedDecision?.RewardDisciplineId);
    }

    private async Task LoadLookupDataAsync()
    {
        await using QuanLyNhanSuContext context =
            App.CreateDbContext();

        IQueryable<Employee> employeeQuery =
            context.Employees
                .AsNoTracking()
                .Where(employee =>
                    employee.EmploymentStatus != "RESIGNED");

        employeeQuery = _roleCode switch
        {
            "ADMIN" or "HR" => employeeQuery,

            "MANAGER" => employeeQuery.Where(employee =>
                employee.EmployeeId != _currentEmployeeId
                && (employee.ManagerId == _currentEmployeeId
                    || employee.DepartmentNavigation.ManagerEmployeeId
                        == _currentEmployeeId)),

            _ => employeeQuery.Where(employee =>
                employee.EmployeeId == _currentEmployeeId)
        };

        List<RewardEmployeeOption> employees =
            await employeeQuery
                .OrderBy(employee => employee.FullName)
                .Select(employee => new RewardEmployeeOption(
                    employee.EmployeeId,
                    employee.EmployeeCode,
                    employee.FullName,
                    employee.DepartmentId,
                    employee.DepartmentNavigation.DepartmentName,
                    employee.Position.PositionName,
                    employee.ManagerId,
                    employee.DepartmentNavigation.ManagerEmployeeId,
                    employee.EmploymentStatus))
                .ToListAsync();

        EmployeeOptions.Clear();
        foreach (RewardEmployeeOption employee in employees)
        {
            EmployeeOptions.Add(employee);
        }

        IQueryable<Department> departmentQuery =
            context.Departments.AsNoTracking();

        departmentQuery = _roleCode switch
        {
            "ADMIN" or "HR" => departmentQuery,

            "MANAGER" => departmentQuery.Where(department =>
                department.ManagerEmployeeId == _currentEmployeeId),

            "EMPLOYEE" => departmentQuery.Where(department =>
                department.DepartmentId == App.CurrentUser.DepartmentId),

            _ => departmentQuery.Where(_ => false)
        };

        List<RewardDepartmentOption> departments =
            await departmentQuery
                .OrderBy(department => department.DepartmentName)
                .Select(department => new RewardDepartmentOption(
                    department.DepartmentId,
                    department.DepartmentCode,
                    department.DepartmentName))
                .ToListAsync();

        DepartmentFilters.Clear();
        DepartmentFilters.Add(
            new RewardDepartmentOption(
                null,
                string.Empty,
                "Tất cả phòng ban"));

        foreach (RewardDepartmentOption department in departments)
        {
            DepartmentFilters.Add(department);
        }

        SelectedDepartmentFilter = DepartmentFilters[0];
    }

    private async Task LoadSalaryOptionsAsync()
    {
        SalaryOptions.Clear();
        SelectedSalaryOption = null;

        if (!CanApproveAndApply)
        {
            return;
        }

        await using QuanLyNhanSuContext context =
            App.CreateDbContext();

        List<RewardSalaryOption> salaries =
            await context.Salaries
                .AsNoTracking()
                .Where(salary => salary.SalaryStatus == "DRAFT")
                .OrderByDescending(salary => salary.SalaryPeriod)
                .ThenBy(salary => salary.Employee.FullName)
                .Select(salary => new RewardSalaryOption(
                    salary.SalaryId,
                    salary.EmployeeId,
                    salary.Employee.EmployeeCode,
                    salary.Employee.FullName,
                    salary.Employee.DepartmentNavigation.DepartmentName,
                    salary.SalaryPeriod,
                    salary.RewardAmount,
                    salary.DisciplineDeduction,
                    salary.NetSalary))
                .ToListAsync();

        foreach (RewardSalaryOption salary in salaries)
        {
            SalaryOptions.Add(salary);
        }
    }

    private async Task LoadDecisionsAsync(
        long? selectDecisionId = null)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        ClearMessages();

        try
        {
            await using QuanLyNhanSuContext context =
                App.CreateDbContext();

            IQueryable<Rewarddiscipline> scopedQuery =
                ApplyRoleScope(
                    context.Rewarddisciplines.AsNoTracking());

            await LoadKpiAsync(scopedQuery);

            IQueryable<Rewarddiscipline> query = scopedQuery;
            string keyword = SearchText.Trim();

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                string pattern = $"%{keyword}%";

                query = query.Where(item =>
                    EF.Functions.ILike(item.DecisionCode, pattern)
                    || EF.Functions.ILike(item.Title, pattern)
                    || EF.Functions.ILike(item.Reason, pattern)
                    || EF.Functions.ILike(
                        item.Employee.EmployeeCode,
                        pattern)
                    || EF.Functions.ILike(
                        item.Employee.FullName,
                        pattern)
                    || EF.Functions.ILike(
                        item.Employee.DepartmentNavigation.DepartmentName,
                        pattern)
                    || (item.ApprovedByNavigation != null
                        && EF.Functions.ILike(
                            item.ApprovedByNavigation.FullName,
                            pattern)));
            }

            if (SelectedDepartmentFilter?.DepartmentId
                is long departmentId)
            {
                query = query.Where(item =>
                    item.Employee.DepartmentId == departmentId);
            }

            if (SelectedTypeFilter?.Code is string typeCode)
            {
                query = query.Where(item =>
                    item.RecordType == typeCode);
            }

            if (SelectedStatusFilter?.Code is string statusCode)
            {
                query = query.Where(item =>
                    item.RewardDisciplineStatus == statusCode);
            }

            if (EffectiveMonth.HasValue)
            {
                DateOnly monthStart = new(
                    EffectiveMonth.Value.Year,
                    EffectiveMonth.Value.Month,
                    1);

                DateOnly nextMonth = monthStart.AddMonths(1);

                query = query.Where(item =>
                    item.EffectiveDate >= monthStart
                    && item.EffectiveDate < nextMonth);
            }

            List<RewardDisciplineRowItem> rows =
                await query
                    .OrderBy(item =>
                        item.RewardDisciplineStatus != "APPROVED")
                    .ThenByDescending(item => item.DecisionDate)
                    .ThenByDescending(item => item.CreatedAt)
                    .Select(item => new RewardDisciplineRowItem
                    {
                        RewardDisciplineId =
                            item.RewardDisciplineId,

                        EmployeeId = item.EmployeeId,
                        EmployeeCode = item.Employee.EmployeeCode,
                        EmployeeFullName = item.Employee.FullName,
                        EmployeeDisplayName =
                            item.Employee.EmployeeCode
                            + " - "
                            + item.Employee.FullName,

                        DepartmentId =
                            item.Employee.DepartmentId,

                        DepartmentName =
                            item.Employee.DepartmentNavigation.DepartmentName,

                        PositionName =
                            item.Employee.Position.PositionName,

                        EmployeeManagerId =
                            item.Employee.ManagerId,

                        DepartmentManagerEmployeeId =
                            item.Employee.DepartmentNavigation.ManagerEmployeeId,

                        RecordType = item.RecordType,
                        DecisionCode = item.DecisionCode,
                        Title = item.Title,
                        Reason = item.Reason,
                        Amount = item.Amount,
                        DecisionDate = item.DecisionDate,
                        EffectiveDate = item.EffectiveDate,
                        Status = item.RewardDisciplineStatus,
                        ApprovedBy = item.ApprovedBy,

                        ApprovedByDisplayName =
                            item.ApprovedByNavigation == null
                                ? "Chưa duyệt"
                                : item.ApprovedByNavigation.EmployeeCode
                                  + " - "
                                  + item.ApprovedByNavigation.FullName,

                        ApprovedAt = item.ApprovedAt,
                        AppliedSalaryId = item.AppliedSalaryId,

                        AppliedSalaryPeriod =
                            item.AppliedSalary == null
                                ? null
                                : item.AppliedSalary.SalaryPeriod,

                        Note = item.Note,
                        CreatedAt = item.CreatedAt,
                        UpdatedAt = item.UpdatedAt
                    })
                    .ToListAsync();

            foreach (RewardDisciplineRowItem oldRow in Decisions)
            {
                oldRow.PropertyChanged -= DecisionRow_PropertyChanged;
            }

            Decisions.Clear();

            foreach (RewardDisciplineRowItem row in rows)
            {
                ApplyRowAppearance(row);
                row.PropertyChanged += DecisionRow_PropertyChanged;
                Decisions.Add(row);
            }

            NotifyCountChanged();
            NotifyApplySelectionChanged();

            if (selectDecisionId.HasValue)
            {
                SelectedDecision = Decisions.FirstOrDefault(item =>
                    item.RewardDisciplineId == selectDecisionId.Value);
            }
            else if (SelectedDecision is not null)
            {
                SelectedDecision = Decisions.FirstOrDefault(item =>
                    item.RewardDisciplineId
                    == SelectedDecision.RewardDisciplineId);
            }
            else
            {
                SelectedDecision = Decisions.FirstOrDefault();
            }
        }
        catch (Exception exception)
        {
            ErrorMessage =
                "Không thể tải danh sách quyết định.\n"
                + GetReadableExceptionMessage(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private IQueryable<Rewarddiscipline> ApplyRoleScope(
        IQueryable<Rewarddiscipline> query)
    {
        return _roleCode switch
        {
            "ADMIN" or "HR" => query,

            "MANAGER" => query.Where(item =>
                item.EmployeeId == _currentEmployeeId
                || item.Employee.ManagerId == _currentEmployeeId
                || item.Employee.DepartmentNavigation.ManagerEmployeeId
                    == _currentEmployeeId),

            "EMPLOYEE" => query.Where(item =>
                item.EmployeeId == _currentEmployeeId),

            _ => query.Where(_ => false)
        };
    }

    private async Task LoadKpiAsync(
        IQueryable<Rewarddiscipline> query)
    {
        _totalCount = await query.CountAsync();

        _draftCount = await query.CountAsync(item =>
            item.RewardDisciplineStatus == "DRAFT");

        _approvedCount = await query.CountAsync(item =>
            item.RewardDisciplineStatus == "APPROVED");

        _appliedCount = await query.CountAsync(item =>
            item.RewardDisciplineStatus == "APPLIED");

        _cancelledCount = await query.CountAsync(item =>
            item.RewardDisciplineStatus == "CANCELLED");

        _rewardTotal = await query
            .Where(item =>
                item.RecordType == "REWARD"
                && item.RewardDisciplineStatus != "CANCELLED")
            .SumAsync(item => (decimal?)item.Amount)
            ?? 0m;

        _disciplineTotal = await query
            .Where(item =>
                item.RecordType == "DISCIPLINE"
                && item.RewardDisciplineStatus != "CANCELLED")
            .SumAsync(item => (decimal?)item.Amount)
            ?? 0m;

        OnPropertyChanged(nameof(TotalCountText));
        OnPropertyChanged(nameof(DraftCountText));
        OnPropertyChanged(nameof(ApprovedCountText));
        OnPropertyChanged(nameof(AppliedCountText));
        OnPropertyChanged(nameof(CancelledCountText));
        OnPropertyChanged(nameof(RewardTotalText));
        OnPropertyChanged(nameof(DisciplineTotalText));
    }

    private async Task ClearSearchAsync()
    {
        SearchText = string.Empty;
        EffectiveMonth = null;
        SelectedDepartmentFilter = DepartmentFilters.FirstOrDefault();
        SelectedTypeFilter = TypeFilters[0];
        SelectedStatusFilter = StatusFilters[0];
        await LoadDecisionsAsync();
    }

    private void StartNew()
    {
        if (!CanCreate)
        {
            return;
        }

        _selectedDecision = null;
        OnPropertyChanged(nameof(SelectedDecision));

        _editingDecisionId = 0;
        SelectedEmployee = EmployeeOptions.FirstOrDefault();
        SelectedRecordType = RecordTypes[0];
        DecisionCode = string.Empty;
        Title = string.Empty;
        Reason = string.Empty;
        AmountText = string.Empty;
        DecisionDate = DateTime.Today;
        EffectiveDate = DateTime.Today;
        Note = string.Empty;

        ClearMessages();
        NotifyFormStateChanged();
    }

    private async Task GenerateDecisionCodeAsync()
    {
        if (!CanEditDraft || SelectedRecordType is null)
        {
            return;
        }

        ClearMessages();

        try
        {
            string prefix =
                SelectedRecordType.Code == "REWARD"
                    ? "KT"
                    : "KL";

            DateTime codeDate =
                DecisionDate?.Date ?? DateTime.Today;

            string baseCode =
                $"{prefix}-{codeDate:yyyyMMdd}-";

            await using QuanLyNhanSuContext context =
                App.CreateDbContext();

            List<string> existingCodes =
                await context.Rewarddisciplines
                    .AsNoTracking()
                    .Where(item =>
                        item.DecisionCode.StartsWith(baseCode))
                    .Select(item => item.DecisionCode)
                    .ToListAsync();

            int nextNumber = existingCodes
                .Select(code => code.Length > baseCode.Length
                    && int.TryParse(
                        code[baseCode.Length..],
                        out int number)
                        ? number
                        : 0)
                .DefaultIfEmpty(0)
                .Max()
                + 1;

            DecisionCode =
                $"{baseCode}{nextNumber:0000}";
        }
        catch (Exception exception)
        {
            ErrorMessage =
                "Không thể tạo mã quyết định gợi ý.\n"
                + GetReadableExceptionMessage(exception);
        }
    }

    private void ApplySelectedDecision(
        RewardDisciplineRowItem decision)
    {
        _editingDecisionId = decision.RewardDisciplineId;

        RewardEmployeeOption? employeeOption =
            EmployeeOptions.FirstOrDefault(employee =>
                employee.EmployeeId == decision.EmployeeId);

        if (employeeOption is null)
        {
            employeeOption = new RewardEmployeeOption(
                decision.EmployeeId,
                decision.EmployeeCode,
                decision.EmployeeFullName,
                decision.DepartmentId,
                decision.DepartmentName,
                decision.PositionName,
                decision.EmployeeManagerId,
                decision.DepartmentManagerEmployeeId,
                "RESIGNED");

            EmployeeOptions.Add(employeeOption);
        }

        SelectedEmployee = employeeOption;

        SelectedRecordType = RecordTypes.FirstOrDefault(type =>
            type.Code == decision.RecordType);

        DecisionCode = decision.DecisionCode;
        Title = decision.Title;
        Reason = decision.Reason;
        AmountText = FormatDecimal(decision.Amount);
        DecisionDate = decision.DecisionDate.ToDateTime(TimeOnly.MinValue);
        EffectiveDate = decision.EffectiveDate.ToDateTime(TimeOnly.MinValue);
        Note = decision.Note ?? string.Empty;

        ClearMessages();
        NotifyFormStateChanged();
    }

    private async Task SaveDecisionAsync()
    {
        if (!CanEditDraft || IsBusy)
        {
            return;
        }

        IsBusy = true;
        ClearMessages();

        try
        {
            await using QuanLyNhanSuContext context =
                App.CreateDbContext();

            RewardDecisionInput? input =
                await ValidateAndBuildInputAsync(context);

            if (input is null)
            {
                return;
            }

            bool wasExisting = IsExistingDecision;
            Rewarddiscipline decision;

            if (wasExisting)
            {
                decision = await context.Rewarddisciplines
                    .SingleOrDefaultAsync(item =>
                        item.RewardDisciplineId == _editingDecisionId)
                    ?? throw new InvalidOperationException(
                        "Quyết định cần cập nhật không còn tồn tại.");

                if (decision.RewardDisciplineStatus != "DRAFT")
                {
                    throw new InvalidOperationException(
                        "Chỉ quyết định DRAFT mới được sửa.");
                }

                await EnsureManagerMayOperateEmployeeAsync(
                    context,
                    decision.EmployeeId);
            }
            else
            {
                decision = new Rewarddiscipline
                {
                    RewardDisciplineStatus = "DRAFT"
                };

                context.Rewarddisciplines.Add(decision);
            }

            decision.EmployeeId = input.EmployeeId;
            decision.RecordType = input.RecordType;
            decision.DecisionCode = input.DecisionCode;
            decision.Title = input.Title;
            decision.Reason = input.Reason;
            decision.Amount = input.Amount;
            decision.DecisionDate = input.DecisionDate;
            decision.EffectiveDate = input.EffectiveDate;
            decision.Note = input.Note!;
            decision.RewardDisciplineStatus = "DRAFT";
            decision.ApprovedBy = null;
            decision.ApprovedAt = null;
            decision.AppliedSalaryId = null;

            await context.SaveChangesAsync();

            long decisionId = decision.RewardDisciplineId;
            IsBusy = false;
            await LoadDecisionsAsync(decisionId);

            SuccessMessage = wasExisting
                ? "Đã cập nhật quyết định DRAFT."
                : "Đã tạo quyết định DRAFT. Quyết định phải được ADMIN hoặc HR duyệt trước khi áp dụng lương.";
        }
        catch (Exception exception)
        {
            ErrorMessage =
                "Không thể lưu quyết định.\n"
                + GetReadableExceptionMessage(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ApproveDecisionAsync()
    {
        if (!CanApproveSelected
            || SelectedDecision is null
            || IsBusy)
        {
            return;
        }

        MessageBoxResult confirmation = MessageBox.Show(
            $"Duyệt quyết định {SelectedDecision.DecisionCode}?\n\n"
            + $"Nhân viên: {SelectedDecision.EmployeeDisplayName}\n"
            + $"Loại: {SelectedDecision.RecordTypeText}\n"
            + $"Số tiền: {SelectedDecision.AmountText}",
            "Xác nhận duyệt quyết định",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (confirmation != MessageBoxResult.Yes)
        {
            return;
        }

        IsBusy = true;
        ClearMessages();

        try
        {
            await using QuanLyNhanSuContext context =
                App.CreateDbContext();

            Rewarddiscipline decision =
                await context.Rewarddisciplines
                    .SingleOrDefaultAsync(item =>
                        item.RewardDisciplineId
                        == SelectedDecision.RewardDisciplineId)
                ?? throw new InvalidOperationException(
                    "Quyết định không còn tồn tại.");

            if (decision.RewardDisciplineStatus != "DRAFT")
            {
                throw new InvalidOperationException(
                    "Chỉ quyết định DRAFT mới được duyệt.");
            }

            if (decision.EmployeeId == _currentEmployeeId)
            {
                throw new InvalidOperationException(
                    "Nhân viên không được tự duyệt quyết định của chính mình.");
            }

            decision.RewardDisciplineStatus = "APPROVED";
            decision.ApprovedBy = _currentEmployeeId;
            decision.ApprovedAt = DateTime.UtcNow;
            decision.AppliedSalaryId = null;

            await context.SaveChangesAsync();

            long decisionId = decision.RewardDisciplineId;
            IsBusy = false;
            await LoadDecisionsAsync(decisionId);

            SuccessMessage =
                "Đã duyệt quyết định. Có thể chọn bảng lương DRAFT cùng nhân viên và kỳ hiệu lực để áp dụng.";
        }
        catch (Exception exception)
        {
            ErrorMessage =
                "Không thể duyệt quyết định.\n"
                + GetReadableExceptionMessage(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task CancelDecisionAsync()
    {
        if (!CanCancelSelected
            || SelectedDecision is null
            || IsBusy)
        {
            return;
        }

        MessageBoxResult confirmation = MessageBox.Show(
            $"Hủy quyết định {SelectedDecision.DecisionCode}?\n\n"
            + "Bản ghi không bị xóa mà chuyển sang CANCELLED.",
            "Xác nhận hủy quyết định",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (confirmation != MessageBoxResult.Yes)
        {
            return;
        }

        IsBusy = true;
        ClearMessages();

        try
        {
            await using QuanLyNhanSuContext context =
                App.CreateDbContext();

            Rewarddiscipline decision =
                await context.Rewarddisciplines
                    .SingleOrDefaultAsync(item =>
                        item.RewardDisciplineId
                        == SelectedDecision.RewardDisciplineId)
                ?? throw new InvalidOperationException(
                    "Quyết định không còn tồn tại.");

            if (decision.RewardDisciplineStatus
                is not ("DRAFT" or "APPROVED"))
            {
                throw new InvalidOperationException(
                    "Chỉ quyết định DRAFT hoặc APPROVED chưa áp dụng mới được hủy.");
            }

            if (decision.AppliedSalaryId.HasValue)
            {
                throw new InvalidOperationException(
                    "Quyết định đã áp dụng vào bảng lương nên không thể hủy.");
            }

            await EnsureManagerMayOperateEmployeeAsync(
                context,
                decision.EmployeeId,
                allowAdminHrWithoutCheck: true);

            decision.RewardDisciplineStatus = "CANCELLED";
            decision.AppliedSalaryId = null;

            await context.SaveChangesAsync();

            long decisionId = decision.RewardDisciplineId;
            IsBusy = false;
            await LoadDecisionsAsync(decisionId);

            SuccessMessage =
                "Đã chuyển quyết định sang CANCELLED.";
        }
        catch (Exception exception)
        {
            ErrorMessage =
                "Không thể hủy quyết định.\n"
                + GetReadableExceptionMessage(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void SelectMatchingForApply()
    {
        ClearMessages();

        if (!CanApproveAndApply)
        {
            return;
        }

        if (SelectedSalaryOption is null)
        {
            ErrorMessage =
                "Vui lòng chọn một bảng lương DRAFT trước.";
            return;
        }

        ClearApplySelection();

        foreach (RewardDisciplineRowItem decision in Decisions)
        {
            DateOnly effectivePeriod = new(
                decision.EffectiveDate.Year,
                decision.EffectiveDate.Month,
                1);

            if (decision.Status == "APPROVED"
                && decision.EmployeeId
                    == SelectedSalaryOption.EmployeeId
                && effectivePeriod
                    == SelectedSalaryOption.SalaryPeriod)
            {
                decision.IsSelectedForApply = true;
            }
        }

        if (SelectedForApplyCount == 0)
        {
            ErrorMessage =
                "Không có quyết định APPROVED đang hiển thị phù hợp với nhân viên và kỳ lương đã chọn.";
        }
    }

    private void ClearApplySelection()
    {
        foreach (RewardDisciplineRowItem decision in Decisions)
        {
            decision.IsSelectedForApply = false;
        }

        NotifyApplySelectionChanged();
    }

    private async Task ApplyToSalaryAsync()
    {
        if (!CanApplySelected
            || SelectedSalaryOption is null
            || IsBusy)
        {
            return;
        }

        long[] selectedIds = Decisions
            .Where(item => item.IsSelectedForApply)
            .Select(item => item.RewardDisciplineId)
            .ToArray();

        decimal rewardTotal = Decisions
            .Where(item =>
                item.IsSelectedForApply
                && item.RecordType == "REWARD")
            .Sum(item => item.Amount);

        decimal disciplineTotal = Decisions
            .Where(item =>
                item.IsSelectedForApply
                && item.RecordType == "DISCIPLINE")
            .Sum(item => item.Amount);

        MessageBoxResult confirmation = MessageBox.Show(
            $"Áp dụng {selectedIds.Length:N0} quyết định vào bảng lương "
            + $"{SelectedSalaryOption.EmployeeDisplayName} kỳ "
            + $"{SelectedSalaryOption.PeriodText}?\n\n"
            + $"Cộng thưởng: {FormatMoney(rewardTotal)}\n"
            + $"Khấu trừ kỷ luật: {FormatMoney(disciplineTotal)}\n\n"
            + "Thao tác được thực hiện trong một transaction.",
            "Xác nhận áp dụng vào bảng lương",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (confirmation != MessageBoxResult.Yes)
        {
            return;
        }

        IsBusy = true;
        ClearMessages();

        try
        {
            await using QuanLyNhanSuContext context =
                App.CreateDbContext();

            RewardDisciplineApplyResult result =
                await _applicationService.ApplyToSalaryAsync(
                    context,
                    SelectedSalaryOption.SalaryId,
                    selectedIds);

            IsBusy = false;
            await LoadSalaryOptionsAsync();
            await LoadDecisionsAsync();

            SuccessMessage =
                $"Đã áp dụng {result.AppliedDecisionCount:N0} quyết định. "
                + $"Cộng thưởng {FormatMoney(result.RewardTotal)}, "
                + $"khấu trừ kỷ luật {FormatMoney(result.DisciplineTotal)}. "
                + $"Thực nhận dự kiến mới: {FormatMoney(result.NetPreview)}.";
        }
        catch (Exception exception)
        {
            ErrorMessage =
                "Không thể áp dụng quyết định vào bảng lương.\n"
                + GetReadableExceptionMessage(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task<RewardDecisionInput?> ValidateAndBuildInputAsync(
        QuanLyNhanSuContext context)
    {
        List<string> errors = [];

        if (SelectedEmployee is null)
        {
            errors.Add("Vui lòng chọn nhân viên.");
        }

        if (SelectedRecordType is null)
        {
            errors.Add("Vui lòng chọn loại quyết định.");
        }

        string code = DecisionCode.Trim().ToUpperInvariant();
        string title = Title.Trim();
        string reason = Reason.Trim();
        string? note = NullIfWhiteSpace(Note);

        if (string.IsNullOrWhiteSpace(code))
        {
            errors.Add("Mã quyết định không được để trống.");
        }
        else if (code.Length > 30)
        {
            errors.Add("Mã quyết định không được vượt quá 30 ký tự.");
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            errors.Add("Tiêu đề quyết định không được để trống.");
        }
        else if (title.Length > 150)
        {
            errors.Add("Tiêu đề không được vượt quá 150 ký tự.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            errors.Add("Lý do không được để trống.");
        }

        if (!TryParseDecimal(AmountText, out decimal amount)
            || amount <= 0)
        {
            errors.Add("Số tiền phải là số lớn hơn 0.");
        }

        if (!DecisionDate.HasValue)
        {
            errors.Add("Vui lòng chọn ngày quyết định.");
        }

        if (!EffectiveDate.HasValue)
        {
            errors.Add("Vui lòng chọn ngày hiệu lực.");
        }

        DateOnly? decisionDate = DecisionDate.HasValue
            ? DateOnly.FromDateTime(DecisionDate.Value)
            : null;

        DateOnly? effectiveDate = EffectiveDate.HasValue
            ? DateOnly.FromDateTime(EffectiveDate.Value)
            : null;

        if (decisionDate.HasValue
            && effectiveDate.HasValue
            && effectiveDate.Value < decisionDate.Value)
        {
            errors.Add(
                "Ngày hiệu lực không được trước ngày ban hành quyết định.");
        }

        if (!string.IsNullOrWhiteSpace(code))
        {
            long currentId = _editingDecisionId;

            bool duplicatedCode =
                await context.Rewarddisciplines
                    .AsNoTracking()
                    .AnyAsync(item =>
                        item.RewardDisciplineId != currentId
                        && item.DecisionCode == code);

            if (duplicatedCode)
            {
                errors.Add("Mã quyết định đã tồn tại.");
            }
        }

        if (SelectedEmployee is not null)
        {
            bool employeeExists =
                await context.Employees
                    .AsNoTracking()
                    .AnyAsync(employee =>
                        employee.EmployeeId
                            == SelectedEmployee.EmployeeId
                        && employee.EmploymentStatus != "RESIGNED");

            if (!employeeExists && !IsExistingDecision)
            {
                errors.Add(
                    "Không thể lập quyết định mới cho nhân viên đã nghỉ việc hoặc không còn tồn tại.");
            }

            await EnsureManagerMayOperateEmployeeAsync(
                context,
                SelectedEmployee.EmployeeId,
                errors: errors);
        }

        if (errors.Count > 0)
        {
            ErrorMessage = string.Join(
                Environment.NewLine,
                errors.Select(error => "• " + error));

            return null;
        }

        return new RewardDecisionInput(
            SelectedEmployee!.EmployeeId,
            SelectedRecordType!.Code,
            code,
            title,
            reason,
            amount,
            decisionDate!.Value,
            effectiveDate!.Value,
            note);
    }

    private async Task EnsureManagerMayOperateEmployeeAsync(
        QuanLyNhanSuContext context,
        long employeeId,
        bool allowAdminHrWithoutCheck = true,
        List<string>? errors = null)
    {
        if (CanApproveAndApply && allowAdminHrWithoutCheck)
        {
            return;
        }

        if (!IsManager)
        {
            if (errors is not null)
            {
                errors.Add(
                    "Tài khoản hiện tại không có quyền lập hoặc sửa quyết định.");
                return;
            }

            throw new UnauthorizedAccessException(
                "Tài khoản hiện tại không có quyền thực hiện thao tác này.");
        }

        bool inScope =
            await context.Employees
                .AsNoTracking()
                .AnyAsync(employee =>
                    employee.EmployeeId == employeeId
                    && employee.EmployeeId != _currentEmployeeId
                    && (employee.ManagerId == _currentEmployeeId
                        || employee.DepartmentNavigation.ManagerEmployeeId
                            == _currentEmployeeId));

        if (inScope)
        {
            return;
        }

        if (errors is not null)
        {
            errors.Add(
                "MANAGER chỉ được đề xuất quyết định cho cấp dưới hoặc nhân viên thuộc phòng ban phụ trách.");
            return;
        }

        throw new UnauthorizedAccessException(
            "Nhân viên không thuộc phạm vi phụ trách của MANAGER.");
    }

    private void DecisionRow_PropertyChanged(
        object? sender,
        PropertyChangedEventArgs e)
    {
        if (e.PropertyName ==
            nameof(RewardDisciplineRowItem.IsSelectedForApply))
        {
            NotifyApplySelectionChanged();
        }
    }

    private void NotifyApplySelectionChanged()
    {
        OnPropertyChanged(nameof(SelectedForApplyCount));
        OnPropertyChanged(nameof(SelectedForApplyCountText));
        OnPropertyChanged(nameof(CanApplySelected));
    }

    private void NotifyCountChanged()
    {
        OnPropertyChanged(nameof(DecisionCountText));
        OnPropertyChanged(nameof(LoadingText));
    }

    private void NotifyFormStateChanged()
    {
        OnPropertyChanged(nameof(IsExistingDecision));
        OnPropertyChanged(nameof(IsDraft));
        OnPropertyChanged(nameof(IsApproved));
        OnPropertyChanged(nameof(IsApplied));
        OnPropertyChanged(nameof(IsCancelled));
        OnPropertyChanged(nameof(IsManagerTargetInScope));
        OnPropertyChanged(nameof(CanEditDraft));
        OnPropertyChanged(nameof(CanSelectEmployee));
        OnPropertyChanged(nameof(CanApproveSelected));
        OnPropertyChanged(nameof(CanCancelSelected));
        OnPropertyChanged(nameof(FormTitle));
        OnPropertyChanged(nameof(FormDescription));
        OnPropertyChanged(nameof(SaveButtonText));
        OnPropertyChanged(nameof(ApprovedByText));
        OnPropertyChanged(nameof(ApprovedAtText));
        OnPropertyChanged(nameof(AppliedSalaryText));
        OnPropertyChanged(nameof(CreatedAtText));
        OnPropertyChanged(nameof(UpdatedAtText));
        OnPropertyChanged(nameof(CanApplySelected));
    }

    private void ClearMessages()
    {
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;
    }

    private static bool TryParseDecimal(
        string? value,
        out decimal result)
    {
        return decimal.TryParse(
                   value,
                   NumberStyles.Number,
                   CultureInfo.CurrentCulture,
                   out result)
               || decimal.TryParse(
                   value,
                   NumberStyles.Number,
                   CultureInfo.InvariantCulture,
                   out result);
    }

    private static string FormatDecimal(decimal value) =>
        value.ToString("0.##", CultureInfo.CurrentCulture);

    private static string FormatMoney(decimal value) =>
        $"{value:N0} đ";

    private static string? NullIfWhiteSpace(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();

    private static string ToLocalDisplay(DateTime value)
    {
        DateTime local = value.Kind switch
        {
            DateTimeKind.Utc => value.ToLocalTime(),
            DateTimeKind.Local => value,
            _ => DateTime.SpecifyKind(
                value,
                DateTimeKind.Utc).ToLocalTime()
        };

        return local.ToString("dd/MM/yyyy HH:mm");
    }

    private static string GetReadableExceptionMessage(
        Exception exception) =>
        exception.GetBaseException().Message;

    private static Brush CreateBrush(string color) =>
        new BrushConverter().ConvertFromString(color)
            as Brush
        ?? Brushes.SteelBlue;

    private static void ApplyRowAppearance(
        RewardDisciplineRowItem row)
    {
        (row.StatusForeground, row.StatusBackground) =
            row.Status switch
            {
                "DRAFT" =>
                    (CreateBrush("#B54708"),
                     CreateBrush("#FEF0C7")),

                "APPROVED" =>
                    (CreateBrush("#175CD3"),
                     CreateBrush("#D1E9FF")),

                "APPLIED" =>
                    (CreateBrush("#027A48"),
                     CreateBrush("#D1FADF")),

                "CANCELLED" =>
                    (CreateBrush("#475467"),
                     CreateBrush("#F2F4F7")),

                _ =>
                    (CreateBrush("#475467"),
                     CreateBrush("#F2F4F7"))
            };

        (row.TypeForeground, row.TypeBackground) =
            row.RecordType switch
            {
                "REWARD" =>
                    (CreateBrush("#027A48"),
                     CreateBrush("#ECFDF3")),

                "DISCIPLINE" =>
                    (CreateBrush("#B42318"),
                     CreateBrush("#FEF3F2")),

                _ =>
                    (CreateBrush("#475467"),
                     CreateBrush("#F2F4F7"))
            };

        row.CanSelectForApply =
            row.Status == "APPROVED"
            && !row.AppliedSalaryId.HasValue;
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

public sealed class RewardDisciplineRowItem : INotifyPropertyChanged
{
    private bool _isSelectedForApply;

    public long RewardDisciplineId { get; init; }
    public long EmployeeId { get; init; }
    public string EmployeeCode { get; init; } = string.Empty;
    public string EmployeeFullName { get; init; } = string.Empty;
    public string EmployeeDisplayName { get; init; } = string.Empty;
    public long DepartmentId { get; init; }
    public string DepartmentName { get; init; } = string.Empty;
    public string PositionName { get; init; } = string.Empty;
    public long? EmployeeManagerId { get; init; }
    public long? DepartmentManagerEmployeeId { get; init; }
    public string RecordType { get; init; } = string.Empty;
    public string DecisionCode { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Reason { get; init; } = string.Empty;
    public decimal Amount { get; init; }
    public DateOnly DecisionDate { get; init; }
    public DateOnly EffectiveDate { get; init; }
    public string Status { get; init; } = string.Empty;
    public long? ApprovedBy { get; init; }
    public string ApprovedByDisplayName { get; init; } = string.Empty;
    public DateTime? ApprovedAt { get; init; }
    public long? AppliedSalaryId { get; init; }
    public DateOnly? AppliedSalaryPeriod { get; init; }
    public string? Note { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }
    public bool CanSelectForApply { get; set; }
    public Brush StatusForeground { get; set; } = Brushes.SteelBlue;
    public Brush StatusBackground { get; set; } = Brushes.Transparent;
    public Brush TypeForeground { get; set; } = Brushes.SteelBlue;
    public Brush TypeBackground { get; set; } = Brushes.Transparent;

    public bool IsSelectedForApply
    {
        get => _isSelectedForApply;
        set
        {
            bool normalizedValue = CanSelectForApply && value;

            if (_isSelectedForApply == normalizedValue)
            {
                return;
            }

            _isSelectedForApply = normalizedValue;
            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(
                    nameof(IsSelectedForApply)));
        }
    }

    public string RecordTypeText => RecordType switch
    {
        "REWARD" => "Khen thưởng",
        "DISCIPLINE" => "Kỷ luật",
        _ => RecordType
    };

    public string StatusText => Status switch
    {
        "DRAFT" => "Bản nháp",
        "APPROVED" => "Đã duyệt",
        "APPLIED" => "Đã áp dụng",
        "CANCELLED" => "Đã hủy",
        _ => Status
    };

    public string AmountText => $"{Amount:N0} đ";
    public string DecisionDateText => DecisionDate.ToString("dd/MM/yyyy");
    public string EffectiveDateText => EffectiveDate.ToString("dd/MM/yyyy");
    public string AppliedPeriodText => AppliedSalaryPeriod.HasValue
        ? AppliedSalaryPeriod.Value.ToString("MM/yyyy")
        : "Chưa áp dụng";

    public event PropertyChangedEventHandler? PropertyChanged;
}

public sealed record RewardEmployeeOption(
    long EmployeeId,
    string EmployeeCode,
    string FullName,
    long DepartmentId,
    string DepartmentName,
    string PositionName,
    long? ManagerId,
    long? DepartmentManagerEmployeeId,
    string EmploymentStatus)
{
    public string DisplayName =>
        $"{EmployeeCode} - {FullName} ({DepartmentName})";
}

public sealed record RewardRecordTypeOption(
    string Code,
    string DisplayName);

public sealed record RewardDepartmentOption(
    long? DepartmentId,
    string DepartmentCode,
    string DepartmentName)
{
    public string DisplayName => DepartmentId.HasValue
        ? $"{DepartmentCode} - {DepartmentName}"
        : DepartmentName;
}

public sealed record RewardRecordTypeFilter(
    string DisplayName,
    string? Code);

public sealed record RewardStatusFilter(
    string DisplayName,
    string? Code);

public sealed record RewardSalaryOption(
    long SalaryId,
    long EmployeeId,
    string EmployeeCode,
    string EmployeeFullName,
    string DepartmentName,
    DateOnly SalaryPeriod,
    decimal RewardAmount,
    decimal DisciplineDeduction,
    decimal? NetSalary)
{
    public string EmployeeDisplayName =>
        $"{EmployeeCode} - {EmployeeFullName}";

    public string PeriodText =>
        SalaryPeriod.ToString("MM/yyyy");

    public string NetSalaryText =>
        $"{(NetSalary ?? 0m):N0} đ";

    public string DisplayName =>
        $"{PeriodText} · {EmployeeDisplayName} · {DepartmentName}";
}

internal sealed record RewardDecisionInput(
    long EmployeeId,
    string RecordType,
    string DecisionCode,
    string Title,
    string Reason,
    decimal Amount,
    DateOnly DecisionDate,
    DateOnly EffectiveDate,
    string? Note);