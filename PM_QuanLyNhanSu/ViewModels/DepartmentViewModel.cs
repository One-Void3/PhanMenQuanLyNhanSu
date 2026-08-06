using Microsoft.EntityFrameworkCore;
using PM_QuanLyNhanSu.Commands;
using PM_QuanLyNhanSu.Models;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Net.Mail;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Input;

namespace PM_QuanLyNhanSu.ViewModels;

public sealed class DepartmentViewModel : INotifyPropertyChanged
{
    private static readonly Regex DepartmentCodeRegex =
        new(@"^[A-Z]{2,8} - [0-9]{6}$",
            RegexOptions.Compiled);

    private readonly string _roleCode;

    private DepartmentRow? _selectedDepartment;
    private DepartmentStatusFilter? _selectedStatusFilter;
    private ManagerOption? _selectedManager;

    private long _editingDepartmentId;
    private string _searchText = string.Empty;
    private string _departmentCode = string.Empty;
    private string _departmentName = string.Empty;
    private string _departmentEmail = string.Empty;
    private string _description = string.Empty;
    private bool _isActive = true;
    private bool _isBusy;
    private string _errorMessage = string.Empty;
    private string _successMessage = string.Empty;

    public DepartmentViewModel()
    {
        _roleCode = App.CurrentUser.RoleCode
            .Trim()
            .ToUpperInvariant();

        StatusFilters =
        [
            new DepartmentStatusFilter("Tất cả trạng thái", null),
            new DepartmentStatusFilter("Đang hoạt động", true),
            new DepartmentStatusFilter("Ngừng hoạt động", false)
        ];

        _selectedStatusFilter = StatusFilters[0];

        SearchCommand =
            new RelayCommand(
                async _ => await LoadDepartmentsAsync());

        ClearSearchCommand =
            new RelayCommand(
                async _ => await ClearSearchAsync());

        NewCommand =
            new RelayCommand(
                _ => StartNew());

        SaveCommand =
            new RelayCommand(
                async _ => await SaveAsync());

        CancelCommand =
            new RelayCommand(
                _ => CancelEdit());

        ToggleActiveCommand =
            new RelayCommand(
                async _ => await ToggleActiveAsync());
    }

    public ObservableCollection<DepartmentRow> Departments { get; } = [];

    public ObservableCollection<ManagerOption> ManagerCandidates { get; } = [];

    public IReadOnlyList<DepartmentStatusFilter> StatusFilters { get; }

    public ICommand SearchCommand { get; }

    public ICommand ClearSearchCommand { get; }

    public ICommand NewCommand { get; }

    public ICommand SaveCommand { get; }

    public ICommand CancelCommand { get; }

    public ICommand ToggleActiveCommand { get; }

    public bool CanView =>
        _roleCode is "ADMIN" or "HR" or "MANAGER";

    public bool CanEdit =>
        _roleCode is "ADMIN" or "HR";

    public bool ShowReadOnlyNotice =>
        CanView && !CanEdit;

    public string PermissionText =>
        _roleCode switch
        {
            "ADMIN" => "Quyền hiện tại: Toàn quyền phòng ban.",
            "HR" => "Quyền hiện tại: Thêm, sửa và xem phòng ban.",
            "MANAGER" => "Quyền hiện tại: Chỉ xem phòng ban.",
            _ => "Bạn không có quyền truy cập phân hệ phòng ban."
        };

    public string SearchText
    {
        get => _searchText;
        set => SetProperty(ref _searchText, value);
    }

    public DepartmentStatusFilter? SelectedStatusFilter
    {
        get => _selectedStatusFilter;
        set => SetProperty(ref _selectedStatusFilter, value);
    }

    public DepartmentRow? SelectedDepartment
    {
        get => _selectedDepartment;
        set
        {
            if (!SetProperty(ref _selectedDepartment, value))
            {
                return;
            }

            if (value is not null)
            {
                ApplySelectedDepartment(value);
                _ = LoadManagerCandidatesSafelyAsync(value.DepartmentId);
            }
        }
    }

    public ManagerOption? SelectedManager
    {
        get => _selectedManager;
        set => SetProperty(ref _selectedManager, value);
    }

    public string DepartmentCode
    {
        get => _departmentCode;
        set => SetProperty(ref _departmentCode, value);
    }

    public string DepartmentName
    {
        get => _departmentName;
        set => SetProperty(ref _departmentName, value);
    }

