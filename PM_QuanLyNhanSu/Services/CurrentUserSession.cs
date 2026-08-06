namespace PM_QuanLyNhanSu.Services;

public sealed class CurrentUserSession
{
    public long AccountId { get; private set; }

    public long EmployeeId { get; private set; }

    public string Username { get; private set; }
        = string.Empty;

    public string FullName { get; private set; }
        = string.Empty;

    public string RoleCode { get; private set; }
        = string.Empty;

    public long DepartmentId { get; private set; }

    public string DepartmentName { get; private set; }
        = string.Empty;

    public bool IsAuthenticated { get; private set; }

    public void SetUser(
        long accountId,
        long employeeId,
        string username,
        string fullName,
        string roleCode,
        long departmentId,
        string departmentName)
    {
        AccountId = accountId;
        EmployeeId = employeeId;
        Username = username;
        FullName = fullName;
        RoleCode = roleCode;
        DepartmentId = departmentId;
        DepartmentName = departmentName;

        IsAuthenticated = true;
    }

    public void Clear()
    {
        AccountId = 0;
        EmployeeId = 0;
        Username = string.Empty;
        FullName = string.Empty;
        RoleCode = string.Empty;
        DepartmentId = 0;
        DepartmentName = string.Empty;

        IsAuthenticated = false;
    }
}