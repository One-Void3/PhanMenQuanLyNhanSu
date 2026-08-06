using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;
using PM_QuanLyNhanSu.Commands;
using PM_QuanLyNhanSu.Models;
using PM_QuanLyNhanSu.Services;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace PM_QuanLyNhanSu.ViewModels;

public sealed class ContractViewModel : INotifyPropertyChanged
{
    private static readonly Regex ContractCodeRegex =
        new(@"^[A-Z0-9/_-]{3,30}$", RegexOptions.Compiled);

    private readonly string _roleCode;

    private ContractRowItem? _selectedContract;
    private ContractEmployeeOption? _selectedEmployee;
    private ContractPositionOption? _selectedPosition;
    private ContractSignerOption? _selectedSigner;
    private ContractTypeOption? _selectedContractType;
    private ContractTypeFilter? _selectedTypeFilter;
    private ContractStatusFilter? _selectedStatusFilter;

    private long _editingContractId;
    private string _searchText = string.Empty;
    private DateTime? _searchFromDate;
    private DateTime? _searchToDate;
    private string _contractCode = string.Empty;
    private string _basicSalaryText = string.Empty;
    private string _probationSalaryRateText = string.Empty;
    private string _workingLocation = string.Empty;
    private string _note = string.Empty;
    private DateTime? _signedDate;
    private DateTime? _startDate;
    private DateTime? _endDate;
    private DateTime? _terminationDate;
    private string _terminationReason = string.Empty;
    private string? _storedFilePath;
    private string? _pendingPdfSourcePath;
    private bool _isBusy;
    private int _totalContracts;
    private int _activeContracts;
    private int _expiringContracts;
    private int _draftContracts;
    private string _errorMessage = string.Empty;
    private string _successMessage = string.Empty;

    public ContractViewModel()
    {
        if (!App.CurrentUser.IsAuthenticated)
        {
            throw new InvalidOperationException(
                "Chưa có tài khoản đăng nhập.");
        }

        _roleCode = App.CurrentUser.RoleCode
            .Trim()
            .ToUpperInvariant();

        ContractTypes =
        [
            new ContractTypeOption("PROBATION", "Thử việc"),
            new ContractTypeOption("FIXED_TERM", "Có thời hạn"),
            new ContractTypeOption("INDEFINITE", "Không xác định thời hạn")
        ];

        TypeFilters =
        [
            new ContractTypeFilter("Tất cả loại hợp đồng", null),
            new ContractTypeFilter("Thử việc", "PROBATION"),
            new ContractTypeFilter("Có thời hạn", "FIXED_TERM"),
            new ContractTypeFilter("Không xác định thời hạn", "INDEFINITE")
        ];

        StatusFilters =
        [
            new ContractStatusFilter("Tất cả trạng thái", null),
            new ContractStatusFilter("Bản nháp", "DRAFT"),
            new ContractStatusFilter("Đang hiệu lực", "ACTIVE"),
            new ContractStatusFilter("Hết hạn", "EXPIRED"),
            new ContractStatusFilter("Đã chấm dứt", "TERMINATED"),
            new ContractStatusFilter("Đã hủy", "CANCELLED")
        ];

        _selectedTypeFilter = TypeFilters[0];
        _selectedStatusFilter = StatusFilters[0];

        SearchCommand = new RelayCommand(
            async _ => await LoadContractsAsync());
        ClearSearchCommand = new RelayCommand(
            async _ => await ClearSearchAsync());
        NewCommand = new RelayCommand(_ => StartNew());
        SaveCommand = new RelayCommand(
            async _ => await SaveDraftAsync());
        CancelEditCommand = new RelayCommand(
            async _ => await CancelEditAsync());
        BrowsePdfCommand = new RelayCommand(_ => BrowsePdf());
        ClearPendingPdfCommand = new RelayCommand(_ => ClearPendingPdf());
        OpenPdfCommand = new RelayCommand(_ => OpenPdf());
        PrintPdfCommand = new RelayCommand(_ => PrintPdf());
        SignCommand = new RelayCommand(
            async _ => await SignContractAsync());
        ActivateCommand = new RelayCommand(
            async _ => await ActivateContractAsync());
        TerminateCommand = new RelayCommand(
            async _ => await TerminateContractAsync());
        CancelContractCommand = new RelayCommand(
            async _ => await CancelContractAsync());
    }

    public ObservableCollection<ContractRowItem> Contracts { get; } = [];
    public ObservableCollection<ContractEmployeeOption> EmployeeOptions { get; } = [];
    public ObservableCollection<ContractPositionOption> PositionOptions { get; } = [];
    public ObservableCollection<ContractSignerOption> SignerOptions { get; } = [];
    public IReadOnlyList<ContractTypeOption> ContractTypes { get; }
    public IReadOnlyList<ContractTypeFilter> TypeFilters { get; }
    public IReadOnlyList<ContractStatusFilter> StatusFilters { get; }

    public ICommand SearchCommand { get; }
    public ICommand ClearSearchCommand { get; }
    public ICommand NewCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand CancelEditCommand { get; }
    public ICommand BrowsePdfCommand { get; }
    public ICommand ClearPendingPdfCommand { get; }
    public ICommand OpenPdfCommand { get; }
    public ICommand PrintPdfCommand { get; }
    public ICommand SignCommand { get; }
    public ICommand ActivateCommand { get; }
    public ICommand TerminateCommand { get; }
    public ICommand CancelContractCommand { get; }

    public bool CanView =>
        _roleCode is "ADMIN" or "HR" or "MANAGER" or "EMPLOYEE";

    public bool CanManage =>
        _roleCode is "ADMIN" or "HR";

    public bool ShowReadOnlyNotice => CanView && !CanManage;

    public string ReadOnlyNoticeText =>
        _roleCode switch
        {
            "MANAGER" =>
                "Bạn chỉ được xem hợp đồng của cấp dưới trong phạm vi phụ trách.",
            "EMPLOYEE" =>
                "Bạn chỉ được xem hợp đồng của chính mình.",
            _ => "Bạn chỉ có quyền xem hợp đồng."
        };

    public string PermissionText =>
        _roleCode switch
        {
            "ADMIN" => "Quyền hiện tại: Toàn quyền quản lý hợp đồng.",
            "HR" =>
                "Quyền hiện tại: Thêm, sửa, ký, duyệt/kích hoạt, chấm dứt và xem hợp đồng.",
            "MANAGER" => "Quyền hiện tại: Xem hợp đồng của cấp dưới.",
            "EMPLOYEE" => "Quyền hiện tại: Xem hợp đồng cá nhân.",
            _ => "Tài khoản không có quyền truy cập phân hệ hợp đồng."
        };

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

    public ContractTypeFilter? SelectedTypeFilter
    {
        get => _selectedTypeFilter;
        set => SetProperty(ref _selectedTypeFilter, value);
    }

