using Microsoft.EntityFrameworkCore;
using PM_QuanLyNhanSu.Commands;
using PM_QuanLyNhanSu.Models;
using PM_QuanLyNhanSu.Services;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace PM_QuanLyNhanSu.ViewModels;

public sealed class AccountRoleViewModel : INotifyPropertyChanged
{
    private static readonly Regex UsernameRegex =
        new(@"^[a-z][a-z0-9._]{2,49}$",
            RegexOptions.Compiled);

    private static readonly Regex UppercaseRegex =
        new(@"[A-Z]",
            RegexOptions.Compiled);

    private static readonly Regex LowercaseRegex =
        new(@"[a-z]",
            RegexOptions.Compiled);

    private static readonly Regex DigitRegex =
        new(@"[0-9]",
            RegexOptions.Compiled);

    private static readonly Regex SpecialRegex =
        new(@"[^A-Za-z0-9]",
            RegexOptions.Compiled);

    private readonly string _roleCode;

    private AccountRowItem? _selectedAccount;
    private AccountEmployeeOption? _selectedEmployee;
    private AccountRoleOption? _selectedRole;
    private AccountRoleOption? _selectedRoleFilter;
    private AccountStatusFilter? _selectedStatusFilter;

    private long _editingAccountId;
    private string _searchText = string.Empty;
    private string _username = string.Empty;
    private bool _twoFactorEnabled;
    private bool _isActive = true;
    private bool _isBusy;
    private string _errorMessage = string.Empty;
    private string _successMessage = string.Empty;

    public AccountRoleViewModel()
    {
        _roleCode = App.CurrentUser.RoleCode
            .Trim()
            .ToUpperInvariant();

        StatusFilters =
        [
            new AccountStatusFilter(
                "Tất cả trạng thái",
                AccountStatusKind.All),

            new AccountStatusFilter(
                "Đang hoạt động",
                AccountStatusKind.Active),

            new AccountStatusFilter(
                "Vô hiệu hóa",
                AccountStatusKind.Disabled),

            new AccountStatusFilter(
                "Đang bị khóa",
                AccountStatusKind.Locked),

            new AccountStatusFilter(
                "Đã bật 2FA",
                AccountStatusKind.TwoFactor)
        ];

        SelectedStatusFilter =
            StatusFilters[0];

        SearchCommand =
            new RelayCommand(
                async _ => await LoadAccountsAsync());

        ClearSearchCommand =
            new RelayCommand(
                async _ => await ClearSearchAsync());

        NewCommand =
            new RelayCommand(
                async _ => await StartNewAsync());

        SaveCommand =
            new RelayCommand(
                async _ => await SaveAccountAsync());

        CancelCommand =
            new RelayCommand(
                async _ => await CancelEditAsync());

        ToggleActiveCommand =
            new RelayCommand(
                async _ => await ToggleActiveAsync());

        UnlockCommand =
            new RelayCommand(
                async _ => await UnlockAsync());

        ResetPasswordCommand =
            new RelayCommand(
                async _ => await ResetOrChangePasswordAsync());
    }

    public ObservableCollection<AccountRowItem> Accounts { get; } = [];

    public ObservableCollection<AccountEmployeeOption> EmployeeOptions { get; } = [];

    public ObservableCollection<AccountRoleOption> RoleOptions { get; } = [];

    public ObservableCollection<AccountRoleOption> RoleFilters { get; } = [];

    public ObservableCollection<AccountRoleSummary> RoleSummaries { get; } = [];

    public IReadOnlyList<AccountStatusFilter> StatusFilters { get; }

    public ICommand SearchCommand { get; }

    public ICommand ClearSearchCommand { get; }

    public ICommand NewCommand { get; }

    public ICommand SaveCommand { get; }

    public ICommand CancelCommand { get; }

    public ICommand ToggleActiveCommand { get; }

    public ICommand UnlockCommand { get; }

    public ICommand ResetPasswordCommand { get; }

    public event Action? RequestPasswordClear;

    public bool CanView =>
        _roleCode is "ADMIN"
            or "HR"
            or "EMPLOYEE";

    public bool CanManageAccounts =>
        _roleCode == "ADMIN";

    public bool IsEmployeePersonalMode =>
        _roleCode == "EMPLOYEE";

    public bool ShowRoleSummary =>
        _roleCode is "ADMIN" or "HR";

    public bool ShowReadOnlyNotice =>
        _roleCode != "ADMIN";

    public string ReadOnlyNoticeText =>
        _roleCode switch
        {
            "HR" =>
                "Vai trò HR chỉ được xem hạn chế danh sách tài khoản.",

            "EMPLOYEE" =>
                "Bạn chỉ được xem tài khoản và đổi mật khẩu của chính mình.",

            _ =>
                "Bạn không có quyền chỉnh sửa tài khoản."
        };

    public string PermissionText =>
        _roleCode switch
        {
            "ADMIN" =>
                "Quyền hiện tại: Tạo, sửa, gán vai trò, khóa/mở, đặt lại mật khẩu và bật/tắt 2FA.",

            "HR" =>
                "Quyền hiện tại: Xem hạn chế tài khoản và vai trò.",

            "EMPLOYEE" =>
                "Quyền hiện tại: Xem tài khoản và đổi mật khẩu cá nhân.",

            _ =>
                "Tài khoản không có quyền truy cập phân hệ này."
        };

