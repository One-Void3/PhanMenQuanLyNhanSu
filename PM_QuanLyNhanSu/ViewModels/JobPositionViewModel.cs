using Microsoft.EntityFrameworkCore;
using PM_QuanLyNhanSu.Commands;
using PM_QuanLyNhanSu.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace PM_QuanLyNhanSu.ViewModels;

public sealed class JobPositionViewModel : INotifyPropertyChanged
{
    private static readonly Regex PositionCodeRegex =
        new(@"^[A-Z0-9_-]{2,20}$",
            RegexOptions.Compiled);

    private readonly string _roleCode;

    private JobPositionRowItem? _selectedPosition;
    private JobPositionStatusFilter? _selectedStatusFilter;
    private JobPositionTypeFilter? _selectedTypeFilter;

    private long _editingPositionId;
    private string _searchText = string.Empty;
    private string _positionCode = string.Empty;
    private string _positionName = string.Empty;
    private string _description = string.Empty;
    private bool _isManagement;
    private bool _isActive = true;
    private bool _isBusy;

    private int _totalPositions;
    private int _activePositions;
    private int _managementPositions;
    private int _assignedEmployees;

    private string _errorMessage = string.Empty;
    private string _successMessage = string.Empty;

    public JobPositionViewModel()
    {
        _roleCode = App.CurrentUser.RoleCode
            .Trim()
            .ToUpperInvariant();

        StatusFilters =
        [
            new JobPositionStatusFilter(
                "Tất cả trạng thái",
                null),

            new JobPositionStatusFilter(
                "Đang sử dụng",
                true),

            new JobPositionStatusFilter(
                "Ngừng sử dụng",
                false)
        ];

        TypeFilters =
        [
            new JobPositionTypeFilter(
                "Tất cả loại chức vụ",
                null),

            new JobPositionTypeFilter(
                "Chức vụ quản lý",
                true),

            new JobPositionTypeFilter(
                "Chức vụ nghiệp vụ",
                false)
        ];

        _selectedStatusFilter =
            StatusFilters[0];

        _selectedTypeFilter =
            TypeFilters[0];

        SearchCommand =
            new RelayCommand(
                async _ => await LoadPositionsAsync());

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
                async _ => await CancelEditAsync());