    public ContractStatusFilter? SelectedStatusFilter
    {
        get => _selectedStatusFilter;
        set => SetProperty(ref _selectedStatusFilter, value);
    }

    public ContractRowItem? SelectedContract
    {
        get => _selectedContract;
        set
        {
            if (!SetProperty(ref _selectedContract, value))
            {
                return;
            }

            if (value is not null)
            {
                ApplySelectedContract(value);
            }
        }
    }

    public ContractEmployeeOption? SelectedEmployee
    {
        get => _selectedEmployee;
        set
        {
            if (!SetProperty(ref _selectedEmployee, value))
            {
                return;
            }

            if (!IsExistingContract && value is not null)
            {
                SelectedPosition = PositionOptions.FirstOrDefault(
                    position => position.PositionId == value.CurrentPositionId)
                    ?? SelectedPosition;

                WorkingLocation = value.WorkLocation;
            }
        }
    }

    public ContractPositionOption? SelectedPosition
    {
        get => _selectedPosition;
        set => SetProperty(ref _selectedPosition, value);
    }

    public ContractSignerOption? SelectedSigner
    {
        get => _selectedSigner;
        set => SetProperty(ref _selectedSigner, value);
    }

    public ContractTypeOption? SelectedContractType
    {
        get => _selectedContractType;
        set
        {
            if (!SetProperty(ref _selectedContractType, value))
            {
                return;
            }

            if (value?.Code == "INDEFINITE")
            {
                EndDate = null;
            }

            if (value?.Code != "PROBATION")
            {
                ProbationSalaryRateText = string.Empty;
            }

            NotifyTypeStateChanged();
        }
    }

    public string ContractCode
    {
        get => _contractCode;
        set => SetProperty(ref _contractCode, value);
    }

    public string BasicSalaryText
    {
        get => _basicSalaryText;
        set => SetProperty(ref _basicSalaryText, value);
    }

    public string ProbationSalaryRateText
    {
        get => _probationSalaryRateText;
        set => SetProperty(ref _probationSalaryRateText, value);
    }

    public string WorkingLocation
    {
        get => _workingLocation;
        set => SetProperty(ref _workingLocation, value);
    }

    public string Note
    {
        get => _note;
        set => SetProperty(ref _note, value);
    }

    public DateTime? SignedDate
    {
        get => _signedDate;
        set => SetProperty(ref _signedDate, value);
    }

    public DateTime? StartDate
    {
        get => _startDate;
        set => SetProperty(ref _startDate, value);
    }

    public DateTime? EndDate
    {
        get => _endDate;
        set => SetProperty(ref _endDate, value);
    }

    public DateTime? TerminationDate
    {
        get => _terminationDate;
        set => SetProperty(ref _terminationDate, value);
    }