    public string SearchText
    {
        get => _searchText;
        set => SetProperty(
            ref _searchText,
            value);
    }

    public AccountRoleOption? SelectedRoleFilter
    {
        get => _selectedRoleFilter;
        set => SetProperty(
            ref _selectedRoleFilter,
            value);
    }

    public AccountStatusFilter? SelectedStatusFilter
    {
        get => _selectedStatusFilter;
        set => SetProperty(
            ref _selectedStatusFilter,
            value);
    }

    public AccountRowItem? SelectedAccount
    {
        get => _selectedAccount;
        set
        {
            if (!SetProperty(
                    ref _selectedAccount,
                    value))
            {
                return;
            }

            if (value is not null)
            {
                _ = ApplySelectedAccountSafelyAsync(
                    value);
            }

            NotifyFormStateChanged();
        }
    }

    public AccountEmployeeOption? SelectedEmployee
    {
        get => _selectedEmployee;
        set => SetProperty(
            ref _selectedEmployee,
            value);
    }

    public AccountRoleOption? SelectedRole
    {
        get => _selectedRole;
        set => SetProperty(
            ref _selectedRole,
            value);
    }

    public string Username
    {
        get => _username;
        set => SetProperty(
            ref _username,
            value);
    }

    public bool TwoFactorEnabled
    {
        get => _twoFactorEnabled;
        set => SetProperty(
            ref _twoFactorEnabled,
            value);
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
            }
        }
    }

    /*
     * PasswordBox được chuyển vào ViewModel từ code-behind.
     * Các chuỗi này chỉ tồn tại tạm trong bộ nhớ và không ghi trực tiếp vào database.
     */
    public string InitialPassword { private get; set; } = string.Empty;

    public string InitialPasswordConfirmation { private get; set; } = string.Empty;

    public string CurrentPassword { private get; set; } = string.Empty;

    public string NewPassword { private get; set; } = string.Empty;

    public string NewPasswordConfirmation { private get; set; } = string.Empty;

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

                OnPropertyChanged(
                    nameof(CanEditCoreFields));

                OnPropertyChanged(
                    nameof(CanSelectEmployee));

                OnPropertyChanged(
                    nameof(CanEditRole));

                OnPropertyChanged(
                    nameof(CanEditActivation));

                OnPropertyChanged(
                    nameof(CanManageTwoFactor));

                OnPropertyChanged(
                    nameof(CanUnlockSelected));

                OnPropertyChanged(
                    nameof(CanUsePasswordAction));
            }
        }
    }

    public bool IsExistingAccount =>
        _editingAccountId > 0;

    public bool IsNewAccount =>
        !IsExistingAccount;

    public bool CanSelectEmployee =>
        CanManageAccounts
        && IsNewAccount
        && !IsBusy;

    public bool CanEditCoreFields =>
        CanManageAccounts
        && !IsBusy;

    public bool CanEditRole =>
        CanManageAccounts
        && !IsBusy
        && (
            IsNewAccount
            || (
                IsExistingAccount
                && !IsCurrentLoggedInAccount
            )
        );

    public bool CanEditActivation =>
        CanManageAccounts
        && !IsCurrentLoggedInAccount
        && !IsBusy;

    public bool CanManageTwoFactor =>
        CanManageAccounts
        && !IsBusy;

    public bool CanUnlockSelected =>
        CanManageAccounts
        && IsExistingAccount
        && SelectedAccount?.IsLocked == true
        && !IsBusy;

    public bool RequiresCurrentPassword =>
        IsEmployeePersonalMode;

    public bool CanUsePasswordAction =>
        (_roleCode == "ADMIN"
         || IsEmployeePersonalMode)
        && IsExistingAccount
        && !IsBusy;

    public bool IsCurrentLoggedInAccount =>
        SelectedAccount?.AccountId ==
        App.CurrentUser.AccountId;

    public string FormTitle =>
        IsExistingAccount
            ? "Thông tin tài khoản"
            : "Tạo tài khoản mới";

    public string FormDescription =>
        IsExistingAccount
            ? $"{SelectedAccount?.EmployeeDisplayName} · {SelectedAccount?.RoleName}"
            : "Chọn nhân viên chưa có tài khoản, đặt username, vai trò và mật khẩu ban đầu.";

    public string SaveButtonText =>
        IsExistingAccount
            ? "Lưu thay đổi"
            : "Tạo tài khoản";

    public string ToggleActiveButtonText =>
        IsActive
            ? "Vô hiệu hóa"
            : "Kích hoạt lại";

    public string PasswordSectionTitle =>
        IsEmployeePersonalMode
            ? "Đổi mật khẩu"
            : "Đặt lại mật khẩu";

    public string PasswordSectionDescription =>
        IsEmployeePersonalMode
            ? "Nhập đúng mật khẩu hiện tại trước khi thiết lập mật khẩu mới."
            : "Quản trị viên đặt mật khẩu mới cho tài khoản đang chọn. Mật khẩu được băm PBKDF2.";

    public string PasswordActionText =>
        IsEmployeePersonalMode
            ? "Đổi mật khẩu"
            : "Đặt lại mật khẩu";

    public string SecurityStatusText =>
        SelectedAccount is null
            ? "Chưa chọn tài khoản."
            : $"Số lần đăng nhập sai: {SelectedAccount.FailedLoginCount:N0}. "
              + $"2FA: {(SelectedAccount.TwoFactorEnabled ? "Đã bật" : "Chưa bật")}.";

    public string LockedUntilText =>
        SelectedAccount?.LockedUntil is DateTime lockedUntil
            ? $"Khóa đến: {lockedUntil.ToLocalTime():HH:mm dd/MM/yyyy}."
            : "Không có khóa đăng nhập tạm thời.";

    public string TotalAccountsText =>
        Accounts.Count.ToString("N0");

    public string ActiveAccountsText =>
        Accounts.Count(account =>
            account.IsActive
            && !account.IsLocked)
        .ToString("N0");

    public string LockedAccountsText =>
        Accounts.Count(account =>
            account.IsLocked)
        .ToString("N0");

    public string TwoFactorAccountsText =>
        Accounts.Count(account =>
            account.TwoFactorEnabled)
        .ToString("N0");

    public string AccountCountText =>
        $"{Accounts.Count:N0} tài khoản";

    public string LoadingText =>
        IsBusy
            ? "Đang xử lý dữ liệu..."
            : $"Đang hiển thị {Accounts.Count:N0} tài khoản.";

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
                "Tài khoản hiện tại không có quyền truy cập phân hệ tài khoản và vai trò.";

            return;
        }

        await LoadRolesAsync();
        await LoadAccountsAsync();
    }

    private async Task LoadRolesAsync()
    {
        await using QuanLyNhanSuContext context =
            App.CreateDbContext();

        var roles =
            await context.Approles
                .AsNoTracking()
                .OrderBy(role =>
                    role.RoleId)
                .Select(role =>
                    new AccountRoleOption(
                        role.RoleId,
                        role.RoleCode,
                        role.RoleName,
                        role.Description
                        ?? string.Empty,
                        role.IsActive))
                .ToListAsync();

        RoleOptions.Clear();
        RoleFilters.Clear();

        RoleFilters.Add(
            new AccountRoleOption(
                null,
                string.Empty,
                "Tất cả vai trò",
                string.Empty,
                true));

        foreach (AccountRoleOption role
                 in roles)
        {
            RoleOptions.Add(role);
            RoleFilters.Add(role);
        }

        SelectedRoleFilter =
            RoleFilters[0];

        await LoadRoleSummariesAsync(
            context,
            roles);
    }

    private async Task LoadRoleSummariesAsync(
        QuanLyNhanSuContext context,
        IReadOnlyCollection<AccountRoleOption> roles)
    {
        Dictionary<long, int> counts =
            await context.Accounts
                .AsNoTracking()
                .GroupBy(account =>
                    account.RoleId)
                .Select(group =>
                    new
                    {
                        RoleId =
                            group.Key,

                        Count =
                            group.Count()
                    })
                .ToDictionaryAsync(
                    item =>
                        item.RoleId,
                    item =>
                        item.Count);

        RoleSummaries.Clear();

        foreach (AccountRoleOption role
                 in roles)
        {
            int count =
                counts.TryGetValue(
                    role.RoleId!.Value,
                    out int value)
                    ? value
                    : 0;

            RoleSummaries.Add(
                new AccountRoleSummary(
                    role.RoleCode,
                    role.RoleName,
                    GetRolePermissionDescription(
                        role.RoleCode,
                        role.Description),
                    count));
        }
    }

    private async Task LoadAccountsAsync(
        long? selectAccountId = null)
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

            DateTime utcNow =
                DateTime.UtcNow;

            IQueryable<Account> query =
                context.Accounts
                    .AsNoTracking();

            if (IsEmployeePersonalMode)
            {
                query = query.Where(account =>
                    account.AccountId ==
                    App.CurrentUser.AccountId);
            }

            string keyword =
                SearchText.Trim();

            if (!string.IsNullOrWhiteSpace(
                    keyword))
            {
                string pattern =
                    $"%{keyword}%";

                query = query.Where(account =>
                    EF.Functions.ILike(
                        account.Username,
                        pattern)
                    || EF.Functions.ILike(
                        account.Employee.EmployeeCode,
                        pattern)
                    || EF.Functions.ILike(
                        account.Employee.FullName,
                        pattern)
                    || EF.Functions.ILike(
                        account.Employee.Email,
                        pattern)
                    || EF.Functions.ILike(
                        account.Role.RoleCode,
                        pattern)
                    || EF.Functions.ILike(
                        account.Role.RoleName,
                        pattern));
            }

            if (SelectedRoleFilter?.RoleId
                is long roleId)
            {
                query = query.Where(account =>
                    account.RoleId ==
                    roleId);
            }

            switch (
                SelectedStatusFilter?.Kind)
            {
                case AccountStatusKind.Active:
                    query = query.Where(account =>
                        account.IsActive
                        && (
                            account.LockedUntil == null
                            || account.LockedUntil <= utcNow
                        ));
                    break;

                case AccountStatusKind.Disabled:
                    query = query.Where(account =>
                        !account.IsActive);
                    break;

                case AccountStatusKind.Locked:
                    query = query.Where(account =>
                        account.LockedUntil != null
                        && account.LockedUntil > utcNow);
                    break;

                case AccountStatusKind.TwoFactor:
                    query = query.Where(account =>
                        account.TwoFactorEnabled);
                    break;
            }

            var data =
                await query
                    .OrderBy(account =>
                        account.Employee.FullName)
                    .Select(account =>
                        new
                        {
                            account.AccountId,
                            account.EmployeeId,
                            account.Employee.EmployeeCode,
                            account.Employee.FullName,
                            DepartmentName =
                                account.Employee
                                    .DepartmentNavigation
                                    .DepartmentName,
                            account.Username,
                            account.RoleId,
                            account.Role.RoleCode,
                            account.Role.RoleName,
                            account.TwoFactorEnabled,
                            account.IsActive,
                            account.FailedLoginCount,
                            account.LockedUntil,
                            account.LastLoginAt,
                            account.CreatedAt
                        })
                    .ToListAsync();

            Accounts.Clear();

            foreach (var account
                     in data)
            {
                bool isLocked =
                    account.LockedUntil.HasValue
                    && account.LockedUntil.Value >
                       utcNow;

                (
                    string statusText,
                    Brush statusForeground,
                    Brush statusBackground
                ) =
                    GetStatusAppearance(
                        account.IsActive,
                        isLocked);

                Accounts.Add(
                    new AccountRowItem
                    {
                        AccountId =
                            account.AccountId,

                        EmployeeId =
                            account.EmployeeId,

                        EmployeeCode =
                            account.EmployeeCode,

                        FullName =
                            account.FullName,

                        DepartmentName =
                            account.DepartmentName,

                        EmployeeDisplayName =
                            account.EmployeeCode
                            + " - "
                            + account.FullName,

                        Username =
                            account.Username,

                        RoleId =
                            account.RoleId,

                        RoleCode =
                            account.RoleCode,

                        RoleName =
                            account.RoleName,

                        TwoFactorEnabled =
                            account.TwoFactorEnabled,

                        IsActive =
                            account.IsActive,

                        FailedLoginCount =
                            account.FailedLoginCount,

                        LockedUntil =
                            account.LockedUntil,

                        LastLoginAt =
                            account.LastLoginAt,

                        CreatedAt =
                            account.CreatedAt,

                        IsLocked =
                            isLocked,

                        LastLoginText =
                            account.LastLoginAt.HasValue
                                ? account.LastLoginAt
                                    .Value
                                    .ToLocalTime()
                                    .ToString(
                                        "dd/MM/yyyy HH:mm")
                                : "Chưa đăng nhập",

                        StatusText =
                            statusText,

                        StatusForeground =
                            statusForeground,

                        StatusBackground =
                            statusBackground
                    });
            }

            NotifyCountProperties();

            if (selectAccountId.HasValue)
            {
                SelectedAccount =
                    Accounts.FirstOrDefault(account =>
                        account.AccountId ==
                        selectAccountId.Value);
            }
            else if (SelectedAccount is not null)
            {
                SelectedAccount =
                    Accounts.FirstOrDefault(account =>
                        account.AccountId ==
                        SelectedAccount.AccountId);
            }
            else
            {
                SelectedAccount =
                    Accounts.FirstOrDefault();
            }
        }
        catch (Exception exception)
        {
            ErrorMessage =
                "Không thể tải danh sách tài khoản.\n"
                + GetReadableExceptionMessage(
                    exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ClearSearchAsync()
    {
        SearchText =
            string.Empty;

        SelectedRoleFilter =
            RoleFilters.FirstOrDefault();

        SelectedStatusFilter =
            StatusFilters[0];

        await LoadAccountsAsync();
    }

    private async Task StartNewAsync()
    {
        if (!CanManageAccounts)
        {
            return;
        }

        SelectedAccount =
            null;

        _editingAccountId =
            0;

        Username =
            string.Empty;

        SelectedRole =
            RoleOptions.FirstOrDefault(role =>
                role.RoleCode ==
                "EMPLOYEE"
                && role.IsActive)
            ?? RoleOptions.FirstOrDefault(role =>
                role.IsActive);

        IsActive =
            true;

        TwoFactorEnabled =
            false;

        await LoadEmployeeOptionsAsync(
            currentEmployeeId: null);

        SelectedEmployee =
            EmployeeOptions.FirstOrDefault();

        ClearPasswordValues();
        ClearMessages();
        NotifyFormStateChanged();
    }

    private async Task ApplySelectedAccountSafelyAsync(
        AccountRowItem account)
    {
        try
        {
            await ApplySelectedAccountAsync(
                account);
        }
        catch (Exception exception)
        {
            ErrorMessage =
                "Không thể tải thông tin tài khoản.\n"
                + GetReadableExceptionMessage(
                    exception);
        }
    }

    private async Task ApplySelectedAccountAsync(
        AccountRowItem account)
    {
        _editingAccountId =
            account.AccountId;

        Username =
            account.Username;

        IsActive =
            account.IsActive;

        TwoFactorEnabled =
            account.TwoFactorEnabled;

        SelectedRole =
            RoleOptions.FirstOrDefault(role =>
                role.RoleId ==
                account.RoleId);

        await LoadEmployeeOptionsAsync(
            account.EmployeeId);

        SelectedEmployee =
            EmployeeOptions.FirstOrDefault(employee =>
                employee.EmployeeId ==
                account.EmployeeId);

        ClearPasswordValues();
        ClearMessages();
        NotifyFormStateChanged();
    }

    private async Task LoadEmployeeOptionsAsync(
        long? currentEmployeeId)
    {
        await using QuanLyNhanSuContext context =
            App.CreateDbContext();

        IQueryable<Employee> query =
            context.Employees
                .AsNoTracking()
                .Where(employee =>
                    employee.EmploymentStatus !=
                    "RESIGNED");

        if (currentEmployeeId.HasValue)
        {
            long employeeId =
                currentEmployeeId.Value;

            query = query.Where(employee =>
                employee.Account == null
                || employee.EmployeeId ==
                   employeeId);
        }
        else
        {
            query = query.Where(employee =>
                employee.Account == null);
        }

        var employees =
            await query
                .OrderBy(employee =>
                    employee.FullName)
                .Select(employee =>
                    new AccountEmployeeOption(
                        employee.EmployeeId,
                        employee.EmployeeCode,
                        employee.FullName,
                        employee.DepartmentNavigation
                            .DepartmentName))
                .ToListAsync();

        EmployeeOptions.Clear();

        foreach (AccountEmployeeOption employee
                 in employees)
        {
            EmployeeOptions.Add(
                employee);
        }
    }

    private async Task SaveAccountAsync()
    {
        if (!CanManageAccounts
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

            if (!await ValidateAccountAsync(
                    context))
            {
                return;
            }

            bool wasExisting =
                IsExistingAccount;

            Account account;

            if (wasExisting)
            {
                account =
                    await context.Accounts
                        .Include(item => item.Role)
                        .SingleOrDefaultAsync(item =>
                            item.AccountId ==
                            _editingAccountId)
                    ?? throw new InvalidOperationException(
                        "Tài khoản cần cập nhật không còn tồn tại.");

                bool isOwnAccount =
                    account.AccountId ==
                    App.CurrentUser.AccountId;

                long targetRoleId =
                    isOwnAccount
                        ? account.RoleId
                        : SelectedRole!.RoleId!.Value;

                bool targetIsActive =
                    isOwnAccount
                        ? account.IsActive
                        : IsActive;

                await ValidateAdministrativeSafetyAsync(
                    context,
                    account,
                    targetIsActive,
                    targetRoleId);

                account.Username =
                    NormalizeUsername(Username);

                if (!isOwnAccount)
                {
                    account.RoleId =
                        targetRoleId;

                    account.IsActive =
                        targetIsActive;
                }

                account.TwoFactorEnabled =
                    TwoFactorEnabled;
            }
            else
            {
                account =
                    new Account
                    {
                        EmployeeId =
                            SelectedEmployee!
                                .EmployeeId,

                        RoleId =
                            SelectedRole!
                                .RoleId!
                                .Value,

                        Username =
                            NormalizeUsername(
                                Username),

                        PasswordHash =
                            AccountPasswordHasher.Hash(
                                InitialPassword),

                        TwoFactorEnabled =
                            TwoFactorEnabled,

                        IsActive =
                            IsActive,

                        FailedLoginCount =
                            0,

                        LockedUntil =
                            null,

                        LastLoginAt =
                            null
                    };

                context.Accounts.Add(
                    account);
            }

            await context.SaveChangesAsync();

            long savedAccountId =
                account.AccountId;

            string successMessage =
                wasExisting
                    ? "Cập nhật tài khoản thành công."
                    : "Tạo tài khoản thành công. Mật khẩu đã được băm PBKDF2 trước khi lưu.";

            ClearPasswordValues();
            IsBusy = false;

            await LoadRolesAsync();
            await LoadAccountsAsync(
                savedAccountId);

            SuccessMessage =
                successMessage;
        }
        catch (Exception exception)
        {
            ErrorMessage =
                "Không thể lưu tài khoản.\n"
                + GetReadableExceptionMessage(
                    exception);
        }
        finally
        {
            IsBusy = false;
            NotifyFormStateChanged();
        }
    }

    private async Task<bool> ValidateAccountAsync(
        QuanLyNhanSuContext context)
    {
        List<string> errors = [];

        string username =
            NormalizeUsername(
                Username);

        if (SelectedEmployee is null)
        {
            errors.Add(
                "Vui lòng chọn nhân viên.");
        }

        if (SelectedRole?.RoleId is null)
        {
            errors.Add(
                "Vui lòng chọn vai trò.");
        }
        else if (!SelectedRole.IsActive)
        {
            bool keepsCurrentInactiveRole =
                IsExistingAccount
                && SelectedAccount?.RoleId ==
                   SelectedRole.RoleId;

            if (!keepsCurrentInactiveRole)
            {
                errors.Add(
                    "Không thể gán vai trò đã ngừng hoạt động.");
            }
        }

        if (string.IsNullOrWhiteSpace(
                username))
        {
            errors.Add(
                "Tên đăng nhập không được để trống.");
        }
        else if (!UsernameRegex.IsMatch(
                     username))
        {
            errors.Add(
                "Username phải dài 3–50 ký tự, bắt đầu bằng chữ thường và chỉ gồm chữ thường, số, dấu chấm hoặc gạch dưới.");
        }

        long accountId =
            _editingAccountId;

        if (UsernameRegex.IsMatch(
                username))
        {
            bool duplicatedUsername =
                await context.Accounts
                    .AsNoTracking()
                    .AnyAsync(account =>
                        account.AccountId !=
                            accountId
                        && EF.Functions.ILike(
                            account.Username,
                            username));

            if (duplicatedUsername)
            {
                errors.Add(
                    "Tên đăng nhập đã tồn tại.");
            }
        }

        if (IsNewAccount
            && SelectedEmployee is not null)
        {
            bool employeeHasAccount =
                await context.Accounts
                    .AsNoTracking()
                    .AnyAsync(account =>
                        account.EmployeeId ==
                        SelectedEmployee.EmployeeId);

            if (employeeHasAccount)
            {
                errors.Add(
                    "Nhân viên đã có tài khoản đăng nhập.");
            }

            AddPasswordErrors(
                InitialPassword,
                InitialPasswordConfirmation,
                "mật khẩu ban đầu",
                errors);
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

    private async Task ValidateAdministrativeSafetyAsync(
    QuanLyNhanSuContext context,
    Account existingAccount,
    bool targetIsActive,
    long targetRoleId)
    {
        bool isCurrentLoggedInAccount =
            existingAccount.AccountId ==
            App.CurrentUser.AccountId;

        /*
         * Ràng buộc 1:
         * Không tài khoản nào được tự vô hiệu hóa chính nó.
         */
        if (isCurrentLoggedInAccount
            && !targetIsActive)
        {
            throw new InvalidOperationException(
                "Bạn không thể tự vô hiệu hóa tài khoản đang đăng nhập.");
        }

        string currentRoleCode =
            await context.Approles
                .AsNoTracking()
                .Where(role =>
                    role.RoleId ==
                    existingAccount.RoleId)
                .Select(role =>
                    role.RoleCode)
                .SingleAsync();

        string targetRoleCode =
            await context.Approles
                .AsNoTracking()
                .Where(role =>
                    role.RoleId ==
                    targetRoleId)
                .Select(role =>
                    role.RoleCode)
                .SingleAsync();

        /*
         * Tài khoản chỉ đang bị loại khỏi nhóm ADMIN hoạt động khi:
         * - Hiện tại là ADMIN đang hoạt động;
         * - Và bị vô hiệu hóa hoặc đổi sang role khác.
         */
        bool removesActiveAdmin =
            currentRoleCode == "ADMIN"
            && existingAccount.IsActive
            && (
                !targetIsActive
                || targetRoleCode != "ADMIN"
            );

        if (!removesActiveAdmin)
        {
            return;
        }

        int otherActiveAdmins =
            await context.Accounts
                .AsNoTracking()
                .CountAsync(account =>
                    account.AccountId !=
                        existingAccount.AccountId
                    && account.IsActive
                    && account.Role.RoleCode ==
                        "ADMIN");

        /*
         * Ràng buộc 2:
         * Hệ thống luôn phải còn ít nhất một ADMIN hoạt động.
         */
        if (otherActiveAdmins == 0)
        {
            throw new InvalidOperationException(
                "Không thể vô hiệu hóa hoặc đổi vai trò "
                + "của tài khoản ADMIN hoạt động cuối cùng.");
        }
    }

    private async Task ToggleActiveAsync()
    {
        if (!CanManageAccounts
            || !IsExistingAccount
            || SelectedAccount is null
            || IsBusy)
        {
            return;
        }

        if (IsCurrentLoggedInAccount)
        {
            ErrorMessage =
                "Không thể vô hiệu hóa tài khoản đang đăng nhập.";

            return;
        }

        string action =
            SelectedAccount.IsActive
                ? "vô hiệu hóa"
                : "kích hoạt lại";

        MessageBoxResult confirmation =
            MessageBox.Show(
                $"Bạn có chắc muốn {action} tài khoản "
                + $"\"{SelectedAccount.Username}\" không?",
                "Xác nhận trạng thái tài khoản",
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

            Account account =
    await context.Accounts
        .Include(item =>
            item.Role)
        .SingleOrDefaultAsync(item =>
            item.AccountId ==
            _editingAccountId)
    ?? throw new InvalidOperationException(
        "Tài khoản không còn tồn tại.");

            bool targetIsActive =
                !account.IsActive;

            await ValidateAdministrativeSafetyAsync(
                context,
                account,
                targetIsActive,
                account.RoleId);

            account.IsActive =
                targetIsActive;

            if (account.IsActive)
            {
                account.FailedLoginCount = 0;
                account.LockedUntil = null;
            }

            await context.SaveChangesAsync();

            string successMessage =
                account.IsActive
                    ? "Đã kích hoạt lại tài khoản."
                    : "Đã vô hiệu hóa tài khoản.";

            IsBusy = false;

            await LoadAccountsAsync(
                account.AccountId);

            SuccessMessage =
                successMessage;
        }
        catch (Exception exception)
        {
            ErrorMessage =
                "Không thể thay đổi trạng thái tài khoản.\n"
                + GetReadableExceptionMessage(
                    exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task UnlockAsync()
    {
        if (!CanUnlockSelected
            || SelectedAccount is null)
        {
            return;
        }

        IsBusy = true;
        ClearMessages();

        try
        {
            await using QuanLyNhanSuContext context =
                App.CreateDbContext();

            Account account =
                await context.Accounts
                    .SingleOrDefaultAsync(item =>
                        item.AccountId ==
                        SelectedAccount.AccountId)
                ?? throw new InvalidOperationException(
                    "Tài khoản không còn tồn tại.");

            account.FailedLoginCount =
                0;

            account.LockedUntil =
                null;

            await context.SaveChangesAsync();

            long accountId =
                account.AccountId;

            IsBusy = false;

            await LoadAccountsAsync(
                accountId);

            SuccessMessage =
                "Đã mở khóa đăng nhập và đặt số lần sai về 0.";
        }
        catch (Exception exception)
        {
            ErrorMessage =
                "Không thể mở khóa tài khoản.\n"
                + GetReadableExceptionMessage(
                    exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ResetOrChangePasswordAsync()
    {
        if (!CanUsePasswordAction
            || SelectedAccount is null
            || IsBusy)
        {
            return;
        }

        IsBusy = true;
        ClearMessages();

        try
        {
            List<string> errors = [];

            AddPasswordErrors(
                NewPassword,
                NewPasswordConfirmation,
                "mật khẩu mới",
                errors);

            if (RequiresCurrentPassword
                && string.IsNullOrEmpty(
                    CurrentPassword))
            {
                errors.Add(
                    "Vui lòng nhập mật khẩu hiện tại.");
            }

            if (errors.Count > 0)
            {
                ErrorMessage =
                    string.Join(
                        Environment.NewLine,
                        errors.Select(error =>
                            "• " + error));

                return;
            }

            await using QuanLyNhanSuContext context =
                App.CreateDbContext();

            Account account =
                await context.Accounts
                    .SingleOrDefaultAsync(item =>
                        item.AccountId ==
                        SelectedAccount.AccountId)
                ?? throw new InvalidOperationException(
                    "Tài khoản không còn tồn tại.");

            if (RequiresCurrentPassword)
            {
                PasswordVerificationResult verification =
                    AccountPasswordHasher.Verify(
                        CurrentPassword,
                        account.PasswordHash);

                if (!verification.IsValid)
                {
                    ErrorMessage =
                        "Mật khẩu hiện tại không chính xác.";

                    return;
                }
            }

            account.PasswordHash =
                AccountPasswordHasher.Hash(
                    NewPassword);

            account.FailedLoginCount =
                0;

            account.LockedUntil =
                null;

            await context.SaveChangesAsync();

            string successMessage =
                RequiresCurrentPassword
                    ? "Đổi mật khẩu thành công."
                    : "Đặt lại mật khẩu thành công.";

            ClearPasswordValues();

            IsBusy = false;

            await LoadAccountsAsync(
                account.AccountId);

            SuccessMessage =
                successMessage;
        }
        catch (Exception exception)
        {
            ErrorMessage =
                "Không thể cập nhật mật khẩu.\n"
                + GetReadableExceptionMessage(
                    exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task CancelEditAsync()
    {
        ClearPasswordValues();

        if (SelectedAccount is not null)
        {
            await ApplySelectedAccountAsync(
                SelectedAccount);

            return;
        }

        if (CanManageAccounts)
        {
            await StartNewAsync();
        }
    }

    private static void AddPasswordErrors(
        string password,
        string confirmation,
        string fieldName,
        ICollection<string> errors)
    {
        if (string.IsNullOrEmpty(
                password))
        {
            errors.Add(
                $"Vui lòng nhập {fieldName}.");

            return;
        }

        if (password.Length < 8)
        {
            errors.Add(
                $"{fieldName} phải có ít nhất 8 ký tự.");
        }

        if (password.Length > 128)
        {
            errors.Add(
                $"{fieldName} không được vượt quá 128 ký tự.");
        }

        if (!UppercaseRegex.IsMatch(
                password)
            || !LowercaseRegex.IsMatch(
                password)
            || !DigitRegex.IsMatch(
                password)
            || !SpecialRegex.IsMatch(
                password))
        {
            errors.Add(
                $"{fieldName} phải có chữ hoa, chữ thường, số và ký tự đặc biệt.");
        }

        if (password != confirmation)
        {
            errors.Add(
                $"Xác nhận {fieldName} không khớp.");
        }
    }

    private void ClearPasswordValues()
    {
        InitialPassword =
            string.Empty;

        InitialPasswordConfirmation =
            string.Empty;

        CurrentPassword =
            string.Empty;

        NewPassword =
            string.Empty;

        NewPasswordConfirmation =
            string.Empty;

        RequestPasswordClear?.Invoke();
    }

    private void ClearMessages()
    {
        ErrorMessage =
            string.Empty;

        SuccessMessage =
            string.Empty;
    }

    private void NotifyCountProperties()
    {
        OnPropertyChanged(
            nameof(TotalAccountsText));

        OnPropertyChanged(
            nameof(ActiveAccountsText));

        OnPropertyChanged(
            nameof(LockedAccountsText));

        OnPropertyChanged(
            nameof(TwoFactorAccountsText));

        OnPropertyChanged(
            nameof(AccountCountText));

        OnPropertyChanged(
            nameof(LoadingText));
    }

    private void NotifyFormStateChanged()
    {
        OnPropertyChanged(
            nameof(IsExistingAccount));

        OnPropertyChanged(
            nameof(IsNewAccount));

        OnPropertyChanged(
            nameof(CanSelectEmployee));

        OnPropertyChanged(
            nameof(CanEditCoreFields));

        OnPropertyChanged(
            nameof(CanEditRole));

        OnPropertyChanged(
            nameof(CanEditActivation));

        OnPropertyChanged(
            nameof(CanManageTwoFactor));

        OnPropertyChanged(
            nameof(CanUnlockSelected));

        OnPropertyChanged(
            nameof(CanUsePasswordAction));

        OnPropertyChanged(
            nameof(IsCurrentLoggedInAccount));

        OnPropertyChanged(
            nameof(FormTitle));

        OnPropertyChanged(
            nameof(FormDescription));

        OnPropertyChanged(
            nameof(SaveButtonText));

        OnPropertyChanged(
            nameof(ToggleActiveButtonText));

        OnPropertyChanged(
            nameof(PasswordSectionTitle));

        OnPropertyChanged(
            nameof(PasswordSectionDescription));

        OnPropertyChanged(
            nameof(PasswordActionText));

        OnPropertyChanged(
            nameof(SecurityStatusText));

        OnPropertyChanged(
            nameof(LockedUntilText));
    }

    private static string NormalizeUsername(
        string? username)
    {
        return username?
            .Trim()
            .ToLowerInvariant()
            ?? string.Empty;
    }

    private static string GetRolePermissionDescription(
        string roleCode,
        string databaseDescription)
    {
        if (!string.IsNullOrWhiteSpace(
                databaseDescription))
        {
            return databaseDescription;
        }

        return roleCode switch
        {
            "ADMIN" =>
                "Toàn quyền hệ thống.",

            "HR" =>
                "Quản lý nghiệp vụ nhân sự.",

            "MANAGER" =>
                "Xem và xử lý dữ liệu của phòng hoặc cấp dưới.",

            "EMPLOYEE" =>
                "Truy cập dữ liệu cá nhân.",

            _ =>
                "Vai trò hệ thống."
        };
    }

    private static (
        string Text,
        Brush Foreground,
        Brush Background)
        GetStatusAppearance(
            bool isActive,
            bool isLocked)
    {
        if (!isActive)
        {
            return (
                "Vô hiệu hóa",
                CreateBrush("#B42318"),
                CreateBrush("#FEE4E2")
            );
        }

        if (isLocked)
        {
            return (
                "Đang bị khóa",
                CreateBrush("#B54708"),
                CreateBrush("#FEF0C7")
            );
        }

        return (
            "Hoạt động",
            CreateBrush("#027A48"),
            CreateBrush("#D1FADF")
        );
    }

    private static Brush CreateBrush(
        string color)
    {
        return new BrushConverter()
                   .ConvertFromString(
                       color) as Brush
               ?? Brushes.SteelBlue;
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

public sealed class AccountRowItem
{
    public long AccountId { get; init; }

    public long EmployeeId { get; init; }

    public string EmployeeCode { get; init; } =
        string.Empty;

    public string FullName { get; init; } =
        string.Empty;

    public string DepartmentName { get; init; } =
        string.Empty;

    public string EmployeeDisplayName { get; init; } =
        string.Empty;

    public string Username { get; init; } =
        string.Empty;

    public long RoleId { get; init; }

    public string RoleCode { get; init; } =
        string.Empty;

    public string RoleName { get; init; } =
        string.Empty;

    public bool TwoFactorEnabled { get; init; }

    public bool IsActive { get; init; }

    public int FailedLoginCount { get; init; }

    public DateTime? LockedUntil { get; init; }

    public DateTime? LastLoginAt { get; init; }

    public DateTime CreatedAt { get; init; }

    public bool IsLocked { get; init; }

    public string LastLoginText { get; init; } =
        string.Empty;

    public string StatusText { get; init; } =
        string.Empty;

    public Brush StatusForeground { get; init; } =
        Brushes.SteelBlue;

    public Brush StatusBackground { get; init; } =
        Brushes.Transparent;
}

public sealed record AccountEmployeeOption(
    long EmployeeId,
    string EmployeeCode,
    string FullName,
    string DepartmentName)
{
    public string DisplayName =>
        $"{EmployeeCode} - {FullName} ({DepartmentName})";
}

public sealed record AccountRoleOption(
    long? RoleId,
    string RoleCode,
    string RoleName,
    string Description,
    bool IsActive)
{
    public string DisplayName =>
        string.IsNullOrWhiteSpace(
            RoleCode)
            ? RoleName
            : $"{RoleCode} - {RoleName}"
              + (
                  IsActive
                      ? string.Empty
                      : " (Ngừng hoạt động)"
              );
}

public enum AccountStatusKind
{
    All,
    Active,
    Disabled,
    Locked,
    TwoFactor
}

public sealed record AccountStatusFilter(
    string DisplayName,
    AccountStatusKind Kind);

public sealed record AccountRoleSummary(
    string RoleCode,
    string RoleName,
    string Description,
    int AccountCount)
{
    public string DisplayName =>
        $"{RoleCode} - {RoleName}";

    public string AccountCountText =>
        $"{AccountCount:N0} tài khoản";
}