using Microsoft.EntityFrameworkCore;

using PM_QuanLyNhanSu.Services;

namespace PM_QuanLyNhanSu.Services;

public sealed class AuthenticationService
{
    private const int MaxFailedLoginAttempts = 3;

    private static readonly TimeSpan LockDuration =
        TimeSpan.FromMinutes(15);

    public async Task<LoginResult> LoginAsync(
        string username,
        string password)
    {
        string normalizedUsername =
            username.Trim().ToLowerInvariant();

        await using var context =
            App.CreateDbContext();

        /*
         * Truy vấn đồng thời:
         * account
         * approle
         * employee
         * department
         */
        var account = await context.Accounts
            .Include(item => item.Role)
            .Include(item => item.Employee)
                .ThenInclude(employee =>
                    employee.DepartmentNavigation)
            .SingleOrDefaultAsync(item =>
                item.Username == normalizedUsername);

        /*
         * Không nói rõ tài khoản có tồn tại hay không,
         * tránh tiết lộ username hợp lệ.
         */
        if (account is null)
        {
            return new LoginResult
            {
                Status = LoginStatus.InvalidCredentials,
                Message =
                    "Tên đăng nhập hoặc mật khẩu không chính xác."
            };
        }

        if (!account.IsActive)
        {
            return new LoginResult
            {
                Status = LoginStatus.Disabled,
                Message =
                    "Tài khoản đã bị vô hiệu hóa. " +
                    "Vui lòng liên hệ quản trị viên."
            };
        }

        if (!account.Role.IsActive)
        {
            return new LoginResult
            {
                Status = LoginStatus.Disabled,
                Message =
                    "Vai trò của tài khoản hiện không hoạt động."
            };
        }

        DateTime utcNow = DateTime.UtcNow;

        /*
         * Tài khoản vẫn còn trong thời gian bị khóa.
         */
        if (account.LockedUntil.HasValue
            && account.LockedUntil.Value > utcNow)
        {
            return new LoginResult
            {
                Status = LoginStatus.Locked,
                LockedUntil = account.LockedUntil,
                Message =
                    "Tài khoản đang bị khóa tạm thời."
            };
        }

        /*
         * Đã hết thời gian khóa thì cho phép thử lại.
         */
        if (account.LockedUntil.HasValue
            && account.LockedUntil.Value <= utcNow)
        {
            account.LockedUntil = null;
            account.FailedLoginCount = 0;
        }

        PasswordVerificationResult verification =
    AccountPasswordHasher.Verify(
        password,
        account.PasswordHash);

        if (!verification.IsValid)
        {
            account.FailedLoginCount++;

            int remainingAttempts =
                Math.Max(
                    0,
                    MaxFailedLoginAttempts
                    - account.FailedLoginCount);

            if (account.FailedLoginCount
                >= MaxFailedLoginAttempts)
            {
                account.LockedUntil =
                    utcNow.Add(LockDuration);

                await context.SaveChangesAsync();

                return new LoginResult
                {
                    Status = LoginStatus.Locked,
                    RemainingAttempts = 0,
                    LockedUntil = account.LockedUntil,
                    Message =
                        "Tài khoản đã bị khóa tạm thời " +
                        "do đăng nhập sai quá nhiều lần."
                };
            }

            await context.SaveChangesAsync();

            return new LoginResult
            {
                Status = LoginStatus.InvalidCredentials,
                RemainingAttempts = remainingAttempts,
                Message =
                    "Tên đăng nhập hoặc mật khẩu không chính xác."
            };
        }

        /*
         * Mật khẩu seed cũ đang là chuỗi thuần.
         * Sau lần đăng nhập đúng đầu tiên,
         * chuyển nó sang PBKDF2.
         */
        if (verification.NeedsRehash)
        {
            account.PasswordHash =
                AccountPasswordHasher.Hash(password);
        }

        account.FailedLoginCount = 0;
        account.LockedUntil = null;
        account.LastLoginAt = utcNow;

        await context.SaveChangesAsync();

        return new LoginResult
        {
            Status = LoginStatus.Success,

            AccountId = account.AccountId,
            EmployeeId = account.EmployeeId,
            Username = account.Username,

            FullName =
                account.Employee.FullName,

            RoleCode =
                account.Role.RoleCode,

            DepartmentId =
                account.Employee.DepartmentId,

            DepartmentName =
                account.Employee
                    .DepartmentNavigation
                    .DepartmentName,

            Message = "Đăng nhập thành công."
        };
    }

    
}