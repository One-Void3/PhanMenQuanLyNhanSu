using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;
using PM_QuanLyNhanSu.Commands;
using PM_QuanLyNhanSu.Models;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Net.Mail;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PM_QuanLyNhanSu.ViewModels;

public sealed class EmployeeViewModel : INotifyPropertyChanged
{
    private static readonly Regex PhoneRegex =
        new(@"^0[35789][0-9]{8}$",
            RegexOptions.Compiled);

    private static readonly Regex CitizenIdRegex =
        new(@"^[0-9]{12}$",
            RegexOptions.Compiled);

    private static readonly Regex TenDigitNumberRegex =
        new(@"^[0-9]{10}$",
            RegexOptions.Compiled);

    private static readonly Regex BankAccountRegex =
        new(@"^[0-9]{6,20}$",
            RegexOptions.Compiled);

    private static readonly HashSet<string> AllowedAvatarExtensions =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg",
            ".jpeg",
            ".png"
        };

    private readonly string _roleCode;

    private EmployeeRow? _selectedEmployee;
    private LookupOption? _selectedDepartment;
    private LookupOption? _selectedPosition;
    private ManagerOption? _selectedManager;
    private StatusOption? _selectedEmploymentStatus;

    private LookupOption? _selectedDepartmentFilter;
    private LookupOption? _selectedPositionFilter;
    private StatusOption? _selectedStatusFilter;

    private long _editingEmployeeId;
    private string _searchText = string.Empty;
    private string _employeeCode = string.Empty;
    private string _fullName = string.Empty;
    private string _phone = string.Empty;
    private string _email = string.Empty;
    private string _citizenId = string.Empty;
    private string _address = string.Empty;
    private string _taxCode = string.Empty;
    private string _socialInsuranceNumber = string.Empty;
    private string _bankAccountNumber = string.Empty;
    private string _bankName = string.Empty;
    private string _workLocation = string.Empty;

    private bool _isMale;
    private bool _isFemale;
    private DateTime? _dateOfBirth;
    private DateTime? _hireDate;
    private DateTime? _terminationDate;

    private bool _isBusy;
    private string _errorMessage = string.Empty;
    private string _successMessage = string.Empty;

    private string _storedAvatarPath = string.Empty;
    private string? _pendingAvatarSourcePath;
    private bool _removeExistingAvatar;
    private ImageSource? _avatarPreview;

    public EmployeeViewModel()
    {
        _roleCode = App.CurrentUser.RoleCode
            .Trim()
            .ToUpperInvariant();

        EmploymentStatuses =
        [
            new StatusOption("Thử việc", "PROBATION"),
            new StatusOption("Đang làm việc", "WORKING"),
            new StatusOption("Đang nghỉ phép", "ON_LEAVE"),
            new StatusOption("Đã nghỉ việc", "RESIGNED")
        ];

        StatusFilters =
        [
            new StatusOption("Tất cả trạng thái", null),
            ..EmploymentStatuses
        ];

        SearchCommand =
            new RelayCommand(
                async _ => await LoadEmployeesAsync());

        ClearSearchCommand =
            new RelayCommand(
                async _ => await ClearSearchAsync());

        NewCommand =
            new RelayCommand(
                async _ => await StartNewAsync());

        SaveCommand =
            new RelayCommand(
                async _ => await SaveAsync());

        CancelCommand =
            new RelayCommand(
                async _ => await CancelEditAsync());

        BrowseAvatarCommand =
            new RelayCommand(
                _ => BrowseAvatar());

        RemoveAvatarCommand =
            new RelayCommand(
                _ => RemoveAvatar());
    }

    public ObservableCollection<EmployeeRow> Employees { get; } = [];

    public ObservableCollection<LookupOption> DepartmentOptions { get; } = [];

    public ObservableCollection<LookupOption> PositionOptions { get; } = [];

    public ObservableCollection<ManagerOption> ManagerOptions { get; } = [];

    public ObservableCollection<LookupOption> DepartmentFilters { get; } = [];

    public ObservableCollection<LookupOption> PositionFilters { get; } = [];

    public IReadOnlyList<StatusOption> EmploymentStatuses { get; }

    public IReadOnlyList<StatusOption> StatusFilters { get; }

    public ICommand SearchCommand { get; }

    public ICommand ClearSearchCommand { get; }

    public ICommand NewCommand { get; }

    public ICommand SaveCommand { get; }

    public ICommand CancelCommand { get; }

    public ICommand BrowseAvatarCommand { get; }

    public ICommand RemoveAvatarCommand { get; }

    public bool CanView =>
        _roleCode is "ADMIN"
            or "HR"
            or "MANAGER"
            or "EMPLOYEE";

    public bool CanEdit =>
        _roleCode is "ADMIN" or "HR";

    public bool CanAdd =>
        CanEdit;

    public bool ShowReadOnlyNotice =>
        !CanEdit;

    public string ReadOnlyNoticeText =>
        _roleCode switch
        {
            "MANAGER" =>
                "Bạn chỉ được xem nhân viên cấp dưới hoặc nhân viên thuộc phòng mình phụ trách.",

            "EMPLOYEE" =>
                "Bạn chỉ được xem hồ sơ cá nhân của mình.",

            _ =>
                "Bạn chỉ có quyền xem thông tin nhân viên."
        };

    public string PermissionText =>
        _roleCode switch
        {
            "ADMIN" =>
                "Quyền hiện tại: Toàn quyền quản lý nhân viên.",

            "HR" =>
                "Quyền hiện tại: Thêm, sửa, tìm kiếm và xem nhân viên.",

            "MANAGER" =>
                "Quyền hiện tại: Xem nhân viên cấp dưới.",

            "EMPLOYEE" =>
                "Quyền hiện tại: Xem hồ sơ cá nhân.",

            _ =>
                "Tài khoản không có quyền truy cập phân hệ nhân viên."
        };

    public string SearchText
    {
        get => _searchText;
        set => SetProperty(ref _searchText, value);
    }

    public LookupOption? SelectedDepartmentFilter
    {
        get => _selectedDepartmentFilter;
        set => SetProperty(ref _selectedDepartmentFilter, value);
    }

    public LookupOption? SelectedPositionFilter
    {
        get => _selectedPositionFilter;
        set => SetProperty(ref _selectedPositionFilter, value);
    }

    public StatusOption? SelectedStatusFilter
    {
        get => _selectedStatusFilter;
        set => SetProperty(ref _selectedStatusFilter, value);
    }

    public EmployeeRow? SelectedEmployee
    {
        get => _selectedEmployee;
        set
        {
            if (!SetProperty(ref _selectedEmployee, value))
            {
                return;
            }

            if (value is not null)
            {
                ApplySelectedEmployee(value);

                _ = LoadManagerOptionsSafelyAsync(
                    value.EmployeeId,
                    value.ManagerId);
            }
        }
    }

    public LookupOption? SelectedDepartment
    {
        get => _selectedDepartment;
        set => SetProperty(ref _selectedDepartment, value);
    }

    public LookupOption? SelectedPosition
    {
        get => _selectedPosition;
        set => SetProperty(ref _selectedPosition, value);
    }

    public ManagerOption? SelectedManager
    {
        get => _selectedManager;
        set => SetProperty(ref _selectedManager, value);
    }

    public StatusOption? SelectedEmploymentStatus
    {
        get => _selectedEmploymentStatus;
        set => SetProperty(ref _selectedEmploymentStatus, value);
    }

    public string EmployeeCode
    {
        get => _employeeCode;
        set => SetProperty(ref _employeeCode, value);
    }

    public string FullName
    {
        get => _fullName;
        set => SetProperty(ref _fullName, value);
    }

    public bool IsMale
    {
        get => _isMale;
        set
        {
            if (!SetProperty(ref _isMale, value))
            {
                return;
            }

            if (value)
            {
                _isFemale = false;
                OnPropertyChanged(nameof(IsFemale));
            }
        }
    }

    public bool IsFemale
    {
        get => _isFemale;
        set
        {
            if (!SetProperty(ref _isFemale, value))
            {
                return;
            }

            if (value)
            {
                _isMale = false;
                OnPropertyChanged(nameof(IsMale));
            }
        }
    }

    public DateTime? DateOfBirth
    {
        get => _dateOfBirth;
        set => SetProperty(ref _dateOfBirth, value);
    }

    public string Phone
    {
        get => _phone;
        set => SetProperty(ref _phone, value);
    }

    public string Email
    {
        get => _email;
        set => SetProperty(ref _email, value);
    }

    public string CitizenId
    {
        get => _citizenId;
        set => SetProperty(ref _citizenId, value);
    }

    public string Address
    {
        get => _address;
        set => SetProperty(ref _address, value);
    }

    public DateTime? HireDate
    {
        get => _hireDate;
        set => SetProperty(ref _hireDate, value);
    }

    public DateTime? TerminationDate
    {
        get => _terminationDate;
        set => SetProperty(ref _terminationDate, value);
    }

    public string TaxCode
    {
        get => _taxCode;
        set => SetProperty(ref _taxCode, value);
    }

    public string SocialInsuranceNumber
    {
        get => _socialInsuranceNumber;
        set => SetProperty(ref _socialInsuranceNumber, value);
    }

    public string BankAccountNumber
    {
        get => _bankAccountNumber;
        set => SetProperty(ref _bankAccountNumber, value);
    }

    public string BankName
    {
        get => _bankName;
        set => SetProperty(ref _bankName, value);
    }

    public string WorkLocation
    {
        get => _workLocation;
        set => SetProperty(ref _workLocation, value);
    }

    public ImageSource? AvatarPreview
    {
        get => _avatarPreview;
        private set
        {
            if (SetProperty(ref _avatarPreview, value))
            {
                OnPropertyChanged(nameof(HasAvatar));
            }
        }
    }

    public bool HasAvatar =>
        AvatarPreview is not null;

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                OnPropertyChanged(nameof(LoadingText));
                OnPropertyChanged(nameof(CanChooseManager));
            }
        }
    }

    public bool IsExistingEmployee =>
        _editingEmployeeId > 0;

    public bool CanChooseManager =>
        CanEdit && !IsBusy;

    public string FormTitle =>
        IsExistingEmployee
            ? "Cập nhật hồ sơ nhân viên"
            : "Thêm nhân viên";

    public string FormDescription =>
        IsExistingEmployee
            ? $"{EmployeeCode} - {FullName}"
            : "Nhập đầy đủ thông tin bắt buộc và chọn danh mục liên quan.";

    public string SaveButtonText =>
        IsExistingEmployee
            ? "Lưu thay đổi"
            : "Thêm nhân viên";

    public string EmployeeCountText =>
        $"{Employees.Count:N0} nhân viên";

    public string LoadingText =>
        IsBusy
            ? "Đang xử lý dữ liệu..."
            : $"Đang hiển thị {Employees.Count:N0} nhân viên.";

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
                "Tài khoản hiện tại không có quyền truy cập quản lý nhân viên.";
            return;
        }

        await LoadLookupDataAsync();
        await LoadEmployeesAsync();
    }

    private async Task LoadLookupDataAsync()
    {
        await using QuanLyNhanSuContext context =
            App.CreateDbContext();

        var departments = await context.Departments
            .AsNoTracking()
            .OrderByDescending(department =>
                department.IsActive)
            .ThenBy(department =>
                department.DepartmentName)
            .Select(department => new LookupOption(
                department.DepartmentId,
                department.DepartmentName
                + (department.IsActive
                    ? string.Empty
                    : " (Ngừng hoạt động)"),
                department.IsActive))
            .ToListAsync();

        var positions = await context.Jobpositions
            .AsNoTracking()
            .OrderByDescending(position =>
                position.IsActive)
            .ThenBy(position =>
                position.PositionName)
            .Select(position => new LookupOption(
                position.PositionId,
                position.PositionName
                + (position.IsActive
                    ? string.Empty
                    : " (Ngừng sử dụng)"),
                position.IsActive))
            .ToListAsync();

        DepartmentOptions.Clear();
        DepartmentFilters.Clear();

        DepartmentFilters.Add(
            new LookupOption(
                null,
                "Tất cả phòng ban",
                true));

        foreach (LookupOption department in departments)
        {
            DepartmentOptions.Add(department);
            DepartmentFilters.Add(department);
        }

        PositionOptions.Clear();
        PositionFilters.Clear();

        PositionFilters.Add(
            new LookupOption(
                null,
                "Tất cả chức vụ",
                true));

        foreach (LookupOption position in positions)
        {
            PositionOptions.Add(position);
            PositionFilters.Add(position);
        }

        SelectedDepartmentFilter =
            DepartmentFilters[0];

        SelectedPositionFilter =
            PositionFilters[0];

        SelectedStatusFilter =
            StatusFilters[0];
    }

    private async Task LoadEmployeesAsync(
        long? selectEmployeeId = null)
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

            IQueryable<Employee> query =
                ApplyRoleScope(
                    context.Employees.AsNoTracking());

            string keyword =
                SearchText.Trim();

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                string pattern =
                    $"%{keyword}%";

                query = query.Where(employee =>
                    EF.Functions.ILike(
                        employee.EmployeeCode,
                        pattern)
                    || EF.Functions.ILike(
                        employee.FullName,
                        pattern)
                    || EF.Functions.ILike(
                        employee.Email,
                        pattern)
                    || EF.Functions.ILike(
                        employee.Phone,
                        pattern)
                    || EF.Functions.ILike(
                        employee.CitizenId,
                        pattern));
            }

            if (SelectedDepartmentFilter?.Id
                is long departmentId)
            {
                query = query.Where(employee =>
                    employee.DepartmentId ==
                    departmentId);
            }

            if (SelectedPositionFilter?.Id
                is long positionId)
            {
                query = query.Where(employee =>
                    employee.PositionId ==
                    positionId);
            }

            if (SelectedStatusFilter?.Code
                is string status)
            {
                query = query.Where(employee =>
                    employee.EmploymentStatus ==
                    status);
            }

            var data = await query
                .OrderBy(employee =>
                    employee.FullName)
                .Select(employee => new
                {
                    employee.EmployeeId,
                    employee.EmployeeCode,
                    employee.FullName,
                    employee.Gender,
                    employee.DateOfBirth,
                    employee.Phone,
                    employee.Email,
                    employee.CitizenId,
                    employee.Address,
                    employee.AvatarPath,
                    employee.HireDate,
                    employee.TerminationDate,
                    employee.EmploymentStatus,
                    employee.DepartmentId,
                    DepartmentName =
                        employee.DepartmentNavigation.DepartmentName,
                    employee.PositionId,
                    PositionName =
                        employee.Position.PositionName,
                    employee.ManagerId,
                    ManagerName =
                        employee.Manager == null
                            ? "Chưa có"
                            : employee.Manager.FullName,
                    employee.TaxCode,
                    employee.SocialInsuranceNumber,
                    employee.BankAccountNumber,
                    employee.BankName,
                    employee.WorkLocation
                })
                .ToListAsync();

            Employees.Clear();

            foreach (var employee in data)
            {
                (string statusText,
                 Brush foreground,
                 Brush background) =
                    GetStatusAppearance(
                        employee.EmploymentStatus);

                Employees.Add(new EmployeeRow
                {
                    EmployeeId =
                        employee.EmployeeId,

                    EmployeeCode =
                        employee.EmployeeCode,

                    FullName =
                        employee.FullName,

                    Gender =
                        employee.Gender,

                    DateOfBirth =
                        employee.DateOfBirth,

                    Phone =
                        employee.Phone,

                    Email =
                        employee.Email,

                    CitizenId =
                        employee.CitizenId,

                    Address =
                        employee.Address,

                    AvatarPath =
                        employee.AvatarPath ?? string.Empty,

                    HireDate =
                        employee.HireDate,

                    TerminationDate =
                        employee.TerminationDate,

                    EmploymentStatus =
                        employee.EmploymentStatus,

                    DepartmentId =
                        employee.DepartmentId,

                    DepartmentName =
                        employee.DepartmentName,

                    PositionId =
                        employee.PositionId,

                    PositionName =
                        employee.PositionName,

                    ManagerId =
                        employee.ManagerId,

                    ManagerName =
                        employee.ManagerName,

                    TaxCode =
                        employee.TaxCode ?? string.Empty,

                    SocialInsuranceNumber =
                        employee.SocialInsuranceNumber
                        ?? string.Empty,

                    BankAccountNumber =
                        employee.BankAccountNumber
                        ?? string.Empty,

                    BankName =
                        employee.BankName
                        ?? string.Empty,

                    WorkLocation =
                        employee.WorkLocation
                        ?? string.Empty,

                    StatusText =
                        statusText,

                    StatusForeground =
                        foreground,

                    StatusBackground =
                        background
                });
            }

            OnPropertyChanged(
                nameof(EmployeeCountText));

            OnPropertyChanged(
                nameof(LoadingText));

            if (selectEmployeeId.HasValue)
            {
                SelectedEmployee =
                    Employees.FirstOrDefault(employee =>
                        employee.EmployeeId ==
                        selectEmployeeId.Value);
            }
            else if (SelectedEmployee is not null)
            {
                SelectedEmployee =
                    Employees.FirstOrDefault(employee =>
                        employee.EmployeeId ==
                        SelectedEmployee.EmployeeId);
            }
        }
        catch (Exception exception)
        {
            ErrorMessage =
                "Không thể tải danh sách nhân viên.\n"
                + GetReadableExceptionMessage(
                    exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private IQueryable<Employee> ApplyRoleScope(
        IQueryable<Employee> query)
    {
        return _roleCode switch
        {
            "ADMIN" or "HR" =>
                query,

            "MANAGER" =>
                query.Where(employee =>
                    employee.ManagerId ==
                    App.CurrentUser.EmployeeId
                    || employee.DepartmentNavigation
                        .ManagerEmployeeId ==
                        App.CurrentUser.EmployeeId),

            "EMPLOYEE" =>
                query.Where(employee =>
                    employee.EmployeeId ==
                    App.CurrentUser.EmployeeId),

            _ =>
                query.Where(_ => false)
        };
    }

    private async Task ClearSearchAsync()
    {
        SearchText = string.Empty;

        SelectedDepartmentFilter =
            DepartmentFilters.FirstOrDefault();

        SelectedPositionFilter =
            PositionFilters.FirstOrDefault();

        SelectedStatusFilter =
            StatusFilters[0];

        await LoadEmployeesAsync();
    }

    private async Task StartNewAsync()
    {
        if (!CanAdd)
        {
            return;
        }

        SelectedEmployee = null;
        _editingEmployeeId = 0;

        EmployeeCode = string.Empty;
        FullName = string.Empty;
        IsMale = false;
        IsFemale = false;
        DateOfBirth = null;
        Phone = string.Empty;
        Email = string.Empty;
        CitizenId = string.Empty;
        Address = string.Empty;

        HireDate = DateTime.Today;
        TerminationDate = null;
        SelectedEmploymentStatus =
            EmploymentStatuses.First(status =>
                status.Code == "WORKING");

        SelectedDepartment = null;
        SelectedPosition = null;

        TaxCode = string.Empty;
        SocialInsuranceNumber = string.Empty;
        BankName = string.Empty;
        BankAccountNumber = string.Empty;
        WorkLocation = string.Empty;

        _storedAvatarPath = string.Empty;
        _pendingAvatarSourcePath = null;
        _removeExistingAvatar = false;
        AvatarPreview = null;

        ClearMessages();

        await LoadManagerOptionsAsync(
            editingEmployeeId: 0,
            selectedManagerId: null);

        NotifyFormStateChanged();
    }

    private async Task CancelEditAsync()
    {
        if (SelectedEmployee is null)
        {
            await StartNewAsync();
            return;
        }

        ApplySelectedEmployee(
            SelectedEmployee);

        await LoadManagerOptionsSafelyAsync(
            SelectedEmployee.EmployeeId,
            SelectedEmployee.ManagerId);

        ClearMessages();
    }

    private void ApplySelectedEmployee(
        EmployeeRow employee)
    {
        _editingEmployeeId =
            employee.EmployeeId;

        EmployeeCode =
            employee.EmployeeCode;

        FullName =
            employee.FullName;

        IsMale =
            employee.Gender == "MALE";

        IsFemale =
            employee.Gender == "FEMALE";

        DateOfBirth =
            employee.DateOfBirth.ToDateTime(
                TimeOnly.MinValue);

        Phone =
            employee.Phone;

        Email =
            employee.Email;

        CitizenId =
            employee.CitizenId;

        Address =
            employee.Address;

        HireDate =
            employee.HireDate.ToDateTime(
                TimeOnly.MinValue);

        TerminationDate =
            employee.TerminationDate?.ToDateTime(
                TimeOnly.MinValue);

        SelectedEmploymentStatus =
            EmploymentStatuses.FirstOrDefault(
                status =>
                    status.Code ==
                    employee.EmploymentStatus);

        SelectedDepartment =
            DepartmentOptions.FirstOrDefault(
                department =>
                    department.Id ==
                    employee.DepartmentId);

        SelectedPosition =
            PositionOptions.FirstOrDefault(
                position =>
                    position.Id ==
                    employee.PositionId);

        TaxCode =
            employee.TaxCode;

        SocialInsuranceNumber =
            employee.SocialInsuranceNumber;

        BankName =
            employee.BankName;

        BankAccountNumber =
            employee.BankAccountNumber;

        WorkLocation =
            employee.WorkLocation;

        _storedAvatarPath =
            employee.AvatarPath;

        _pendingAvatarSourcePath = null;
        _removeExistingAvatar = false;

        AvatarPreview =
            LoadImageSource(
                _storedAvatarPath);

        ClearMessages();
        NotifyFormStateChanged();
    }

    private async Task LoadManagerOptionsSafelyAsync(
        long editingEmployeeId,
        long? selectedManagerId)
    {
        try
        {
            await LoadManagerOptionsAsync(
                editingEmployeeId,
                selectedManagerId);
        }
        catch (Exception exception)
        {
            ErrorMessage =
                "Không thể tải danh sách người quản lý.\n"
                + GetReadableExceptionMessage(
                    exception);
        }
    }

    private async Task LoadManagerOptionsAsync(
        long editingEmployeeId,
        long? selectedManagerId)
    {
        await using QuanLyNhanSuContext context =
            App.CreateDbContext();

        var managers = await context.Employees
            .AsNoTracking()
            .Where(employee =>
                employee.EmployeeId !=
                    editingEmployeeId
                && employee.EmploymentStatus !=
                    "RESIGNED"
                && employee.Position.IsManagement)
            .OrderBy(employee =>
                employee.FullName)
            .Select(employee =>
                new ManagerOption(
                    employee.EmployeeId,
                    employee.EmployeeCode
                    + " - "
                    + employee.FullName
                    + " ("
                    + employee.Position.PositionName
                    + ", "
                    + employee.DepartmentNavigation
                        .DepartmentName
                    + ")"))
            .ToListAsync();

        ManagerOptions.Clear();

        ManagerOptions.Add(
            new ManagerOption(
                null,
                "Không chọn người quản lý trực tiếp"));

        foreach (ManagerOption manager
                 in managers)
        {
            ManagerOptions.Add(manager);
        }

        SelectedManager =
            ManagerOptions.FirstOrDefault(manager =>
                manager.EmployeeId ==
                selectedManagerId)
            ?? ManagerOptions[0];
    }

    private void BrowseAvatar()
    {
        if (!CanEdit)
        {
            return;
        }

        var dialog =
            new OpenFileDialog
            {
                Title =
                    "Chọn ảnh đại diện nhân viên",

                Filter =
                    "Ảnh hỗ trợ|*.jpg;*.jpeg;*.png"
                    + "|Tất cả tệp|*.*",

                CheckFileExists =
                    true,

                Multiselect =
                    false
            };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        string extension =
            Path.GetExtension(
                dialog.FileName);

        if (!AllowedAvatarExtensions.Contains(
                extension))
        {
            ErrorMessage =
                "Ảnh đại diện chỉ hỗ trợ JPG, JPEG hoặc PNG.";
            return;
        }

        _pendingAvatarSourcePath =
            dialog.FileName;

        _removeExistingAvatar =
            false;

        AvatarPreview =
            LoadImageSource(
                dialog.FileName);

        ClearMessages();
    }

    private void RemoveAvatar()
    {
        if (!CanEdit)
        {
            return;
        }

        _pendingAvatarSourcePath =
            null;

        _removeExistingAvatar =
            true;

        AvatarPreview =
            null;

        ClearMessages();
    }

    private async Task SaveAsync()
    {
        if (!CanEdit || IsBusy)
        {
            return;
        }

        IsBusy = true;
        ClearMessages();

        string? copiedAvatarAbsolutePath =
            null;

        try
        {
            await using QuanLyNhanSuContext context =
                App.CreateDbContext();

            if (!await ValidateAsync(context))
            {
                return;
            }

            bool wasExisting =
                IsExistingEmployee;

            Employee employee;

            if (wasExisting)
            {
                employee =
                    await context.Employees
                        .SingleOrDefaultAsync(item =>
                            item.EmployeeId ==
                            _editingEmployeeId)
                    ?? throw new InvalidOperationException(
                        "Nhân viên cần cập nhật không còn tồn tại.");
            }
            else
            {
                employee =
                    new Employee();

                context.Employees.Add(
                    employee);
            }

            MapFormToEntity(
                employee);

            if (_pendingAvatarSourcePath
                is not null)
            {
                AvatarSaveResult avatar =
                    SaveAvatarFile(
                        _pendingAvatarSourcePath,
                        EmployeeCode);

                employee.AvatarPath =
                    avatar.RelativePath;

                copiedAvatarAbsolutePath =
                    avatar.AbsolutePath;
            }
            else if (_removeExistingAvatar)
            {
                employee.AvatarPath =
                    null!;
            }
            else
            {
                employee.AvatarPath =
                    string.IsNullOrWhiteSpace(
                        _storedAvatarPath)
                        ? null!
                        : _storedAvatarPath;
            }

            await context.SaveChangesAsync();

            long savedEmployeeId =
                employee.EmployeeId;

            string successMessage =
                wasExisting
                    ? "Cập nhật hồ sơ nhân viên thành công."
                    : "Thêm nhân viên thành công. "
                      + "Tài khoản đăng nhập được tạo ở phân hệ "
                      + "\"Tài khoản & vai trò\".";

            IsBusy = false;

            await LoadEmployeesAsync(
                savedEmployeeId);

            SuccessMessage =
                successMessage;
        }
        catch (Exception exception)
        {
            if (copiedAvatarAbsolutePath
                is not null)
            {
                TryDeleteFile(
                    copiedAvatarAbsolutePath);
            }

            ErrorMessage =
                "Không thể lưu hồ sơ nhân viên.\n"
                + GetReadableExceptionMessage(
                    exception);
        }
        finally
        {
            IsBusy = false;
            NotifyFormStateChanged();
        }
    }

    private void MapFormToEntity(
        Employee employee)
    {
        employee.EmployeeCode =
            EmployeeCode
                .Trim()
                .ToUpperInvariant();

        employee.FullName =
            FullName.Trim();

        employee.Gender =
            IsMale
                ? "MALE"
                : "FEMALE";

        employee.DateOfBirth =
            DateOnly.FromDateTime(
                DateOfBirth!.Value);

        employee.Phone =
            Phone.Trim();

        employee.Email =
            Email
                .Trim()
                .ToLowerInvariant();

        employee.CitizenId =
            CitizenId.Trim();

        employee.Address =
            Address.Trim();

        employee.HireDate =
            DateOnly.FromDateTime(
                HireDate!.Value);

        employee.TerminationDate =
            TerminationDate.HasValue
                ? DateOnly.FromDateTime(
                    TerminationDate.Value)
                : null;

        employee.EmploymentStatus =
            SelectedEmploymentStatus!.Code!;

        employee.DepartmentId =
            SelectedDepartment!.Id!.Value;

        employee.PositionId =
            SelectedPosition!.Id!.Value;

        employee.ManagerId =
            SelectedManager?.EmployeeId;

        employee.TaxCode =
            NullIfWhiteSpace(
                TaxCode)!;

        employee.SocialInsuranceNumber =
            NullIfWhiteSpace(
                SocialInsuranceNumber)!;

        employee.BankName =
            NullIfWhiteSpace(
                BankName)!;

        employee.BankAccountNumber =
            NullIfWhiteSpace(
                BankAccountNumber)!;

        employee.WorkLocation =
            NullIfWhiteSpace(
                WorkLocation)!;
    }

    private async Task<bool> ValidateAsync(
        QuanLyNhanSuContext context)
    {
        List<string> errors = [];

        string employeeCode =
            EmployeeCode
                .Trim()
                .ToUpperInvariant();

        string fullName =
            FullName.Trim();

        string phone =
            Phone.Trim();

        string email =
            Email
                .Trim()
                .ToLowerInvariant();

        string citizenId =
            CitizenId.Trim();

        string address =
            Address.Trim();

        string? taxCode =
            NullIfWhiteSpace(
                TaxCode);

        string? socialInsurance =
            NullIfWhiteSpace(
                SocialInsuranceNumber);

        string? bankName =
            NullIfWhiteSpace(
                BankName);

        string? bankAccount =
            NullIfWhiteSpace(
                BankAccountNumber);

        string? workLocation =
            NullIfWhiteSpace(
                WorkLocation);

        if (string.IsNullOrWhiteSpace(
                employeeCode))
        {
            errors.Add(
                "Mã nhân viên không được để trống.");
        }
        else if (employeeCode.Length > 20)
        {
            errors.Add(
                "Mã nhân viên không được vượt quá 20 ký tự.");
        }

        if (string.IsNullOrWhiteSpace(
                fullName))
        {
            errors.Add(
                "Họ tên không được để trống.");
        }
        else if (fullName.Length > 150)
        {
            errors.Add(
                "Họ tên không được vượt quá 150 ký tự.");
        }

        if (!IsMale && !IsFemale)
        {
            errors.Add(
                "Vui lòng chọn giới tính.");
        }

        if (!DateOfBirth.HasValue)
        {
            errors.Add(
                "Vui lòng chọn ngày sinh.");
        }

        if (!HireDate.HasValue)
        {
            errors.Add(
                "Vui lòng chọn ngày vào làm.");
        }

        if (DateOfBirth.HasValue
            && HireDate.HasValue
            && HireDate.Value.Date <=
               DateOfBirth.Value.Date)
        {
            errors.Add(
                "Ngày vào làm phải sau ngày sinh.");
        }

        if (TerminationDate.HasValue
            && HireDate.HasValue
            && TerminationDate.Value.Date <
               HireDate.Value.Date)
        {
            errors.Add(
                "Ngày nghỉ việc không được trước ngày vào làm.");
        }

        if (!PhoneRegex.IsMatch(
                phone))
        {
            errors.Add(
                "Số điện thoại phải gồm 10 số và bắt đầu bằng 03, 05, 07, 08 hoặc 09.");
        }

        if (!MailAddress.TryCreate(
                email,
                out _))
        {
            errors.Add(
                "Email không đúng định dạng.");
        }

        if (!CitizenIdRegex.IsMatch(
                citizenId))
        {
            errors.Add(
                "CCCD phải gồm đúng 12 chữ số.");
        }

        if (string.IsNullOrWhiteSpace(
                address))
        {
            errors.Add(
                "Địa chỉ không được để trống.");
        }

        if (SelectedDepartment?.Id
            is null)
        {
            errors.Add(
                "Vui lòng chọn phòng ban.");
        }

        if (SelectedPosition?.Id
            is null)
        {
            errors.Add(
                "Vui lòng chọn chức vụ.");
        }

        if (SelectedEmploymentStatus?.Code
            is null)
        {
            errors.Add(
                "Vui lòng chọn trạng thái làm việc.");
        }

        if (workLocation?.Length > 255)
        {
            errors.Add(
                "Địa điểm làm việc không được vượt quá 255 ký tự.");
        }

        bool hasBankName =
            bankName is not null;

        bool hasBankAccount =
            bankAccount is not null;

        if (hasBankName != hasBankAccount)
        {
            errors.Add(
                "Tên ngân hàng và số tài khoản phải được nhập cùng nhau hoặc cùng để trống.");
        }

        if (bankName?.Length > 100)
        {
            errors.Add(
                "Tên ngân hàng không được vượt quá 100 ký tự.");
        }

        if (bankAccount is not null
            && !BankAccountRegex.IsMatch(
                bankAccount))
        {
            errors.Add(
                "Số tài khoản ngân hàng phải gồm từ 6 đến 20 chữ số.");
        }

        if (taxCode is not null
            && !TenDigitNumberRegex.IsMatch(
                taxCode)
            && taxCode != citizenId)
        {
            errors.Add(
                "Mã số thuế phải gồm 10 chữ số hoặc bằng số CCCD.");
        }

        if (socialInsurance is not null
            && !TenDigitNumberRegex.IsMatch(
                socialInsurance)
            && socialInsurance != citizenId)
        {
            errors.Add(
                "Số BHXH phải gồm 10 chữ số hoặc bằng số CCCD.");
        }

        if (_pendingAvatarSourcePath
            is not null)
        {
            string extension =
                Path.GetExtension(
                    _pendingAvatarSourcePath);

            if (!AllowedAvatarExtensions.Contains(
                    extension))
            {
                errors.Add(
                    "Ảnh đại diện chỉ hỗ trợ JPG, JPEG hoặc PNG.");
            }
        }

        long employeeId =
            _editingEmployeeId;

        if (!string.IsNullOrWhiteSpace(
                employeeCode))
        {
            bool duplicatedCode =
                await context.Employees
                    .AsNoTracking()
                    .AnyAsync(employee =>
                        employee.EmployeeId !=
                            employeeId
                        && employee.EmployeeCode ==
                            employeeCode);

            if (duplicatedCode)
            {
                errors.Add(
                    "Mã nhân viên đã tồn tại.");
            }
        }

        if (PhoneRegex.IsMatch(
                phone))
        {
            bool duplicatedPhone =
                await context.Employees
                    .AsNoTracking()
                    .AnyAsync(employee =>
                        employee.EmployeeId !=
                            employeeId
                        && employee.Phone ==
                            phone);

            if (duplicatedPhone)
            {
                errors.Add(
                    "Số điện thoại đã được sử dụng.");
            }
        }

        if (MailAddress.TryCreate(
                email,
                out _))
        {
            bool duplicatedEmail =
                await context.Employees
                    .AsNoTracking()
                    .AnyAsync(employee =>
                        employee.EmployeeId !=
                            employeeId
                        && EF.Functions.ILike(
                            employee.Email,
                            email));

            if (duplicatedEmail)
            {
                errors.Add(
                    "Email đã được sử dụng.");
            }
        }

        if (CitizenIdRegex.IsMatch(
                citizenId))
        {
            bool duplicatedCitizenId =
                await context.Employees
                    .AsNoTracking()
                    .AnyAsync(employee =>
                        employee.EmployeeId !=
                            employeeId
                        && employee.CitizenId ==
                            citizenId);

            if (duplicatedCitizenId)
            {
                errors.Add(
                    "CCCD đã tồn tại.");
            }
        }

        if (taxCode is not null)
        {
            bool duplicatedTaxCode =
                await context.Employees
                    .AsNoTracking()
                    .AnyAsync(employee =>
                        employee.EmployeeId !=
                            employeeId
                        && employee.TaxCode ==
                            taxCode);

            if (duplicatedTaxCode)
            {
                errors.Add(
                    "Mã số thuế đã được sử dụng.");
            }
        }

        if (socialInsurance is not null)
        {
            bool duplicatedSocialInsurance =
                await context.Employees
                    .AsNoTracking()
                    .AnyAsync(employee =>
                        employee.EmployeeId !=
                            employeeId
                        && employee
                            .SocialInsuranceNumber ==
                            socialInsurance);

            if (duplicatedSocialInsurance)
            {
                errors.Add(
                    "Số BHXH đã được sử dụng.");
            }
        }

        if (bankName is not null
            && bankAccount is not null)
        {
            bool duplicatedBankAccount =
                await context.Employees
                    .AsNoTracking()
                    .AnyAsync(employee =>
                        employee.EmployeeId !=
                            employeeId
                        && employee.BankName ==
                            bankName
                        && employee.BankAccountNumber ==
                            bankAccount);

            if (duplicatedBankAccount)
            {
                errors.Add(
                    "Tài khoản ngân hàng đã được sử dụng.");
            }
        }

        if (SelectedDepartment?.Id
            is long departmentId)
        {
            bool departmentExists =
                await context.Departments
                    .AsNoTracking()
                    .AnyAsync(department =>
                        department.DepartmentId ==
                            departmentId);

            if (!departmentExists)
            {
                errors.Add(
                    "Phòng ban được chọn không còn tồn tại.");
            }

            bool changedDepartment =
                !IsExistingEmployee
                || SelectedEmployee?.DepartmentId !=
                    departmentId;

            if (changedDepartment
                && SelectedDepartment.IsActive
                   is false)
            {
                errors.Add(
                    "Không thể phân nhân viên vào phòng ban đã ngừng hoạt động.");
            }
        }

        if (SelectedPosition?.Id
            is long positionId)
        {
            bool positionExists =
                await context.Jobpositions
                    .AsNoTracking()
                    .AnyAsync(position =>
                        position.PositionId ==
                            positionId);

            if (!positionExists)
            {
                errors.Add(
                    "Chức vụ được chọn không còn tồn tại.");
            }

            bool changedPosition =
                !IsExistingEmployee
                || SelectedEmployee?.PositionId !=
                    positionId;

            if (changedPosition
                && SelectedPosition.IsActive
                   is false)
            {
                errors.Add(
                    "Không thể gán chức vụ đã ngừng sử dụng.");
            }
        }

        if (SelectedManager?.EmployeeId
            is long managerId)
        {
            if (managerId == employeeId
                && employeeId > 0)
            {
                errors.Add(
                    "Nhân viên không được quản lý chính mình.");
            }
            else
            {
                bool validManager =
                    await context.Employees
                        .AsNoTracking()
                        .AnyAsync(manager =>
                            manager.EmployeeId ==
                                managerId
                            && manager.EmploymentStatus !=
                                "RESIGNED"
                            && manager.Position
                                .IsManagement);

                if (!validManager)
                {
                    errors.Add(
                        "Người quản lý phải chưa nghỉ việc và giữ chức vụ quản lý.");
                }

                if (employeeId > 0
                    && await CreatesManagerCycleAsync(
                        context,
                        employeeId,
                        managerId))
                {
                    errors.Add(
                        "Không thể chọn người quản lý này vì sẽ tạo chu trình quản lý.");
                }
            }
        }

        if (IsExistingEmployee
            && SelectedEmployee is not null)
        {
            bool isDepartmentHead =
                await context.Departments
                    .AsNoTracking()
                    .AnyAsync(department =>
                        department.ManagerEmployeeId ==
                            employeeId);

            bool hasSubordinates =
                await context.Employees
                    .AsNoTracking()
                    .AnyAsync(employee =>
                        employee.ManagerId ==
                            employeeId);

            if (isDepartmentHead
                && SelectedDepartment?.Id !=
                   SelectedEmployee.DepartmentId)
            {
                errors.Add(
                    "Nhân viên đang là trưởng phòng. Hãy thay trưởng phòng trước khi chuyển phòng.");
            }

            if ((isDepartmentHead
                 || hasSubordinates)
                && SelectedEmploymentStatus?.Code ==
                   "RESIGNED")
            {
                errors.Add(
                    "Hãy thay trưởng phòng hoặc người quản lý trực tiếp trước khi cho nhân viên nghỉ việc.");
            }

            if (isDepartmentHead
                || hasSubordinates)
            {
                bool selectedPositionIsManagement =
                    SelectedPosition?.Id is long selectedPositionId
                    && await context.Jobpositions
                        .AsNoTracking()
                        .AnyAsync(position =>
                            position.PositionId ==
                                selectedPositionId
                            && position.IsManagement);

                if (!selectedPositionIsManagement)
                {
                    errors.Add(
                        "Nhân viên đang quản lý người khác nên phải giữ chức vụ quản lý.");
                }
            }
        }

        if (errors.Count == 0)
        {
            return true;
        }

        ErrorMessage =
            string.Join(
                Environment.NewLine,
                errors.Select(error =>
                    "• " + error));

        return false;
    }

    private static async Task<bool>
        CreatesManagerCycleAsync(
            QuanLyNhanSuContext context,
            long employeeId,
            long selectedManagerId)
    {
        Dictionary<long, long?> managerMap =
            await context.Employees
                .AsNoTracking()
                .Select(employee => new
                {
                    employee.EmployeeId,
                    employee.ManagerId
                })
                .ToDictionaryAsync(
                    employee =>
                        employee.EmployeeId,
                    employee =>
                        employee.ManagerId);

        long? current =
            selectedManagerId;

        HashSet<long> visited = [];

        while (current.HasValue)
        {
            if (current.Value ==
                employeeId)
            {
                return true;
            }

            if (!visited.Add(
                    current.Value))
            {
                break;
            }

            current =
                managerMap.TryGetValue(
                    current.Value,
                    out long? managerId)
                    ? managerId
                    : null;
        }

        return false;
    }

    private static AvatarSaveResult
        SaveAvatarFile(
            string sourcePath,
            string employeeCode)
    {
        if (!File.Exists(
                sourcePath))
        {
            throw new FileNotFoundException(
                "Không tìm thấy tệp ảnh đã chọn.",
                sourcePath);
        }

        string extension =
            Path.GetExtension(
                sourcePath)
            .ToLowerInvariant();

        if (!AllowedAvatarExtensions.Contains(
                extension))
        {
            throw new InvalidOperationException(
                "Ảnh đại diện chỉ hỗ trợ JPG, JPEG hoặc PNG.");
        }

        string safeEmployeeCode =
            Regex.Replace(
                    employeeCode
                        .Trim()
                        .ToLowerInvariant(),
                    @"[^a-z0-9_-]+",
                    "_")
                .Trim('_');

        if (string.IsNullOrWhiteSpace(
                safeEmployeeCode))
        {
            safeEmployeeCode =
                "employee";
        }

        string relativePath =
            $"avatars/{safeEmployeeCode}/"
            + $"{Guid.NewGuid():N}{extension}";

        string absolutePath =
            ResolveAvatarAbsolutePath(
                relativePath);

        string directory =
            Path.GetDirectoryName(
                absolutePath)
            ?? throw new InvalidOperationException(
                "Không xác định được thư mục lưu ảnh.");

        Directory.CreateDirectory(
            directory);

        File.Copy(
            sourcePath,
            absolutePath,
            overwrite: false);

        return new AvatarSaveResult(
            relativePath,
            absolutePath);
    }

    private static ImageSource?
        LoadImageSource(
            string? path)
    {
        if (string.IsNullOrWhiteSpace(
                path))
        {
            return null;
        }

        try
        {
            string absolutePath =
                Path.IsPathRooted(path)
                    ? path
                    : ResolveAvatarAbsolutePath(
                        path);

            if (!File.Exists(
                    absolutePath))
            {
                return null;
            }

            var bitmap =
                new BitmapImage();

            bitmap.BeginInit();

            bitmap.CacheOption =
                BitmapCacheOption.OnLoad;

            bitmap.UriSource =
                new Uri(
                    absolutePath,
                    UriKind.Absolute);

            bitmap.EndInit();
            bitmap.Freeze();

            return bitmap;
        }
        catch
        {
            return null;
        }
    }

    private static string
        ResolveAvatarAbsolutePath(
            string relativePath)
    {
        string normalized =
            relativePath.Replace(
                '/',
                Path.DirectorySeparatorChar);

        return Path.GetFullPath(
            Path.Combine(
                AppContext.BaseDirectory,
                normalized));
    }

    private static void TryDeleteFile(
        string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // Không che mất lỗi database chỉ vì không xóa được ảnh tạm.
        }
    }

    private static string?
        NullIfWhiteSpace(
            string? value)
    {
        return string.IsNullOrWhiteSpace(
                value)
            ? null
            : value.Trim();
    }

    private static string
        GetReadableExceptionMessage(
            Exception exception)
    {
        return exception
            .GetBaseException()
            .Message;
    }

    private static
        (string Text,
         Brush Foreground,
         Brush Background)
        GetStatusAppearance(
            string status)
    {
        return status switch
        {
            "PROBATION" =>
                (
                    "Thử việc",
                    CreateBrush("#B54708"),
                    CreateBrush("#FEF0C7")
                ),

            "WORKING" =>
                (
                    "Đang làm việc",
                    CreateBrush("#027A48"),
                    CreateBrush("#D1FADF")
                ),

            "ON_LEAVE" =>
                (
                    "Đang nghỉ",
                    CreateBrush("#175CD3"),
                    CreateBrush("#D1E9FF")
                ),

            "RESIGNED" =>
                (
                    "Đã nghỉ việc",
                    CreateBrush("#B42318"),
                    CreateBrush("#FEE4E2")
                ),

            _ =>
                (
                    status,
                    CreateBrush("#475467"),
                    CreateBrush("#F2F4F7")
                )
        };
    }

    private static Brush CreateBrush(
        string color)
    {
        return new BrushConverter()
                   .ConvertFromString(
                       color) as Brush
               ?? Brushes.SteelBlue;
    }

    private void ClearMessages()
    {
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;
    }

    private void NotifyFormStateChanged()
    {
        OnPropertyChanged(
            nameof(IsExistingEmployee));

        OnPropertyChanged(
            nameof(CanChooseManager));

        OnPropertyChanged(
            nameof(FormTitle));

        OnPropertyChanged(
            nameof(FormDescription));

        OnPropertyChanged(
            nameof(SaveButtonText));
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

public sealed class EmployeeRow
{
    public long EmployeeId { get; init; }

    public string EmployeeCode { get; init; }
        = string.Empty;

    public string FullName { get; init; }
        = string.Empty;

    public string Gender { get; init; }
        = string.Empty;

    public DateOnly DateOfBirth { get; init; }

    public string Phone { get; init; }
        = string.Empty;

    public string Email { get; init; }
        = string.Empty;

    public string CitizenId { get; init; }
        = string.Empty;

    public string Address { get; init; }
        = string.Empty;

    public string AvatarPath { get; init; }
        = string.Empty;

    public DateOnly HireDate { get; init; }

    public DateOnly? TerminationDate { get; init; }

    public string EmploymentStatus { get; init; }
        = string.Empty;

    public long DepartmentId { get; init; }

    public string DepartmentName { get; init; }
        = string.Empty;

    public long PositionId { get; init; }

    public string PositionName { get; init; }
        = string.Empty;

    public long? ManagerId { get; init; }

    public string ManagerName { get; init; }
        = string.Empty;

    public string TaxCode { get; init; }
        = string.Empty;

    public string SocialInsuranceNumber { get; init; }
        = string.Empty;

    public string BankAccountNumber { get; init; }
        = string.Empty;

    public string BankName { get; init; }
        = string.Empty;

    public string WorkLocation { get; init; }
        = string.Empty;

    public string StatusText { get; init; }
        = string.Empty;

    public Brush StatusForeground { get; init; }
        = Brushes.SteelBlue;

    public Brush StatusBackground { get; init; }
        = Brushes.Transparent;
}

public sealed record LookupOption(
    long? Id,
    string DisplayName,
    bool IsActive);

public sealed record StatusOption(
    string DisplayName,
    string? Code);

public sealed record AvatarSaveResult(
    string RelativePath,
    string AbsolutePath);