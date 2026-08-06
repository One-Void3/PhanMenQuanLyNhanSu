namespace PM_QuanLyNhanSu.Services;

public enum LoginStatus
{
    Success,
    InvalidCredentials,
    Disabled,
    Locked
}

public sealed class LoginResult
{
    public LoginStatus Status { get; init; }

    public string Message { get; init; } = string.Empty;

    public int RemainingAttempts { get; init; }

    public DateTime? LockedUntil { get; init; }

    // Toàn bộ những dữ liệu dưới đây được lấy từ PostgreSQL.
    public long AccountId { get; init; }

    public long EmployeeId { get; init; }

    public string Username { get; init; } = string.Empty;

    public string FullName { get; init; } = string.Empty;

    public string RoleCode { get; init; } = string.Empty;

    public long DepartmentId { get; init; }

    public string DepartmentName { get; init; } = string.Empty;

    public bool IsSuccess =>
        Status == LoginStatus.Success;
}