    public string TerminationReason
    {
        get => _terminationReason;
        set => SetProperty(ref _terminationReason, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                NotifyFormStateChanged();
                OnPropertyChanged(nameof(LoadingText));
            }
        }
    }

    public bool IsExistingContract => _editingContractId > 0;
    public bool IsDraft => SelectedContract?.ContractStatus == "DRAFT";
    public bool IsActive => SelectedContract?.ContractStatus == "ACTIVE";
    public bool IsTerminated => SelectedContract?.ContractStatus == "TERMINATED";

    public bool CanEditDraft =>
        CanManage
        && !IsBusy
        && (!IsExistingContract || IsDraft);

    public bool CanSelectEmployee => CanEditDraft && !IsExistingContract;
    public bool IsProbation => SelectedContractType?.Code == "PROBATION";
    public bool RequiresEndDate =>
        SelectedContractType?.Code is "PROBATION" or "FIXED_TERM";
    public bool CanEditEndDate => CanEditDraft && RequiresEndDate;
    public bool CanEditProbationRate => CanEditDraft && IsProbation;

    public bool CanEditSigningInformation =>
        CanManage && !IsBusy && IsExistingContract && IsDraft;

    public bool CanBrowsePdf =>
        CanManage
        && !IsBusy
        && (!IsExistingContract || IsDraft);

    public bool HasPendingPdf =>
        !string.IsNullOrWhiteSpace(_pendingPdfSourcePath);

    public bool HasStoredPdf =>
        ContractFileStorage.Exists(_storedFilePath);

    public bool CanSign => CanEditSigningInformation;

    public bool CanActivate =>
        CanManage
        && !IsBusy
        && IsExistingContract
        && IsDraft
        && SelectedContract?.SignedDate is not null
        && SelectedContract?.SignedByEmployeeId is not null;

    public bool CanTerminate =>
        CanManage && !IsBusy && IsExistingContract && IsActive;

    public bool CanCancelContract =>
        CanManage && !IsBusy && IsExistingContract && IsDraft;

    public string FormTitle =>
        IsExistingContract ? "Chi tiết hợp đồng" : "Tạo hợp đồng mới";

    public string FormDescription =>
        IsExistingContract
            ? $"{ContractCode} · {SelectedContract?.EmployeeDisplayName} · "
              + $"{SelectedContract?.ContractStatusText}"
            : "Hợp đồng mới được lưu ở trạng thái DRAFT trước khi ký và kích hoạt.";

    public string SaveButtonText =>
        IsExistingContract ? "Lưu bản nháp" : "Tạo bản nháp";

    public string EndDateHint =>
        SelectedContractType?.Code == "INDEFINITE"
            ? "Hợp đồng không xác định thời hạn không có ngày hết hạn."
            : "Hợp đồng thử việc và có thời hạn bắt buộc phải có ngày hết hạn.";

    public string PdfDisplayName =>
        HasPendingPdf
            ? Path.GetFileName(_pendingPdfSourcePath)
            : !string.IsNullOrWhiteSpace(_storedFilePath)
                ? Path.GetFileName(_storedFilePath)
                : "Chưa có file PDF";

    public string PdfPathText =>
        HasPendingPdf
            ? "File vừa chọn, sẽ được sao chép vào thư mục contracts khi lưu hoặc ký."
            : !string.IsNullOrWhiteSpace(_storedFilePath)
                ? _storedFilePath!
                : "Chọn file PDF trước khi kích hoạt hợp đồng.";

    public string CurrentStatusDescription =>
        SelectedContract is null
            ? "Chưa chọn hợp đồng."
            : $"{SelectedContract.ContractStatusText}. "
              + $"Thời hạn: {SelectedContract.EffectivePeriodText}. "
              + SelectedContract.DaysRemainingText;

    public string TerminationSummaryText =>
        IsTerminated
            ? $"Đã chấm dứt ngày {TerminationDate:dd/MM/yyyy}. "
              + $"Lý do: {TerminationReason}"
            : string.Empty;

    public string TotalContractsText => _totalContracts.ToString("N0");
    public string ActiveContractsText => _activeContracts.ToString("N0");
    public string ExpiringContractsText => _expiringContracts.ToString("N0");
    public string DraftContractsText => _draftContracts.ToString("N0");
    public string ContractCountText => $"{Contracts.Count:N0} hợp đồng";
    public string LoadingText =>
        IsBusy
            ? "Đang xử lý dữ liệu..."
            : $"Đang hiển thị {Contracts.Count:N0} hợp đồng.";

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

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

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

    public bool HasSuccess => !string.IsNullOrWhiteSpace(SuccessMessage);

    public async Task LoadAsync()
    {
        if (!CanView)
        {
            ErrorMessage =
                "Tài khoản hiện tại không có quyền truy cập hợp đồng.";
            return;
        }

        await LoadLookupDataAsync();

        if (CanManage)
        {
            await SynchronizeExpiredContractsAsync();
        }

        await LoadContractsAsync();
    }

    private async Task LoadLookupDataAsync()
    {
        await using QuanLyNhanSuContext context = App.CreateDbContext();

        IQueryable<Employee> employeeQuery = ApplyEmployeeRoleScope(
            context.Employees.AsNoTracking());

        List<ContractEmployeeOption> employees = await employeeQuery
            .OrderBy(employee => employee.FullName)
            .Select(employee => new ContractEmployeeOption(
                employee.EmployeeId,
                employee.EmployeeCode,
                employee.FullName,
                employee.DepartmentNavigation.DepartmentName,
                employee.PositionId,
                employee.WorkLocation,
                employee.EmploymentStatus))
            .ToListAsync();

        EmployeeOptions.Clear();
        foreach (ContractEmployeeOption employee in employees)
        {
            EmployeeOptions.Add(employee);
        }

        List<ContractPositionOption> positions = await context.Jobpositions
            .AsNoTracking()
            .OrderByDescending(position => position.IsActive)
            .ThenBy(position => position.PositionName)
            .Select(position => new ContractPositionOption(
                position.PositionId,
                position.PositionCode,
                position.PositionName,
                position.IsActive))
            .ToListAsync();

        PositionOptions.Clear();
        foreach (ContractPositionOption position in positions)
        {
            PositionOptions.Add(position);
        }

        List<ContractSignerOption> signers = await context.Employees
            .AsNoTracking()
            .Where(employee =>
                employee.EmploymentStatus != "RESIGNED"
                && employee.Position.IsManagement)
            .OrderBy(employee => employee.FullName)
            .Select(employee => new ContractSignerOption(
                employee.EmployeeId,
                employee.EmployeeCode,
                employee.FullName,
                employee.Position.PositionName))
            .ToListAsync();

        SignerOptions.Clear();
        foreach (ContractSignerOption signer in signers)
        {
            SignerOptions.Add(signer);
        }
    }

    private async Task SynchronizeExpiredContractsAsync()
    {
        await using QuanLyNhanSuContext context = App.CreateDbContext();
        DateOnly today = DateOnly.FromDateTime(DateTime.Today);

        List<Contract> expiredContracts = await context.Contracts
            .Where(contract =>
                contract.ContractStatus == "ACTIVE"
                && contract.EndDate != null
                && contract.EndDate < today)
            .ToListAsync();

        if (expiredContracts.Count == 0)
        {
            return;
        }

        foreach (Contract contract in expiredContracts)
        {
            contract.ContractStatus = "EXPIRED";
        }

        await context.SaveChangesAsync();
    }

    private async Task LoadContractsAsync(long? selectContractId = null)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        ClearMessages();

        try
        {
            if (SearchFromDate.HasValue
                && SearchToDate.HasValue
                && SearchFromDate.Value.Date > SearchToDate.Value.Date)
            {
                ErrorMessage =
                    "Ngày bắt đầu tìm kiếm không được sau ngày kết thúc.";
                return;
            }

            await using QuanLyNhanSuContext context = App.CreateDbContext();

            IQueryable<Contract> scopedQuery = ApplyContractRoleScope(
                context.Contracts.AsNoTracking());

            await LoadSummaryAsync(scopedQuery);

            IQueryable<Contract> query = scopedQuery;
            string keyword = SearchText.Trim();

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                string pattern = $"%{keyword}%";

                query = query.Where(contract =>
                    EF.Functions.ILike(contract.ContractCode, pattern)
                    || EF.Functions.ILike(
                        contract.Employee.EmployeeCode,
                        pattern)
                    || EF.Functions.ILike(
                        contract.Employee.FullName,
                        pattern)
                    || EF.Functions.ILike(
                        contract.Position.PositionName,
                        pattern)
                    || (contract.SignedByEmployee != null
                        && EF.Functions.ILike(
                            contract.SignedByEmployee.FullName,
                            pattern)));
            }

            if (SelectedTypeFilter?.Code is string typeCode)
            {
                query = query.Where(contract =>
                    contract.ContractType == typeCode);
            }

            if (SelectedStatusFilter?.Code is string statusCode)
            {
                query = query.Where(contract =>
                    contract.ContractStatus == statusCode);
            }

            DateOnly? fromDate = SearchFromDate.HasValue
                ? DateOnly.FromDateTime(SearchFromDate.Value)
                : null;
            DateOnly? toDate = SearchToDate.HasValue
                ? DateOnly.FromDateTime(SearchToDate.Value)
                : null;

            if (fromDate.HasValue)
            {
                DateOnly value = fromDate.Value;
                query = query.Where(contract =>
                    contract.EndDate == null || contract.EndDate >= value);
            }

            if (toDate.HasValue)
            {
                DateOnly value = toDate.Value;
                query = query.Where(contract =>
                    contract.StartDate <= value);
            }

            DateOnly today = DateOnly.FromDateTime(DateTime.Today);

            List<ContractRowItem> rows = await query
                .OrderByDescending(contract => contract.CreatedAt)
                .Select(contract => new ContractRowItem
                {
                    ContractId = contract.ContractId,
                    ContractCode = contract.ContractCode,
                    EmployeeId = contract.EmployeeId,
                    EmployeeCode = contract.Employee.EmployeeCode,
                    EmployeeFullName = contract.Employee.FullName,
                    EmployeeDisplayName =
                        contract.Employee.EmployeeCode
                        + " - "
                        + contract.Employee.FullName,
                    DepartmentName =
                        contract.Employee.DepartmentNavigation.DepartmentName,
                    ContractType = contract.ContractType,
                    SignedDate = contract.SignedDate,
                    StartDate = contract.StartDate,
                    EndDate = contract.EndDate,
                    SignedByEmployeeId = contract.SignedByEmployeeId,
                    SignerDisplayName = contract.SignedByEmployee == null
                        ? "Chưa ký"
                        : contract.SignedByEmployee.EmployeeCode
                          + " - "
                          + contract.SignedByEmployee.FullName,
                    PositionId = contract.PositionId,
                    PositionName = contract.Position.PositionName,
                    BasicSalary = contract.BasicSalary,
                    ProbationSalaryRate = contract.ProbationSalaryRate,
                    WorkingLocation = contract.WorkingLocation,
                    ContractStatus = contract.ContractStatus,
                    FilePath = contract.FilePath,
                    Note = contract.Note,
                    TerminationDate = contract.TerminationDate,
                    TerminationReason = contract.TerminationReason,
                    CreatedAt = contract.CreatedAt,
                    UpdatedAt = contract.UpdatedAt,
                    DaysRemaining = contract.EndDate.HasValue
                        ? contract.EndDate.Value.DayNumber - today.DayNumber
                        : null
                })
                .ToListAsync();

            foreach (ContractRowItem row in rows)
            {
                ApplyRowAppearance(row);
            }

            Contracts.Clear();
            foreach (ContractRowItem row in rows)
            {
                Contracts.Add(row);
            }

            NotifyCountProperties();

            if (selectContractId.HasValue)
            {
                SelectedContract = Contracts.FirstOrDefault(contract =>
                    contract.ContractId == selectContractId.Value);
            }
            else if (SelectedContract is not null)
            {
                SelectedContract = Contracts.FirstOrDefault(contract =>
                    contract.ContractId == SelectedContract.ContractId);
            }
            else
            {
                SelectedContract = Contracts.FirstOrDefault();
            }
        }
        catch (Exception exception)
        {
            ErrorMessage =
                "Không thể tải danh sách hợp đồng.\n"
                + GetReadableExceptionMessage(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task LoadSummaryAsync(IQueryable<Contract> query)
    {
        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        DateOnly nextThirtyDays = today.AddDays(30);

        _totalContracts = await query.CountAsync();
        _activeContracts = await query.CountAsync(contract =>
            contract.ContractStatus == "ACTIVE");
        _expiringContracts = await query.CountAsync(contract =>
            contract.ContractStatus == "ACTIVE"
            && contract.EndDate != null
            && contract.EndDate >= today
            && contract.EndDate <= nextThirtyDays);
        _draftContracts = await query.CountAsync(contract =>
            contract.ContractStatus == "DRAFT");

        OnPropertyChanged(nameof(TotalContractsText));
        OnPropertyChanged(nameof(ActiveContractsText));
        OnPropertyChanged(nameof(ExpiringContractsText));
        OnPropertyChanged(nameof(DraftContractsText));
    }

    private IQueryable<Contract> ApplyContractRoleScope(
        IQueryable<Contract> query)
    {
        return _roleCode switch
        {
            "ADMIN" or "HR" => query,
            "MANAGER" => query.Where(contract =>
                contract.Employee.ManagerId == App.CurrentUser.EmployeeId
                || contract.Employee.DepartmentNavigation.ManagerEmployeeId
                == App.CurrentUser.EmployeeId),
            "EMPLOYEE" => query.Where(contract =>
                contract.EmployeeId == App.CurrentUser.EmployeeId),
            _ => query.Where(_ => false)
        };
    }

    private IQueryable<Employee> ApplyEmployeeRoleScope(
        IQueryable<Employee> query)
    {
        query = query.Where(employee =>
            employee.EmploymentStatus != "RESIGNED");

        return _roleCode switch
        {
            "ADMIN" or "HR" => query,
            "MANAGER" => query.Where(employee =>
                employee.ManagerId == App.CurrentUser.EmployeeId
                || employee.DepartmentNavigation.ManagerEmployeeId
                == App.CurrentUser.EmployeeId),
            "EMPLOYEE" => query.Where(employee =>
                employee.EmployeeId == App.CurrentUser.EmployeeId),
            _ => query.Where(_ => false)
        };
    }

    private async Task ClearSearchAsync()
    {
        SearchText = string.Empty;
        SearchFromDate = null;
        SearchToDate = null;
        SelectedTypeFilter = TypeFilters[0];
        SelectedStatusFilter = StatusFilters[0];
        await LoadContractsAsync();
    }

    private void StartNew()
    {
        if (!CanManage)
        {
            return;
        }

        _selectedContract = null;
        OnPropertyChanged(nameof(SelectedContract));
        _editingContractId = 0;
        ContractCode = string.Empty;
        SelectedEmployee = null;
        SelectedContractType = ContractTypes.First(type =>
            type.Code == "FIXED_TERM");
        SelectedPosition = null;
        BasicSalaryText = string.Empty;
        ProbationSalaryRateText = string.Empty;
        WorkingLocation = string.Empty;
        Note = string.Empty;
        SignedDate = null;
        SelectedSigner = null;
        StartDate = DateTime.Today;
        EndDate = DateTime.Today.AddYears(1);
        TerminationDate = null;
        TerminationReason = string.Empty;
        _storedFilePath = null;
        _pendingPdfSourcePath = null;

        ClearMessages();
        NotifyFormStateChanged();
        NotifyPdfStateChanged();
    }

    private async Task CancelEditAsync()
    {
        ClearMessages();
        _pendingPdfSourcePath = null;

        if (SelectedContract is not null)
        {
            ApplySelectedContract(SelectedContract);
        }
        else
        {
            StartNew();
        }

        await Task.CompletedTask;
    }

    private void ApplySelectedContract(ContractRowItem contract)
    {
        _editingContractId = contract.ContractId;
        ContractCode = contract.ContractCode;

        SelectedEmployee = EmployeeOptions.FirstOrDefault(employee =>
            employee.EmployeeId == contract.EmployeeId)
            ?? new ContractEmployeeOption(
                contract.EmployeeId,
                contract.EmployeeCode,
                contract.EmployeeFullName,
                contract.DepartmentName,
                contract.PositionId,
                contract.WorkingLocation,
                "RESIGNED");

        SelectedContractType = ContractTypes.FirstOrDefault(type =>
            type.Code == contract.ContractType);
        SelectedPosition = PositionOptions.FirstOrDefault(position =>
            position.PositionId == contract.PositionId);
        BasicSalaryText = contract.BasicSalary.ToString(
            "0.##",
            CultureInfo.CurrentCulture);
        ProbationSalaryRateText = contract.ProbationSalaryRate?.ToString(
            "0.##",
            CultureInfo.CurrentCulture) ?? string.Empty;
        WorkingLocation = contract.WorkingLocation;
        Note = contract.Note ?? string.Empty;
        SignedDate = contract.SignedDate?.ToDateTime(TimeOnly.MinValue);
        SelectedSigner = SignerOptions.FirstOrDefault(signer =>
            signer.EmployeeId == contract.SignedByEmployeeId);
        StartDate = contract.StartDate.ToDateTime(TimeOnly.MinValue);
        EndDate = contract.EndDate?.ToDateTime(TimeOnly.MinValue);
        TerminationDate =
            contract.TerminationDate?.ToDateTime(TimeOnly.MinValue);
        TerminationReason = contract.TerminationReason ?? string.Empty;
        _storedFilePath = contract.FilePath;
        _pendingPdfSourcePath = null;

        ClearMessages();
        NotifyFormStateChanged();
        NotifyPdfStateChanged();
    }

    private async Task SaveDraftAsync()
    {
        if (!CanEditDraft || IsBusy)
        {
            return;
        }

        IsBusy = true;
        ClearMessages();
        StoredContractFile? newStoredFile = null;
        string? oldStoredFilePath = _storedFilePath;

        try
        {
            await using QuanLyNhanSuContext context = App.CreateDbContext();
            ContractInputData? input = await ValidateAndBuildInputAsync(
                context,
                requireSigningInformation: false);

            if (input is null)
            {
                return;
            }

            bool wasExisting = IsExistingContract;
            Contract contract;

            if (wasExisting)
            {
                contract = await context.Contracts.SingleOrDefaultAsync(item =>
                    item.ContractId == _editingContractId)
                    ?? throw new InvalidOperationException(
                        "Hợp đồng cần cập nhật không còn tồn tại.");

                if (contract.ContractStatus != "DRAFT")
                {
                    throw new InvalidOperationException(
                        "Chỉ hợp đồng DRAFT mới được sửa nội dung.");
                }
            }
            else
            {
                contract = new Contract
                {
                    ContractStatus = "DRAFT"
                };
                context.Contracts.Add(contract);
            }

            if (!string.IsNullOrWhiteSpace(_pendingPdfSourcePath))
            {
                newStoredFile = ContractFileStorage.CopyPdfToStorage(
                    _pendingPdfSourcePath,
                    input.EmployeeCode,
                    input.ContractCode);
            }

            ApplyInputToContract(contract, input);

            if (newStoredFile is not null)
            {
                contract.FilePath = newStoredFile.RelativePath;
            }

            /*
             * Lưu bản nháp chỉ cập nhật nội dung chính.
             * signed_date và signed_by_employee_id chỉ được cập nhật
             * bởi thao tác Ký hợp đồng.
             */
            await context.SaveChangesAsync();
            long savedContractId = contract.ContractId;

            if (newStoredFile is not null
                && !string.IsNullOrWhiteSpace(oldStoredFilePath)
                && !string.Equals(
                    oldStoredFilePath,
                    newStoredFile.RelativePath,
                    StringComparison.OrdinalIgnoreCase))
            {
                ContractFileStorage.TryDelete(oldStoredFilePath);
            }

            _pendingPdfSourcePath = null;
            IsBusy = false;
            await LoadContractsAsync(savedContractId);

            SuccessMessage = wasExisting
                ? "Cập nhật bản nháp hợp đồng thành công."
                : "Tạo bản nháp hợp đồng thành công.";
        }
        catch (Exception exception)
        {
            if (newStoredFile is not null)
            {
                ContractFileStorage.TryDelete(newStoredFile.AbsolutePath);
            }

            ErrorMessage =
                "Không thể lưu hợp đồng.\n"
                + GetReadableExceptionMessage(exception);
        }
        finally
        {
            IsBusy = false;
            NotifyFormStateChanged();
            NotifyPdfStateChanged();
        }
    }

    private async Task SignContractAsync()
    {
        if (!CanSign || SelectedContract is null || IsBusy)
        {
            return;
        }

        IsBusy = true;
        ClearMessages();
        StoredContractFile? newStoredFile = null;
        string? oldStoredFilePath = _storedFilePath;

        try
        {
            await using QuanLyNhanSuContext context = App.CreateDbContext();
            ContractInputData? input = await ValidateAndBuildInputAsync(
                context,
                requireSigningInformation: true);

            if (input is null)
            {
                return;
            }

            Contract contract = await context.Contracts.SingleOrDefaultAsync(
                item => item.ContractId == SelectedContract.ContractId)
                ?? throw new InvalidOperationException(
                    "Hợp đồng không còn tồn tại.");

            if (contract.ContractStatus != "DRAFT")
            {
                throw new InvalidOperationException(
                    "Chỉ hợp đồng DRAFT mới được ký.");
            }

            if (string.IsNullOrWhiteSpace(_storedFilePath)
                && string.IsNullOrWhiteSpace(_pendingPdfSourcePath))
            {
                throw new InvalidOperationException(
                    "Vui lòng chọn file PDF hợp đồng trước khi ký.");
            }

            if (!string.IsNullOrWhiteSpace(_pendingPdfSourcePath))
            {
                newStoredFile = ContractFileStorage.CopyPdfToStorage(
                    _pendingPdfSourcePath,
                    input.EmployeeCode,
                    input.ContractCode);
            }

            ApplyInputToContract(contract, input);
            contract.SignedDate = DateOnly.FromDateTime(SignedDate!.Value);
            contract.SignedByEmployeeId = SelectedSigner!.EmployeeId;

            if (newStoredFile is not null)
            {
                contract.FilePath = newStoredFile.RelativePath;
            }

            await context.SaveChangesAsync();

            if (newStoredFile is not null
                && !string.IsNullOrWhiteSpace(oldStoredFilePath)
                && !string.Equals(
                    oldStoredFilePath,
                    newStoredFile.RelativePath,
                    StringComparison.OrdinalIgnoreCase))
            {
                ContractFileStorage.TryDelete(oldStoredFilePath);
            }

            long contractId = contract.ContractId;
            _pendingPdfSourcePath = null;
            IsBusy = false;
            await LoadContractsAsync(contractId);

            SuccessMessage =
                "Đã ghi nhận thông tin ký hợp đồng. "
                + "Hợp đồng vẫn ở trạng thái DRAFT cho đến khi được kích hoạt.";
        }
        catch (Exception exception)
        {
            if (newStoredFile is not null)
            {
                ContractFileStorage.TryDelete(newStoredFile.AbsolutePath);
            }

            ErrorMessage =
                "Không thể ký hợp đồng.\n"
                + GetReadableExceptionMessage(exception);
        }
        finally
        {
            IsBusy = false;
            NotifyFormStateChanged();
            NotifyPdfStateChanged();
        }
    }

    private async Task ActivateContractAsync()
    {
        if (!CanActivate || SelectedContract is null || IsBusy)
        {
            return;
        }

        MessageBoxResult confirmation = MessageBox.Show(
            $"Kích hoạt hợp đồng \"{SelectedContract.ContractCode}\"?\n\n"
            + "Sau khi kích hoạt, nội dung chính sẽ không còn được chỉnh sửa.",
            "Xác nhận kích hoạt hợp đồng",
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
            await using QuanLyNhanSuContext context = App.CreateDbContext();
            Contract contract = await context.Contracts.SingleOrDefaultAsync(
                item => item.ContractId == SelectedContract.ContractId)
                ?? throw new InvalidOperationException(
                    "Hợp đồng không còn tồn tại.");

            if (contract.ContractStatus != "DRAFT")
            {
                throw new InvalidOperationException(
                    "Chỉ hợp đồng DRAFT mới được kích hoạt.");
            }

            if (!contract.SignedDate.HasValue
                || !contract.SignedByEmployeeId.HasValue)
            {
                throw new InvalidOperationException(
                    "Hợp đồng phải được ký trước khi kích hoạt.");
            }

            if (!ContractFileStorage.Exists(contract.FilePath))
            {
                throw new InvalidOperationException(
                    "Không tìm thấy file PDF hợp đồng. "
                    + "Vui lòng chọn và lưu lại file trước khi kích hoạt.");
            }

            DateOnly today = DateOnly.FromDateTime(DateTime.Today);
            if (contract.EndDate.HasValue && contract.EndDate.Value < today)
            {
                throw new InvalidOperationException(
                    "Không thể kích hoạt hợp đồng đã quá ngày hết hạn.");
            }

            bool hasOverlappingActiveContract = await context.Contracts
                .AsNoTracking()
                .AnyAsync(other =>
                    other.ContractId != contract.ContractId
                    && other.EmployeeId == contract.EmployeeId
                    && other.ContractStatus == "ACTIVE"
                    && (other.EndDate == null
                        || other.EndDate >= contract.StartDate)
                    && (contract.EndDate == null
                        || other.StartDate <= contract.EndDate));

            if (hasOverlappingActiveContract)
            {
                throw new InvalidOperationException(
                    "Nhân viên đã có hợp đồng ACTIVE giao thời gian với hợp đồng này.");
            }

            contract.ContractStatus = "ACTIVE";
            await context.SaveChangesAsync();

            long contractId = contract.ContractId;
            IsBusy = false;
            await LoadContractsAsync(contractId);
            SuccessMessage = "Kích hoạt hợp đồng thành công.";
        }
        catch (Exception exception)
        {
            ErrorMessage =
                "Không thể kích hoạt hợp đồng.\n"
                + GetReadableExceptionMessage(exception);
        }
        finally
        {
            IsBusy = false;
            NotifyFormStateChanged();
        }
    }

    private async Task TerminateContractAsync()
    {
        if (!CanTerminate || SelectedContract is null || IsBusy)
        {
            return;
        }

        List<string> errors = [];

        if (!TerminationDate.HasValue)
        {
            errors.Add("Vui lòng chọn ngày chấm dứt.");
        }

        if (string.IsNullOrWhiteSpace(TerminationReason))
        {
            errors.Add("Vui lòng nhập lý do chấm dứt.");
        }

        if (TerminationDate.HasValue)
        {
            DateOnly date = DateOnly.FromDateTime(TerminationDate.Value);
            DateOnly today = DateOnly.FromDateTime(DateTime.Today);

            if (date < SelectedContract.StartDate)
            {
                errors.Add(
                    "Ngày chấm dứt không được trước ngày bắt đầu hợp đồng.");
            }

            if (SelectedContract.EndDate.HasValue
                && date > SelectedContract.EndDate.Value)
            {
                errors.Add(
                    "Ngày chấm dứt không được sau ngày hết hạn hợp đồng.");
            }

            if (date > today)
            {
                errors.Add(
                    "Không thể chuyển ngay sang TERMINATED với ngày chấm dứt trong tương lai.");
            }
        }

        if (errors.Count > 0)
        {
            ErrorMessage = string.Join(
                Environment.NewLine,
                errors.Select(error => "• " + error));
            return;
        }

        MessageBoxResult confirmation = MessageBox.Show(
            $"Chấm dứt hợp đồng \"{SelectedContract.ContractCode}\"?\n\n"
            + "Thao tác này không xóa hợp đồng và không thể hoàn tác trên màn hình.",
            "Xác nhận chấm dứt hợp đồng",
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
            await using QuanLyNhanSuContext context = App.CreateDbContext();
            Contract contract = await context.Contracts.SingleOrDefaultAsync(
                item => item.ContractId == SelectedContract.ContractId)
                ?? throw new InvalidOperationException(
                    "Hợp đồng không còn tồn tại.");

            if (contract.ContractStatus != "ACTIVE")
            {
                throw new InvalidOperationException(
                    "Chỉ hợp đồng ACTIVE mới được chấm dứt.");
            }

            contract.ContractStatus = "TERMINATED";
            contract.TerminationDate =
                DateOnly.FromDateTime(TerminationDate!.Value);
            contract.TerminationReason = TerminationReason.Trim();

            await context.SaveChangesAsync();

            long contractId = contract.ContractId;
            IsBusy = false;
            await LoadContractsAsync(contractId);
            SuccessMessage = "Đã chấm dứt hợp đồng.";
        }
        catch (Exception exception)
        {
            ErrorMessage =
                "Không thể chấm dứt hợp đồng.\n"
                + GetReadableExceptionMessage(exception);
        }
        finally
        {
            IsBusy = false;
            NotifyFormStateChanged();
        }
    }

    private async Task CancelContractAsync()
    {
        if (!CanCancelContract || SelectedContract is null || IsBusy)
        {
            return;
        }

        MessageBoxResult confirmation = MessageBox.Show(
            $"Hủy bản nháp hợp đồng \"{SelectedContract.ContractCode}\"?\n\n"
            + "Bản ghi vẫn được giữ lại với trạng thái CANCELLED.",
            "Xác nhận hủy hợp đồng",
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
            await using QuanLyNhanSuContext context = App.CreateDbContext();
            Contract contract = await context.Contracts.SingleOrDefaultAsync(
                item => item.ContractId == SelectedContract.ContractId)
                ?? throw new InvalidOperationException(
                    "Hợp đồng không còn tồn tại.");

            if (contract.ContractStatus != "DRAFT")
            {
                throw new InvalidOperationException(
                    "Chỉ hợp đồng DRAFT mới được hủy.");
            }

            contract.ContractStatus = "CANCELLED";
            await context.SaveChangesAsync();

            long contractId = contract.ContractId;
            IsBusy = false;
            await LoadContractsAsync(contractId);
            SuccessMessage = "Đã hủy bản nháp hợp đồng.";
        }
        catch (Exception exception)
        {
            ErrorMessage =
                "Không thể hủy hợp đồng.\n"
                + GetReadableExceptionMessage(exception);
        }
        finally
        {
            IsBusy = false;
            NotifyFormStateChanged();
        }
    }

    private async Task<ContractInputData?> ValidateAndBuildInputAsync(
        QuanLyNhanSuContext context,
        bool requireSigningInformation)
    {
        List<string> errors = [];
        string contractCode = NormalizeContractCode(ContractCode);

        if (string.IsNullOrWhiteSpace(contractCode))
        {
            errors.Add("Mã hợp đồng không được để trống.");
        }
        else if (!ContractCodeRegex.IsMatch(contractCode))
        {
            errors.Add(
                "Mã hợp đồng phải dài 3–30 ký tự và chỉ gồm chữ in hoa, "
                + "số, dấu /, _, hoặc -.");
        }

        if (ContractCodeRegex.IsMatch(contractCode))
        {
            bool duplicatedCode = await context.Contracts
                .AsNoTracking()
                .AnyAsync(contract =>
                    contract.ContractId != _editingContractId
                    && EF.Functions.ILike(
                        contract.ContractCode,
                        contractCode));

            if (duplicatedCode)
            {
                errors.Add("Mã hợp đồng đã tồn tại.");
            }
        }

        if (SelectedEmployee is null)
        {
            errors.Add("Vui lòng chọn nhân viên.");
        }
        else if (!IsExistingContract
                 && SelectedEmployee.EmploymentStatus == "RESIGNED")
        {
            errors.Add(
                "Không thể tạo hợp đồng mới cho nhân viên đã nghỉ việc.");
        }

        if (SelectedContractType is null)
        {
            errors.Add("Vui lòng chọn loại hợp đồng.");
        }

        if (SelectedPosition is null)
        {
            errors.Add("Vui lòng chọn chức vụ.");
        }
        else
        {
            bool positionChanged =
                !IsExistingContract
                || SelectedContract?.PositionId != SelectedPosition.PositionId;

            if (positionChanged && !SelectedPosition.IsActive)
            {
                errors.Add(
                    "Không thể chọn chức vụ đã ngừng sử dụng.");
            }
        }

        if (!TryParseDecimal(BasicSalaryText, out decimal basicSalary)
            || basicSalary <= 0)
        {
            errors.Add("Lương cơ bản phải là số lớn hơn 0.");
        }

        decimal? probationRate = null;

        if (SelectedContractType?.Code == "PROBATION")
        {
            if (!TryParseDecimal(
                    ProbationSalaryRateText,
                    out decimal rate)
                || rate <= 0
                || rate > 100)
            {
                errors.Add(
                    "Tỷ lệ lương thử việc phải lớn hơn 0 và không vượt quá 100.");
            }
            else
            {
                probationRate = rate;
            }
        }
        else if (!string.IsNullOrWhiteSpace(ProbationSalaryRateText))
        {
            errors.Add(
                "Chỉ hợp đồng thử việc mới được nhập tỷ lệ lương thử việc.");
        }

        if (string.IsNullOrWhiteSpace(WorkingLocation))
        {
            errors.Add("Địa điểm làm việc không được để trống.");
        }
        else if (WorkingLocation.Trim().Length > 255)
        {
            errors.Add(
                "Địa điểm làm việc không được vượt quá 255 ký tự.");
        }

        if (!StartDate.HasValue)
        {
            errors.Add("Vui lòng chọn ngày bắt đầu.");
        }

        DateOnly? startDate = StartDate.HasValue
            ? DateOnly.FromDateTime(StartDate.Value)
            : null;
        DateOnly? endDate = EndDate.HasValue
            ? DateOnly.FromDateTime(EndDate.Value)
            : null;

        if (SelectedContractType?.Code == "INDEFINITE")
        {
            endDate = null;
        }
        else if (!endDate.HasValue)
        {
            errors.Add(
                "Hợp đồng thử việc và có thời hạn phải có ngày hết hạn.");
        }

        if (startDate.HasValue
            && endDate.HasValue
            && endDate.Value < startDate.Value)
        {
            errors.Add(
                "Ngày hết hạn không được trước ngày bắt đầu.");
        }

        bool hasSignedDate = SignedDate.HasValue;
        bool hasSigner = SelectedSigner is not null;

        if (requireSigningInformation)
        {
            if (!hasSignedDate)
            {
                errors.Add("Vui lòng chọn ngày ký.");
            }

            if (!hasSigner)
            {
                errors.Add("Vui lòng chọn người ký đại diện.");
            }
        }
        if (SelectedEmployee is not null
            && SelectedSigner is not null
            && SelectedEmployee.EmployeeId == SelectedSigner.EmployeeId)
        {
            errors.Add(
                "Người ký đại diện không được là chính nhân viên của hợp đồng.");
        }

        if (errors.Count > 0)
        {
            ErrorMessage = string.Join(
                Environment.NewLine,
                errors.Select(error => "• " + error));
            return null;
        }

        return new ContractInputData(
            contractCode,
            SelectedEmployee!.EmployeeId,
            SelectedEmployee.EmployeeCode,
            SelectedContractType!.Code,
            startDate!.Value,
            endDate,
            SelectedPosition!.PositionId,
            basicSalary,
            probationRate,
            WorkingLocation.Trim(),
            NullIfWhiteSpace(Note));
    }

    private static void ApplyInputToContract(
        Contract contract,
        ContractInputData input)
    {
        contract.ContractCode = input.ContractCode;
        contract.EmployeeId = input.EmployeeId;
        contract.ContractType = input.ContractType;
        contract.StartDate = input.StartDate;
        contract.EndDate = input.EndDate;
        contract.PositionId = input.PositionId;
        contract.BasicSalary = input.BasicSalary;
        contract.ProbationSalaryRate = input.ProbationSalaryRate;
        contract.WorkingLocation = input.WorkingLocation;
        contract.Note = input.Note!;
    }

    private void BrowsePdf()
    {
        if (!CanBrowsePdf)
        {
            return;
        }

        var dialog = new OpenFileDialog
        {
            Title = "Chọn file PDF hợp đồng",
            Filter = "Tài liệu PDF|*.pdf",
            CheckFileExists = true,
            Multiselect = false
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        _pendingPdfSourcePath = dialog.FileName;
        NotifyPdfStateChanged();
    }

    private void ClearPendingPdf()
    {
        _pendingPdfSourcePath = null;
        NotifyPdfStateChanged();
    }

    private void OpenPdf()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(_storedFilePath))
            {
                ErrorMessage = "Hợp đồng chưa có file PDF đã lưu.";
                return;
            }

            ContractFileStorage.OpenPdf(_storedFilePath);
        }
        catch (Exception exception)
        {
            ErrorMessage =
                "Không thể mở file PDF.\n"
                + GetReadableExceptionMessage(exception);
        }
    }

    private void PrintPdf()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(_storedFilePath))
            {
                ErrorMessage = "Hợp đồng chưa có file PDF đã lưu.";
                return;
            }

            ContractFileStorage.PrintPdf(_storedFilePath);
            SuccessMessage =
                "Đã gửi yêu cầu in đến ứng dụng PDF mặc định của Windows.";
        }
        catch (Exception exception)
        {
            ErrorMessage =
                "Không thể in file PDF. Ứng dụng PDF mặc định có thể "
                + "không hỗ trợ lệnh Print.\n"
                + GetReadableExceptionMessage(exception);
        }
    }

    private static void ApplyRowAppearance(ContractRowItem row)
    {
        (row.StatusForeground, row.StatusBackground) =
            row.ContractStatus switch
            {
                "ACTIVE" =>
                    (CreateBrush("#027A48"), CreateBrush("#D1FADF")),
                "DRAFT" =>
                    (CreateBrush("#175CD3"), CreateBrush("#D1E9FF")),
                "EXPIRED" =>
                    (CreateBrush("#B54708"), CreateBrush("#FEF0C7")),
                "TERMINATED" =>
                    (CreateBrush("#B42318"), CreateBrush("#FEE4E2")),
                "CANCELLED" =>
                    (CreateBrush("#475467"), CreateBrush("#F2F4F7")),
                _ =>
                    (CreateBrush("#475467"), CreateBrush("#F2F4F7"))
            };
    }

    private void NotifyCountProperties()
    {
        OnPropertyChanged(nameof(ContractCountText));
        OnPropertyChanged(nameof(LoadingText));
    }

    private void NotifyTypeStateChanged()
    {
        OnPropertyChanged(nameof(IsProbation));
        OnPropertyChanged(nameof(RequiresEndDate));
        OnPropertyChanged(nameof(CanEditEndDate));
        OnPropertyChanged(nameof(CanEditProbationRate));
        OnPropertyChanged(nameof(EndDateHint));
    }

    private void NotifyPdfStateChanged()
    {
        OnPropertyChanged(nameof(HasPendingPdf));
        OnPropertyChanged(nameof(HasStoredPdf));
        OnPropertyChanged(nameof(PdfDisplayName));
        OnPropertyChanged(nameof(PdfPathText));
    }

    private void NotifyFormStateChanged()
    {
        OnPropertyChanged(nameof(IsExistingContract));
        OnPropertyChanged(nameof(IsDraft));
        OnPropertyChanged(nameof(IsActive));
        OnPropertyChanged(nameof(IsTerminated));
        OnPropertyChanged(nameof(CanEditDraft));
        OnPropertyChanged(nameof(CanSelectEmployee));
        OnPropertyChanged(nameof(CanEditEndDate));
        OnPropertyChanged(nameof(CanEditProbationRate));
        OnPropertyChanged(nameof(CanEditSigningInformation));
        OnPropertyChanged(nameof(CanBrowsePdf));
        OnPropertyChanged(nameof(CanSign));
        OnPropertyChanged(nameof(CanActivate));
        OnPropertyChanged(nameof(CanTerminate));
        OnPropertyChanged(nameof(CanCancelContract));
        OnPropertyChanged(nameof(FormTitle));
        OnPropertyChanged(nameof(FormDescription));
        OnPropertyChanged(nameof(SaveButtonText));
        OnPropertyChanged(nameof(CurrentStatusDescription));
        OnPropertyChanged(nameof(TerminationSummaryText));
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

    private static string NormalizeContractCode(string? value)
    {
        return value?.Trim().ToUpperInvariant() ?? string.Empty;
    }

    private static string? NullIfWhiteSpace(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static string GetReadableExceptionMessage(Exception exception)
    {
        return exception.GetBaseException().Message;
    }

    private static Brush CreateBrush(string color)
    {
        return new BrushConverter().ConvertFromString(color) as Brush
               ?? Brushes.SteelBlue;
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

public sealed class ContractRowItem
{
    public long ContractId { get; init; }
    public string ContractCode { get; init; } = string.Empty;
    public long EmployeeId { get; init; }
    public string EmployeeCode { get; init; } = string.Empty;
    public string EmployeeFullName { get; init; } = string.Empty;
    public string EmployeeDisplayName { get; init; } = string.Empty;
    public string DepartmentName { get; init; } = string.Empty;
    public string ContractType { get; init; } = string.Empty;
    public DateOnly? SignedDate { get; init; }
    public DateOnly StartDate { get; init; }
    public DateOnly? EndDate { get; init; }
    public long? SignedByEmployeeId { get; init; }
    public string SignerDisplayName { get; init; } = string.Empty;
    public long PositionId { get; init; }
    public string PositionName { get; init; } = string.Empty;
    public decimal BasicSalary { get; init; }
    public decimal? ProbationSalaryRate { get; init; }
    public string WorkingLocation { get; init; } = string.Empty;
    public string ContractStatus { get; init; } = string.Empty;
    public string? FilePath { get; init; }
    public string? Note { get; init; }
    public DateOnly? TerminationDate { get; init; }
    public string? TerminationReason { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }
    public int? DaysRemaining { get; init; }
    public Brush StatusForeground { get; set; } = Brushes.SteelBlue;
    public Brush StatusBackground { get; set; } = Brushes.Transparent;

    public string ContractTypeText =>
        ContractType switch
        {
            "PROBATION" => "Thử việc",
            "FIXED_TERM" => "Có thời hạn",
            "INDEFINITE" => "Không xác định",
            _ => ContractType
        };

    public string ContractStatusText =>
        ContractStatus switch
        {
            "DRAFT" => "Bản nháp",
            "ACTIVE" => "Đang hiệu lực",
            "EXPIRED" => "Hết hạn",
            "TERMINATED" => "Đã chấm dứt",
            "CANCELLED" => "Đã hủy",
            _ => ContractStatus
        };

    public string EffectivePeriodText =>
        EndDate.HasValue
            ? $"{StartDate:dd/MM/yyyy} - {EndDate:dd/MM/yyyy}"
            : $"Từ {StartDate:dd/MM/yyyy}";

    public string BasicSalaryText => $"{BasicSalary:N0} đ";

    public string DaysRemainingText =>
        DaysRemaining switch
        {
            null => "Không xác định thời hạn.",
            < 0 => $"Đã quá hạn {Math.Abs(DaysRemaining.Value):N0} ngày.",
            0 => "Hết hạn hôm nay.",
            _ => $"Còn {DaysRemaining.Value:N0} ngày."
        };
}

public sealed record ContractEmployeeOption(
    long EmployeeId,
    string EmployeeCode,
    string FullName,
    string DepartmentName,
    long CurrentPositionId,
    string WorkLocation,
    string EmploymentStatus)
{
    public string DisplayName =>
        $"{EmployeeCode} - {FullName} ({DepartmentName})";
}

public sealed record ContractPositionOption(
    long PositionId,
    string PositionCode,
    string PositionName,
    bool IsActive)
{
    public string DisplayName =>
        $"{PositionCode} - {PositionName}"
        + (IsActive ? string.Empty : " (Ngừng sử dụng)");
}

public sealed record ContractSignerOption(
    long EmployeeId,
    string EmployeeCode,
    string FullName,
    string PositionName)
{
    public string DisplayName =>
        $"{EmployeeCode} - {FullName} ({PositionName})";
}

public sealed record ContractTypeOption(
    string Code,
    string DisplayName);

public sealed record ContractTypeFilter(
    string DisplayName,
    string? Code);

public sealed record ContractStatusFilter(
    string DisplayName,
    string? Code);

internal sealed record ContractInputData(
    string ContractCode,
    long EmployeeId,
    string EmployeeCode,
    string ContractType,
    DateOnly StartDate,
    DateOnly? EndDate,
    long PositionId,
    decimal BasicSalary,
    decimal? ProbationSalaryRate,
    string WorkingLocation,
    string? Note);