    public string DepartmentEmail
    {
        get => _departmentEmail;
        set => SetProperty(ref _departmentEmail, value);
    }

    public string Description
    {
        get => _description;
        set => SetProperty(ref _description, value);
    }

    public bool IsActive
    {
        get => _isActive;
        set
        {
            if (SetProperty(ref _isActive, value))
            {
                OnPropertyChanged(nameof(ToggleActiveButtonText));
            }
        }
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                OnPropertyChanged(nameof(LoadingText));
            }
        }
    }

    public bool IsExistingDepartment =>
        _editingDepartmentId > 0;

    public bool CanChooseManager =>
        CanEdit && IsExistingDepartment && !IsBusy;

    public string FormTitle =>
        IsExistingDepartment
            ? "Cập nhật phòng ban"
            : "Thêm phòng ban";

    public string FormDescription =>
        IsExistingDepartment
            ? "Cập nhật thông tin và chọn trưởng phòng phù hợp."
            : "Tạo phòng ban mới. Mã có thể để trống để database tự sinh.";

    public string SaveButtonText =>
        IsExistingDepartment
            ? "Lưu thay đổi"
            : "Thêm phòng ban";

    public string ToggleActiveButtonText =>
        IsActive
            ? "Ngừng hoạt động"
            : "Kích hoạt lại";

    public string ManagerHint =>
        IsExistingDepartment
            ? "Chỉ hiển thị nhân viên thuộc phòng ban, chưa nghỉ việc và có chức vụ quản lý."
            : "Hãy lưu phòng ban, phân nhân viên vào phòng ban, sau đó mới chọn trưởng phòng.";

    public string DepartmentCountText =>
        $"{Departments.Count:N0} phòng ban";

    public string LoadingText =>
        IsBusy
            ? "Đang xử lý dữ liệu..."
            : $"Đang hiển thị {Departments.Count:N0} phòng ban.";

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
                "Tài khoản hiện tại không có quyền truy cập quản lý phòng ban.";
            return;
        }

        await LoadDepartmentsAsync();
    }

    private async Task LoadDepartmentsAsync(
        long? selectDepartmentId = null)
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

            IQueryable<Department> query =
                context.Departments.AsNoTracking();

            string keyword = SearchText.Trim();

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                string pattern = $"%{keyword}%";

                query = query.Where(department =>
                    EF.Functions.ILike(
                        department.DepartmentCode,
                        pattern)
                    || EF.Functions.ILike(
                        department.DepartmentName,
                        pattern)
                    || (
                        department.DepartmentEmail != null
                        && EF.Functions.ILike(
                            department.DepartmentEmail,
                            pattern)
                    )
                    || (
                        department.ManagerEmployee != null
                        && EF.Functions.ILike(
                            department.ManagerEmployee.FullName,
                            pattern)
                    ));
            }

            if (SelectedStatusFilter?.IsActive is bool active)
            {
                query = query.Where(department =>
                    department.IsActive == active);
            }

            List<DepartmentRow> rows = await query
                .OrderByDescending(department =>
                    department.IsActive)
                .ThenBy(department =>
                    department.DepartmentName)
                .Select(department => new DepartmentRow
                {
                    DepartmentId =
                        department.DepartmentId,

                    DepartmentCode =
                        department.DepartmentCode,

                    DepartmentName =
                        department.DepartmentName,

                    DepartmentEmail =
                        department.DepartmentEmail ?? string.Empty,

                    Description =
                        department.Description ?? string.Empty,

                    ManagerEmployeeId =
                        department.ManagerEmployeeId,

                    ManagerName =
                        department.ManagerEmployee == null
                            ? "Chưa có"
                            : department.ManagerEmployee.FullName,

                    EmployeeCount =
                        department.Employees.Count(employee =>
                            employee.EmploymentStatus != "RESIGNED"),

                    IsActive =
                        department.IsActive
                })
                .ToListAsync();

            Departments.Clear();

            foreach (DepartmentRow row in rows)
            {
                Departments.Add(row);
            }

            OnPropertyChanged(nameof(DepartmentCountText));
            OnPropertyChanged(nameof(LoadingText));

            if (selectDepartmentId.HasValue)
            {
                SelectedDepartment =
                    Departments.FirstOrDefault(department =>
                        department.DepartmentId ==
                        selectDepartmentId.Value);
            }
            else if (SelectedDepartment is not null)
            {
                SelectedDepartment =
                    Departments.FirstOrDefault(department =>
                        department.DepartmentId ==
                        SelectedDepartment.DepartmentId);
            }
        }
        catch (Exception exception)
        {
            ErrorMessage =
                "Không thể tải danh sách phòng ban.\n"
                + GetReadableExceptionMessage(exception);
        }
        finally
        {
            IsBusy = false;
            OnPropertyChanged(nameof(CanChooseManager));
        }
    }

    private async Task ClearSearchAsync()
    {
        SearchText = string.Empty;
        SelectedStatusFilter = StatusFilters[0];

        await LoadDepartmentsAsync();
    }

    private void StartNew()
    {
        if (!CanEdit)
        {
            return;
        }

        SelectedDepartment = null;
        _editingDepartmentId = 0;

        DepartmentCode = string.Empty;
        DepartmentName = string.Empty;
        DepartmentEmail = string.Empty;
        Description = string.Empty;
        IsActive = true;

        ManagerCandidates.Clear();
        ManagerCandidates.Add(
            new ManagerOption(
                null,
                "Không chọn trưởng phòng"));

        SelectedManager = ManagerCandidates[0];

        ClearMessages();
        NotifyFormStateChanged();
    }

    private void CancelEdit()
    {
        if (SelectedDepartment is null)
        {
            StartNew();
            return;
        }

        ApplySelectedDepartment(SelectedDepartment);
        _ = LoadManagerCandidatesSafelyAsync(
            SelectedDepartment.DepartmentId);

        ClearMessages();
    }

    private void ApplySelectedDepartment(
        DepartmentRow department)
    {
        _editingDepartmentId =
            department.DepartmentId;

        DepartmentCode =
            department.DepartmentCode;

        DepartmentName =
            department.DepartmentName;

        DepartmentEmail =
            department.DepartmentEmail;

        Description =
            department.Description;

        IsActive =
            department.IsActive;

        ClearMessages();
        NotifyFormStateChanged();
    }

    private async Task LoadManagerCandidatesSafelyAsync(
        long departmentId)
    {
        try
        {
            await LoadManagerCandidatesAsync(departmentId);
        }
        catch (Exception exception)
        {
            ErrorMessage =
                "Không thể tải danh sách trưởng phòng.\n"
                + GetReadableExceptionMessage(exception);
        }
    }

    private async Task LoadManagerCandidatesAsync(
        long departmentId)
    {
        long? selectedManagerId =
            SelectedDepartment?.ManagerEmployeeId;

        await using QuanLyNhanSuContext context =
            App.CreateDbContext();

        IQueryable<long> assignedManagerIds =
            context.Departments
                .AsNoTracking()
                .Where(department =>
                    department.DepartmentId != departmentId
                    && department.ManagerEmployeeId.HasValue)
                .Select(department =>
                    department.ManagerEmployeeId!.Value);

        List<ManagerOption> candidates =
            await context.Employees
                .AsNoTracking()
                .Where(employee =>
                    employee.DepartmentId == departmentId
                    && employee.EmploymentStatus != "RESIGNED"
                    && employee.Position.IsManagement
                    && !assignedManagerIds.Contains(
                        employee.EmployeeId))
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
                        + ")"))
                .ToListAsync();

        ManagerCandidates.Clear();

        ManagerCandidates.Add(
            new ManagerOption(
                null,
                "Không chọn trưởng phòng"));

        foreach (ManagerOption candidate in candidates)
        {
            ManagerCandidates.Add(candidate);
        }

        SelectedManager =
            ManagerCandidates.FirstOrDefault(manager =>
                manager.EmployeeId == selectedManagerId)
            ?? ManagerCandidates[0];

        OnPropertyChanged(nameof(CanChooseManager));
        OnPropertyChanged(nameof(ManagerHint));
    }

    private async Task SaveAsync()
    {
        if (!CanEdit || IsBusy)
        {
            return;
        }

        IsBusy = true;
        ClearMessages();

        try
        {
            await using QuanLyNhanSuContext context =
                App.CreateDbContext();

            if (!await ValidateAsync(context))
            {
                return;
            }

            Department department;

            if (IsExistingDepartment)
            {
                department = await context.Departments
                    .SingleOrDefaultAsync(item =>
                        item.DepartmentId ==
                        _editingDepartmentId)
                    ?? throw new InvalidOperationException(
                        "Phòng ban cần cập nhật không còn tồn tại.");

                department.DepartmentCode =
                    NormalizeCode(DepartmentCode);

                department.DepartmentName =
                    DepartmentName.Trim();

                department.DepartmentEmail =
                    NullIfWhiteSpace(
                        DepartmentEmail)?.ToLowerInvariant()!;

                department.Description =
                    NullIfWhiteSpace(Description)!;

                department.ManagerEmployeeId =
                    SelectedManager?.EmployeeId;

                department.IsActive =
                    IsActive;
            }
            else
            {
                department = new Department
                {
                    /*
                     * Chuỗi rỗng được trigger PostgreSQL nhận diện
                     * và tự sinh department_code.
                     */
                    DepartmentCode =
                        NormalizeCode(DepartmentCode),

                    DepartmentName =
                        DepartmentName.Trim(),

                    DepartmentEmail =
                        NullIfWhiteSpace(
                            DepartmentEmail)?.ToLowerInvariant()!,

                    Description =
                        NullIfWhiteSpace(Description)!,

                    ManagerEmployeeId =
                        null,

                    IsActive =
                        IsActive
                };

                context.Departments.Add(department);
            }

            await context.SaveChangesAsync();

            /*
             * Trigger có thể sinh hoặc chuẩn hóa department_code,
             * department_name và department_email.
             */
            await context.Entry(department)
                .ReloadAsync();

            long savedDepartmentId =
                department.DepartmentId;

            string successMessage =
                IsExistingDepartment
                    ? "Cập nhật phòng ban thành công."
                    : "Thêm phòng ban thành công. "
                      + "Hãy phân nhân viên vào phòng ban trước khi chọn trưởng phòng.";

            /*
             * Cho phép hàm tải danh sách chạy lại sau thao tác lưu.
             */
            IsBusy = false;

            await LoadDepartmentsAsync(
                savedDepartmentId);

            SuccessMessage = successMessage;
        }
        catch (Exception exception)
        {
            ErrorMessage =
                "Không thể lưu phòng ban.\n"
                + GetReadableExceptionMessage(exception);
        }
        finally
        {
            IsBusy = false;
            NotifyFormStateChanged();
        }
    }

    private async Task<bool> ValidateAsync(
        QuanLyNhanSuContext context)
    {
        List<string> errors = [];

        string name = DepartmentName.Trim();
        string code = NormalizeCode(DepartmentCode);
        string? email =
            NullIfWhiteSpace(
                DepartmentEmail)?.ToLowerInvariant();

        if (string.IsNullOrWhiteSpace(name))
        {
            errors.Add(
                "Tên phòng ban không được để trống.");
        }
        else if (name.Length > 100)
        {
            errors.Add(
                "Tên phòng ban không được vượt quá 100 ký tự.");
        }

        if (!string.IsNullOrWhiteSpace(code)
            && !DepartmentCodeRegex.IsMatch(code))
        {
            errors.Add(
                "Mã phòng ban phải có dạng PREFIX - 000001; "
                + "PREFIX gồm 2 đến 8 chữ cái in hoa.");
        }

        if (code.Length > 20)
        {
            errors.Add(
                "Mã phòng ban không được vượt quá 20 ký tự.");
        }

        if (email is not null)
        {
            if (email.Length > 150)
            {
                errors.Add(
                    "Email phòng ban không được vượt quá 150 ký tự.");
            }
            else if (!MailAddress.TryCreate(
                         email,
                         out _))
            {
                errors.Add(
                    "Email phòng ban không đúng định dạng.");
            }
        }

        long departmentId =
            _editingDepartmentId;

        if (!string.IsNullOrWhiteSpace(name))
        {
            bool duplicatedName =
                await context.Departments
                    .AsNoTracking()
                    .AnyAsync(department =>
                        department.DepartmentId != departmentId
                        && EF.Functions.ILike(
                            department.DepartmentName,
                            name));

            if (duplicatedName)
            {
                errors.Add(
                    "Tên phòng ban đã tồn tại.");
            }
        }

        if (!string.IsNullOrWhiteSpace(code))
        {
            bool duplicatedCode =
                await context.Departments
                    .AsNoTracking()
                    .AnyAsync(department =>
                        department.DepartmentId != departmentId
                        && department.DepartmentCode == code);

            if (duplicatedCode)
            {
                errors.Add(
                    "Mã phòng ban đã tồn tại.");
            }
        }

        if (email is not null)
        {
            bool duplicatedEmail =
                await context.Departments
                    .AsNoTracking()
                    .AnyAsync(department =>
                        department.DepartmentId != departmentId
                        && department.DepartmentEmail != null
                        && EF.Functions.ILike(
                            department.DepartmentEmail,
                            email));

            if (duplicatedEmail)
            {
                errors.Add(
                    "Email phòng ban đã được sử dụng.");
            }
        }

        if (SelectedManager?.EmployeeId is long managerId)
        {
            if (!IsExistingDepartment)
            {
                errors.Add(
                    "Phải lưu phòng ban trước khi chọn trưởng phòng.");
            }
            else
            {
                bool validManager =
                    await context.Employees
                        .AsNoTracking()
                        .AnyAsync(employee =>
                            employee.EmployeeId == managerId
                            && employee.DepartmentId == departmentId
                            && employee.EmploymentStatus != "RESIGNED"
                            && employee.Position.IsManagement);

                if (!validManager)
                {
                    errors.Add(
                        "Trưởng phòng phải thuộc chính phòng ban, "
                        + "chưa nghỉ việc và có chức vụ quản lý.");
                }

                bool managesAnotherDepartment =
                    await context.Departments
                        .AsNoTracking()
                        .AnyAsync(department =>
                            department.DepartmentId != departmentId
                            && department.ManagerEmployeeId == managerId);

                if (managesAnotherDepartment)
                {
                    errors.Add(
                        "Nhân viên này đã là trưởng phòng của phòng ban khác.");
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
                errors.Select(error => "• " + error));

        return false;
    }

    private async Task ToggleActiveAsync()
    {
        if (!CanEdit
            || !IsExistingDepartment
            || IsBusy)
        {
            return;
        }

        string action =
            IsActive
                ? "ngừng hoạt động"
                : "kích hoạt lại";

        MessageBoxResult confirmation =
            MessageBox.Show(
                $"Bạn có chắc muốn {action} phòng ban "
                + $"\"{DepartmentName}\" không?",
                "Xác nhận trạng thái phòng ban",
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

            Department department =
                await context.Departments
                    .SingleOrDefaultAsync(item =>
                        item.DepartmentId ==
                        _editingDepartmentId)
                ?? throw new InvalidOperationException(
                    "Phòng ban không còn tồn tại.");

            department.IsActive =
                !department.IsActive;

            await context.SaveChangesAsync();

            string successMessage =
                department.IsActive
                    ? "Đã kích hoạt lại phòng ban."
                    : "Đã ngừng hoạt động phòng ban.";

            IsBusy = false;

            await LoadDepartmentsAsync(
                department.DepartmentId);

            SuccessMessage = successMessage;
        }
        catch (Exception exception)
        {
            ErrorMessage =
                "Không thể thay đổi trạng thái phòng ban.\n"
                + GetReadableExceptionMessage(exception);
        }
        finally
        {
            IsBusy = false;
            NotifyFormStateChanged();
        }
    }

    private void NotifyFormStateChanged()
    {
        OnPropertyChanged(nameof(IsExistingDepartment));
        OnPropertyChanged(nameof(CanChooseManager));
        OnPropertyChanged(nameof(FormTitle));
        OnPropertyChanged(nameof(FormDescription));
        OnPropertyChanged(nameof(SaveButtonText));
        OnPropertyChanged(nameof(ToggleActiveButtonText));
        OnPropertyChanged(nameof(ManagerHint));
    }

    private void ClearMessages()
    {
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;
    }

    private static string NormalizeCode(
        string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        return Regex.Replace(
                value.Trim(),
                @"\s*-\s*",
                " - ")
            .ToUpperInvariant();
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
        return exception.GetBaseException().Message;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private bool SetProperty<T>(
        ref T field,
        T value,
        [CallerMemberName] string? propertyName = null)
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
        [CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(
            this,
            new PropertyChangedEventArgs(
                propertyName));
    }
}

public sealed class DepartmentRow
{
    public long DepartmentId { get; init; }

    public string DepartmentCode { get; init; }
        = string.Empty;

    public string DepartmentName { get; init; }
        = string.Empty;

    public string DepartmentEmail { get; init; }
        = string.Empty;

    public string Description { get; init; }
        = string.Empty;

    public long? ManagerEmployeeId { get; init; }

    public string ManagerName { get; init; }
        = string.Empty;

    public int EmployeeCount { get; init; }

    public bool IsActive { get; init; }
}

public sealed record DepartmentStatusFilter(
    string DisplayName,
    bool? IsActive);