        ToggleActiveCommand =
            new RelayCommand(
                async _ => await ToggleActiveAsync());
    }

    public ObservableCollection<JobPositionRowItem> Positions { get; } = [];

    public ObservableCollection<JobPositionEmployeeItem> AssignedEmployees { get; } = [];

    public IReadOnlyList<JobPositionStatusFilter> StatusFilters { get; }

    public IReadOnlyList<JobPositionTypeFilter> TypeFilters { get; }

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
            "ADMIN" =>
                "Quyền hiện tại: Toàn quyền quản lý chức vụ.",

            "HR" =>
                "Quyền hiện tại: Thêm, sửa, xem và ngừng sử dụng chức vụ.",

            "MANAGER" =>
                "Quyền hiện tại: Chỉ xem danh mục chức vụ.",

            _ =>
                "Tài khoản không có quyền truy cập phân hệ chức vụ."
        };

    public string SearchText
    {
        get => _searchText;
        set => SetProperty(
            ref _searchText,
            value);
    }

    public JobPositionStatusFilter? SelectedStatusFilter
    {
        get => _selectedStatusFilter;
        set => SetProperty(
            ref _selectedStatusFilter,
            value);
    }

    public JobPositionTypeFilter? SelectedTypeFilter
    {
        get => _selectedTypeFilter;
        set => SetProperty(
            ref _selectedTypeFilter,
            value);
    }

    public JobPositionRowItem? SelectedPosition
    {
        get => _selectedPosition;
        set
        {
            if (!SetProperty(
                    ref _selectedPosition,
                    value))
            {
                return;
            }

            if (value is not null)
            {
                ApplySelectedPosition(
                    value);

                _ = LoadAssignedEmployeesSafelyAsync(
                    value.PositionId);
            }
            else
            {
                AssignedEmployees.Clear();

                OnPropertyChanged(
                    nameof(AssignedEmployeeCountText));

                OnPropertyChanged(
                    nameof(AssignedEmployeesEmptyText));
            }
        }
    }

    public string PositionCode
    {
        get => _positionCode;
        set => SetProperty(
            ref _positionCode,
            value);
    }

    public string PositionName
    {
        get => _positionName;
        set => SetProperty(
            ref _positionName,
            value);
    }

    public string Description
    {
        get => _description;
        set => SetProperty(
            ref _description,
            value);
    }

    public bool IsManagement
    {
        get => _isManagement;
        set
        {
            if (SetProperty(
                    ref _isManagement,
                    value))
            {
                OnPropertyChanged(
                    nameof(HasImpactWarning));

                OnPropertyChanged(
                    nameof(ImpactWarningText));
            }
        }
    }

    public bool IsActive
    {
        get => _isActive;
        set
        {
            if (SetProperty(
                    ref _isActive,
                    value))
            {
                OnPropertyChanged(
                    nameof(ToggleActiveButtonText));

                OnPropertyChanged(
                    nameof(HasImpactWarning));

                OnPropertyChanged(
                    nameof(ImpactWarningText));
            }
        }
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
            }
        }
    }

    public bool IsExistingPosition =>
        _editingPositionId > 0;

    public string FormTitle =>
        IsExistingPosition
            ? "Cập nhật chức vụ"
            : "Thêm chức vụ";

    public string FormDescription =>
        IsExistingPosition
            ? $"{PositionCode} - {PositionName}"
            : "Tạo một chức vụ mới để sử dụng trong hồ sơ nhân viên và hợp đồng.";

    public string SaveButtonText =>
        IsExistingPosition
            ? "Lưu thay đổi"
            : "Thêm chức vụ";

    public string ToggleActiveButtonText =>
        IsActive
            ? "Ngừng sử dụng"
            : "Kích hoạt lại";

    public bool HasImpactWarning =>
        IsExistingPosition
        && (
            (
                SelectedPosition?.IsManagement == true
                && !IsManagement
            )
            || (
                SelectedPosition?.IsActive == true
                && !IsActive
                && SelectedPosition.ActiveEmployeeCount > 0
            )
        );

    public string ImpactWarningText
    {
        get
        {
            if (SelectedPosition?.IsManagement == true
                && !IsManagement)
            {
                return "Khi lưu, hệ thống sẽ kiểm tra các nhân viên đang giữ chức vụ này. "
                       + "Không thể bỏ dấu chức vụ quản lý nếu họ đang là trưởng phòng "
                       + "hoặc đang quản lý cấp dưới.";
            }

            if (SelectedPosition?.IsActive == true
                && !IsActive
                && SelectedPosition.ActiveEmployeeCount > 0)
            {
                return $"Có {SelectedPosition.ActiveEmployeeCount:N0} nhân viên chưa nghỉ việc "
                       + "đang giữ chức vụ này. Họ vẫn giữ dữ liệu cũ, nhưng chức vụ sẽ không "
                       + "được phép gán mới sau khi ngừng sử dụng.";
            }

            return string.Empty;
        }
    }

    public string TotalPositionsText =>
        _totalPositions.ToString("N0");

    public string ActivePositionsText =>
        _activePositions.ToString("N0");

    public string ManagementPositionsText =>
        _managementPositions.ToString("N0");

    public string AssignedEmployeesText =>
        _assignedEmployees.ToString("N0");

    public string PositionCountText =>
        $"{Positions.Count:N0} chức vụ";

    public string LoadingText =>
        IsBusy
            ? "Đang xử lý dữ liệu..."
            : $"Đang hiển thị {Positions.Count:N0} chức vụ.";

    public string AssignedEmployeeCountText =>
        $"{AssignedEmployees.Count:N0} người hiển thị";

    public string AssignedEmployeesEmptyText =>
        AssignedEmployees.Count == 0
            ? "Chưa có nhân viên nào đang giữ chức vụ này."
            : "Danh sách hiển thị tối đa 8 nhân viên theo họ tên.";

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
                "Tài khoản hiện tại không có quyền truy cập quản lý chức vụ.";

            return;
        }

        await LoadPositionsAsync();
    }

    private async Task LoadPositionsAsync(
        long? selectPositionId = null)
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

            await LoadSummaryAsync(
                context);

            IQueryable<Jobposition> query =
                context.Jobpositions
                    .AsNoTracking();

            string keyword =
                SearchText.Trim();

            if (!string.IsNullOrWhiteSpace(
                    keyword))
            {
                string pattern =
                    $"%{keyword}%";

                query = query.Where(position =>
                    EF.Functions.ILike(
                        position.PositionCode,
                        pattern)
                    || EF.Functions.ILike(
                        position.PositionName,
                        pattern)
                    || (
                        position.Description != null
                        && EF.Functions.ILike(
                            position.Description,
                            pattern)
                    ));
            }

            if (SelectedStatusFilter?.IsActive
                is bool active)
            {
                query = query.Where(position =>
                    position.IsActive ==
                    active);
            }

            if (SelectedTypeFilter?.IsManagement
                is bool isManagement)
            {
                query = query.Where(position =>
                    position.IsManagement ==
                    isManagement);
            }

            List<JobPositionRowItem> rows =
                await query
                    .OrderByDescending(position =>
                        position.IsActive)
                    .ThenByDescending(position =>
                        position.IsManagement)
                    .ThenBy(position =>
                        position.PositionName)
                    .Select(position =>
                        new JobPositionRowItem
                        {
                            PositionId =
                                position.PositionId,

                            PositionCode =
                                position.PositionCode,

                            PositionName =
                                position.PositionName,

                            Description =
                                position.Description
                                ?? string.Empty,

                            IsManagement =
                                position.IsManagement,

                            IsActive =
                                position.IsActive,

                            ActiveEmployeeCount =
                                position.Employees.Count(employee =>
                                    employee.EmploymentStatus !=
                                    "RESIGNED"),

                            TotalEmployeeCount =
                                position.Employees.Count(),

                            CreatedAt =
                                position.CreatedAt,

                            UpdatedAt =
                                position.UpdatedAt
                        })
                    .ToListAsync();

            Positions.Clear();

            foreach (JobPositionRowItem row
                     in rows)
            {
                Positions.Add(
                    row);
            }

            NotifyCountProperties();

            if (selectPositionId.HasValue)
            {
                SelectedPosition =
                    Positions.FirstOrDefault(position =>
                        position.PositionId ==
                        selectPositionId.Value);
            }
            else if (SelectedPosition is not null)
            {
                SelectedPosition =
                    Positions.FirstOrDefault(position =>
                        position.PositionId ==
                        SelectedPosition.PositionId);
            }
            else
            {
                SelectedPosition =
                    Positions.FirstOrDefault();
            }
        }
        catch (Exception exception)
        {
            ErrorMessage =
                "Không thể tải danh sách chức vụ.\n"
                + GetReadableExceptionMessage(
                    exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task LoadSummaryAsync(
        QuanLyNhanSuContext context)
    {
        _totalPositions =
            await context.Jobpositions
                .AsNoTracking()
                .CountAsync();

        _activePositions =
            await context.Jobpositions
                .AsNoTracking()
                .CountAsync(position =>
                    position.IsActive);

        _managementPositions =
            await context.Jobpositions
                .AsNoTracking()
                .CountAsync(position =>
                    position.IsManagement);

        _assignedEmployees =
            await context.Employees
                .AsNoTracking()
                .CountAsync(employee =>
                    employee.EmploymentStatus !=
                    "RESIGNED");

        OnPropertyChanged(
            nameof(TotalPositionsText));

        OnPropertyChanged(
            nameof(ActivePositionsText));

        OnPropertyChanged(
            nameof(ManagementPositionsText));

        OnPropertyChanged(
            nameof(AssignedEmployeesText));
    }

    private async Task ClearSearchAsync()
    {
        SearchText =
            string.Empty;

        SelectedStatusFilter =
            StatusFilters[0];

        SelectedTypeFilter =
            TypeFilters[0];

        await LoadPositionsAsync();
    }

    private void StartNew()
    {
        if (!CanEdit)
        {
            return;
        }

        SelectedPosition =
            null;

        _editingPositionId =
            0;

        PositionCode =
            string.Empty;

        PositionName =
            string.Empty;

        Description =
            string.Empty;

        IsManagement =
            false;

        IsActive =
            true;

        AssignedEmployees.Clear();

        ClearMessages();
        NotifyFormStateChanged();
    }

    private async Task CancelEditAsync()
    {
        ClearMessages();

        if (SelectedPosition is null)
        {
            StartNew();
            return;
        }

        ApplySelectedPosition(
            SelectedPosition);

        await LoadAssignedEmployeesSafelyAsync(
            SelectedPosition.PositionId);
    }

    private void ApplySelectedPosition(
        JobPositionRowItem position)
    {
        _editingPositionId =
            position.PositionId;

        PositionCode =
            position.PositionCode;

        PositionName =
            position.PositionName;

        Description =
            position.Description;

        IsManagement =
            position.IsManagement;

        IsActive =
            position.IsActive;

        ClearMessages();
        NotifyFormStateChanged();
    }

    private async Task LoadAssignedEmployeesSafelyAsync(
        long positionId)
    {
        try
        {
            await LoadAssignedEmployeesAsync(
                positionId);
        }
        catch (Exception exception)
        {
            ErrorMessage =
                "Không thể tải nhân viên đang giữ chức vụ.\n"
                + GetReadableExceptionMessage(
                    exception);
        }
    }

    private async Task LoadAssignedEmployeesAsync(
        long positionId)
    {
        await using QuanLyNhanSuContext context =
            App.CreateDbContext();

        List<JobPositionEmployeeItem> employees =
            await context.Employees
                .AsNoTracking()
                .Where(employee =>
                    employee.PositionId ==
                    positionId)
                .OrderBy(employee =>
                    employee.EmploymentStatus ==
                    "RESIGNED")
                .ThenBy(employee =>
                    employee.FullName)
                .Take(8)
                .Select(employee =>
                    new JobPositionEmployeeItem
                    {
                        EmployeeId =
                            employee.EmployeeId,

                        EmployeeDisplayName =
                            employee.EmployeeCode
                            + " - "
                            + employee.FullName,

                        DepartmentName =
                            employee.DepartmentNavigation
                                .DepartmentName,

                        EmploymentStatus =
                            employee.EmploymentStatus
                    })
                .ToListAsync();

        AssignedEmployees.Clear();

        foreach (JobPositionEmployeeItem employee
                 in employees)
        {
            AssignedEmployees.Add(
                employee);
        }

        OnPropertyChanged(
            nameof(AssignedEmployeeCountText));

        OnPropertyChanged(
            nameof(AssignedEmployeesEmptyText));
    }

    private async Task SaveAsync()
    {
        if (!CanEdit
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

            if (!await ValidateAsync(
                    context))
            {
                return;
            }

            bool wasExisting =
                IsExistingPosition;

            Jobposition position;

            if (wasExisting)
            {
                position =
                    await context.Jobpositions
                        .SingleOrDefaultAsync(item =>
                            item.PositionId ==
                            _editingPositionId)
                    ?? throw new InvalidOperationException(
                        "Chức vụ cần cập nhật không còn tồn tại.");

                if (position.IsManagement
                    && !IsManagement
                    && await HasManagementDependenciesAsync(
                        context,
                        position.PositionId))
                {
                    throw new InvalidOperationException(
                        "Không thể bỏ đánh dấu chức vụ quản lý vì có nhân viên "
                        + "đang giữ chức vụ này là trưởng phòng hoặc đang quản lý cấp dưới.");
                }
            }
            else
            {
                position =
                    new Jobposition();

                context.Jobpositions.Add(
                    position);
            }

            position.PositionCode =
                NormalizePositionCode(
                    PositionCode);

            position.PositionName =
                PositionName.Trim();

            position.Description =
                NullIfWhiteSpace(
                    Description)!;

            position.IsManagement =
                IsManagement;

            position.IsActive =
                IsActive;

            await context.SaveChangesAsync();

            long savedPositionId =
                position.PositionId;

            string successMessage =
                wasExisting
                    ? "Cập nhật chức vụ thành công."
                    : "Thêm chức vụ thành công.";

            IsBusy = false;

            await LoadPositionsAsync(
                savedPositionId);

            SuccessMessage =
                successMessage;
        }
        catch (Exception exception)
        {
            ErrorMessage =
                "Không thể lưu chức vụ.\n"
                + GetReadableExceptionMessage(
                    exception);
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

        string code =
            NormalizePositionCode(
                PositionCode);

        string name =
            PositionName.Trim();

        if (string.IsNullOrWhiteSpace(
                code))
        {
            errors.Add(
                "Mã chức vụ không được để trống.");
        }
        else if (!PositionCodeRegex.IsMatch(
                     code))
        {
            errors.Add(
                "Mã chức vụ phải dài 2–20 ký tự và chỉ gồm chữ in hoa, "
                + "số, dấu gạch dưới hoặc gạch ngang.");
        }

        if (string.IsNullOrWhiteSpace(
                name))
        {
            errors.Add(
                "Tên chức vụ không được để trống.");
        }
        else if (name.Length > 100)
        {
            errors.Add(
                "Tên chức vụ không được vượt quá 100 ký tự.");
        }

        long positionId =
            _editingPositionId;

        if (PositionCodeRegex.IsMatch(
                code))
        {
            bool duplicatedCode =
                await context.Jobpositions
                    .AsNoTracking()
                    .AnyAsync(position =>
                        position.PositionId !=
                            positionId
                        && EF.Functions.ILike(
                            position.PositionCode,
                            code));

            if (duplicatedCode)
            {
                errors.Add(
                    "Mã chức vụ đã tồn tại.");
            }
        }

        if (!string.IsNullOrWhiteSpace(
                name))
        {
            bool duplicatedName =
                await context.Jobpositions
                    .AsNoTracking()
                    .AnyAsync(position =>
                        position.PositionId !=
                            positionId
                        && EF.Functions.ILike(
                            position.PositionName,
                            name));

            if (duplicatedName)
            {
                errors.Add(
                    "Tên chức vụ đã tồn tại.");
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
        HasManagementDependenciesAsync(
            QuanLyNhanSuContext context,
            long positionId)
    {
        IQueryable<long> employeeIds =
            context.Employees
                .AsNoTracking()
                .Where(employee =>
                    employee.PositionId ==
                    positionId)
                .Select(employee =>
                    employee.EmployeeId);

        bool hasDepartmentHeads =
            await context.Departments
                .AsNoTracking()
                .AnyAsync(department =>
                    department.ManagerEmployeeId.HasValue
                    && employeeIds.Contains(
                        department.ManagerEmployeeId.Value));

        if (hasDepartmentHeads)
        {
            return true;
        }

        bool hasSubordinateManagers =
            await context.Employees
                .AsNoTracking()
                .AnyAsync(employee =>
                    employee.ManagerId.HasValue
                    && employeeIds.Contains(
                        employee.ManagerId.Value));

        return hasSubordinateManagers;
    }

    private async Task ToggleActiveAsync()
    {
        if (!CanEdit
            || !IsExistingPosition
            || SelectedPosition is null
            || IsBusy)
        {
            return;
        }

        bool targetIsActive =
            !SelectedPosition.IsActive;

        string action =
            targetIsActive
                ? "kích hoạt lại"
                : "ngừng sử dụng";

        string impactText =
            !targetIsActive
            && SelectedPosition.ActiveEmployeeCount > 0
                ? $"\n\nHiện có {SelectedPosition.ActiveEmployeeCount:N0} nhân viên "
                  + "chưa nghỉ việc đang giữ chức vụ này. Dữ liệu của họ không bị xóa."
                : string.Empty;

        MessageBoxResult confirmation =
            MessageBox.Show(
                $"Bạn có chắc muốn {action} chức vụ "
                + $"\"{SelectedPosition.PositionName}\" không?"
                + impactText,
                "Xác nhận trạng thái chức vụ",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

        if (confirmation !=
            MessageBoxResult.Yes)
        {
            return;
        }

        IsBusy = true;
        ClearMessages();

        try
        {
            await using QuanLyNhanSuContext context =
                App.CreateDbContext();

            Jobposition position =
                await context.Jobpositions
                    .SingleOrDefaultAsync(item =>
                        item.PositionId ==
                        SelectedPosition.PositionId)
                ?? throw new InvalidOperationException(
                    "Chức vụ không còn tồn tại.");

            position.IsActive =
                targetIsActive;

            await context.SaveChangesAsync();

            string successMessage =
                targetIsActive
                    ? "Đã kích hoạt lại chức vụ."
                    : "Đã ngừng sử dụng chức vụ. "
                      + "Nhân viên hiện tại vẫn giữ dữ liệu cũ.";

            IsBusy = false;

            await LoadPositionsAsync(
                position.PositionId);

            SuccessMessage =
                successMessage;
        }
        catch (Exception exception)
        {
            ErrorMessage =
                "Không thể thay đổi trạng thái chức vụ.\n"
                + GetReadableExceptionMessage(
                    exception);
        }
        finally
        {
            IsBusy = false;
            NotifyFormStateChanged();
        }
    }

    private void NotifyCountProperties()
    {
        OnPropertyChanged(
            nameof(PositionCountText));

        OnPropertyChanged(
            nameof(LoadingText));
    }

    private void NotifyFormStateChanged()
    {
        OnPropertyChanged(
            nameof(IsExistingPosition));

        OnPropertyChanged(
            nameof(FormTitle));

        OnPropertyChanged(
            nameof(FormDescription));

        OnPropertyChanged(
            nameof(SaveButtonText));

        OnPropertyChanged(
            nameof(ToggleActiveButtonText));

        OnPropertyChanged(
            nameof(HasImpactWarning));

        OnPropertyChanged(
            nameof(ImpactWarningText));
    }

    private void ClearMessages()
    {
        ErrorMessage =
            string.Empty;

        SuccessMessage =
            string.Empty;
    }

    private static string NormalizePositionCode(
        string? value)
    {
        return value?
            .Trim()
            .ToUpperInvariant()
            ?? string.Empty;
    }

    private static string? NullIfWhiteSpace(
        string? value)
    {
        return string.IsNullOrWhiteSpace(
                value)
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

        field =
            value;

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

public sealed class JobPositionRowItem
{
    public long PositionId { get; init; }

    public string PositionCode { get; init; } =
        string.Empty;

    public string PositionName { get; init; } =
        string.Empty;

    public string Description { get; init; } =
        string.Empty;

    public bool IsManagement { get; init; }

    public bool IsActive { get; init; }

    public int ActiveEmployeeCount { get; init; }

    public int TotalEmployeeCount { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime UpdatedAt { get; init; }
}

public sealed class JobPositionEmployeeItem
{
    public long EmployeeId { get; init; }

    public string EmployeeDisplayName { get; init; } =
        string.Empty;

    public string DepartmentName { get; init; } =
        string.Empty;

    public string EmploymentStatus { get; init; } =
        string.Empty;

    public string StatusText =>
        EmploymentStatus switch
        {
            "PROBATION" =>
                "Thử việc",

            "WORKING" =>
                "Đang làm việc",

            "ON_LEAVE" =>
                "Đang nghỉ",

            "RESIGNED" =>
                "Đã nghỉ việc",

            _ =>
                EmploymentStatus
        };
}

public sealed record JobPositionStatusFilter(
    string DisplayName,
    bool? IsActive);

public sealed record JobPositionTypeFilter(
    string DisplayName,
    bool? IsManagement);