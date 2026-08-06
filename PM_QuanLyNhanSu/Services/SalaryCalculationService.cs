using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using PM_QuanLyNhanSu.Models;

namespace PM_QuanLyNhanSu.Services;

public sealed class SalaryCalculationService
{
    public const int StandardMinutesPerWorkDay = 480;
    public const decimal OvertimeRateMultiplier = 1.5m;

    public async Task<SalaryGenerationResult> GeneratePeriodAsync(
        QuanLyNhanSuContext context,
        DateOnly salaryPeriod,
        long? departmentId,
        decimal standardWorkDays,
        decimal defaultAllowance,
        decimal defaultInsuranceDeduction,
        decimal defaultTaxDeduction,
        decimal defaultOtherDeduction)
    {
        ValidatePeriodInput(
            salaryPeriod,
            standardWorkDays,
            defaultAllowance,
            defaultInsuranceDeduction,
            defaultTaxDeduction,
            defaultOtherDeduction);

        DateOnly monthStart = FirstDayOfMonth(salaryPeriod);
        DateOnly monthEnd = monthStart.AddMonths(1).AddDays(-1);

        IQueryable<Employee> employeeQuery = context.Employees
            .AsNoTracking()
            .Where(employee =>
                employee.HireDate <= monthEnd
                && (employee.TerminationDate == null
                    || employee.TerminationDate >= monthStart));

        if (departmentId.HasValue)
        {
            long selectedDepartmentId = departmentId.Value;
            employeeQuery = employeeQuery.Where(employee =>
                employee.DepartmentId == selectedDepartmentId);
        }

        List<SalaryEmployeeCandidate> employees = await employeeQuery
            .OrderBy(employee => employee.FullName)
            .Select(employee => new SalaryEmployeeCandidate(
                employee.EmployeeId,
                employee.EmployeeCode,
                employee.FullName,
                employee.DepartmentId,
                employee.DepartmentNavigation.DepartmentName))
            .ToListAsync();

        if (employees.Count == 0)
        {
            return new SalaryGenerationResult(
                0,
                0,
                ["Không có nhân viên phù hợp với kỳ lương và phòng ban đã chọn."],
                0m);
        }

        long[] employeeIds = employees
            .Select(employee => employee.EmployeeId)
            .ToArray();

        HashSet<long> existingEmployeeIds = (await context.Salaries
                .AsNoTracking()
                .Where(salary =>
                    salary.SalaryPeriod == monthStart
                    && employeeIds.Contains(salary.EmployeeId))
                .Select(salary => salary.EmployeeId)
                .ToListAsync())
            .ToHashSet();

        List<ContractSnapshot> contracts = await context.Contracts
            .AsNoTracking()
            .Where(contract =>
                employeeIds.Contains(contract.EmployeeId)
                && (contract.ContractStatus == "ACTIVE"
                    || contract.ContractStatus == "EXPIRED"
                    || contract.ContractStatus == "TERMINATED")
                && contract.StartDate <= monthEnd
                && (contract.EndDate == null
                    || contract.EndDate >= monthStart)
                && (contract.TerminationDate == null
                    || contract.TerminationDate >= monthStart))
            .OrderByDescending(contract => contract.StartDate)
            .Select(contract => new ContractSnapshot(
                contract.ContractId,
                contract.EmployeeId,
                contract.ContractType,
                contract.StartDate,
                contract.EndDate,
                contract.TerminationDate,
                contract.BasicSalary,
                contract.ProbationSalaryRate))
            .ToListAsync();

        List<AttendanceSnapshot> attendances = await context.Attendances
            .AsNoTracking()
            .Where(attendance =>
                employeeIds.Contains(attendance.EmployeeId)
                && attendance.WorkDate >= monthStart
                && attendance.WorkDate <= monthEnd)
            .Select(attendance => new AttendanceSnapshot(
                attendance.EmployeeId,
                attendance.WorkDate,
                attendance.AttendanceStatus,
                attendance.OvertimeMinutes))
            .ToListAsync();

        List<LeaveSnapshot> paidLeaves = await context.Leaverequests
            .AsNoTracking()
            .Where(request =>
                employeeIds.Contains(request.EmployeeId)
                && request.LeaveRequestStatus == "APPROVED"
                && request.LeaveType == "ANNUAL"
                && request.StartDate <= monthEnd
                && request.EndDate >= monthStart)
            .Select(request => new LeaveSnapshot(
                request.EmployeeId,
                request.StartDate,
                request.EndDate,
                request.RequestedDays,
                request.ApprovedDays))
            .ToListAsync();

        List<string> skipped = [];
        List<Salary> salariesToAdd = [];

        foreach (SalaryEmployeeCandidate employee in employees)
        {
            if (existingEmployeeIds.Contains(employee.EmployeeId))
            {
                skipped.Add(
                    $"{employee.EmployeeCode} - {employee.FullName}: đã có bảng lương kỳ {monthStart:MM/yyyy}.");
                continue;
            }

            ContractSnapshot? contract = contracts
                .Where(item => item.EmployeeId == employee.EmployeeId)
                .OrderByDescending(item => item.StartDate)
                .FirstOrDefault();

            if (contract is null)
            {
                skipped.Add(
                    $"{employee.EmployeeCode} - {employee.FullName}: không có hợp đồng hiệu lực giao với kỳ lương.");
                continue;
            }

            SalaryCalculatedInputs inputs = CalculateInputs(
                employee.EmployeeId,
                monthStart,
                standardWorkDays,
                contract,
                attendances,
                paidLeaves);

            Salary salary = new()
            {
                EmployeeId = employee.EmployeeId,
                SalaryPeriod = monthStart,
                StandardWorkDays = standardWorkDays,
                ActualWorkDays = inputs.ActualWorkDays,
                PaidLeaveDays = inputs.PaidLeaveDays,
                BasicSalary = inputs.EffectiveBasicSalary,
                AllowanceAmount = defaultAllowance,
                OvertimePay = inputs.OvertimePay,
                RewardAmount = 0m,
                DisciplineDeduction = 0m,
                InsuranceDeduction = defaultInsuranceDeduction,
                TaxDeduction = defaultTaxDeduction,
                OtherDeduction = defaultOtherDeduction,
                ApprovedBy = null,
                ApprovedAt = null,
                PaymentMethod = null!,
                PaymentReference = null!,
                SalaryStatus = "DRAFT",
                PaymentDate = null,
                Note = BuildGenerationNote(inputs)
            };

            ValidateFinancialValues(salary);
            salariesToAdd.Add(salary);
        }

        if (salariesToAdd.Count == 0)
        {
            return new SalaryGenerationResult(
                0,
                skipped.Count,
                skipped,
                0m);
        }

        await using IDbContextTransaction transaction =
            await context.Database.BeginTransactionAsync();

        try
        {
            context.Salaries.AddRange(salariesToAdd);
            await context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }

        decimal totalEstimatedNet = salariesToAdd.Sum(CalculateNetPreview);

        return new SalaryGenerationResult(
            salariesToAdd.Count,
            skipped.Count,
            skipped,
            totalEstimatedNet);
    }

    public async Task<SalaryRecalculationResult> RecalculateDraftAsync(
        QuanLyNhanSuContext context,
        Salary salary)
    {
        if (salary.SalaryStatus != "DRAFT")
        {
            throw new InvalidOperationException(
                "Chỉ bảng lương DRAFT mới được tính lại từ dữ liệu nguồn.");
        }

        DateOnly monthStart = FirstDayOfMonth(salary.SalaryPeriod);
        DateOnly monthEnd = monthStart.AddMonths(1).AddDays(-1);

        ContractSnapshot? contract = await context.Contracts
            .AsNoTracking()
            .Where(item =>
                item.EmployeeId == salary.EmployeeId
                && (item.ContractStatus == "ACTIVE"
                    || item.ContractStatus == "EXPIRED"
                    || item.ContractStatus == "TERMINATED")
                && item.StartDate <= monthEnd
                && (item.EndDate == null || item.EndDate >= monthStart)
                && (item.TerminationDate == null || item.TerminationDate >= monthStart))
            .OrderByDescending(item => item.StartDate)
            .Select(item => new ContractSnapshot(
                item.ContractId,
                item.EmployeeId,
                item.ContractType,
                item.StartDate,
                item.EndDate,
                item.TerminationDate,
                item.BasicSalary,
                item.ProbationSalaryRate))
            .FirstOrDefaultAsync();

        if (contract is null)
        {
            throw new InvalidOperationException(
                "Không tìm thấy hợp đồng hiệu lực giao với kỳ lương.");
        }

        List<AttendanceSnapshot> attendances = await context.Attendances
            .AsNoTracking()
            .Where(attendance =>
                attendance.EmployeeId == salary.EmployeeId
                && attendance.WorkDate >= monthStart
                && attendance.WorkDate <= monthEnd)
            .Select(attendance => new AttendanceSnapshot(
                attendance.EmployeeId,
                attendance.WorkDate,
                attendance.AttendanceStatus,
                attendance.OvertimeMinutes))
            .ToListAsync();

        List<LeaveSnapshot> paidLeaves = await context.Leaverequests
            .AsNoTracking()
            .Where(request =>
                request.EmployeeId == salary.EmployeeId
                && request.LeaveRequestStatus == "APPROVED"
                && request.LeaveType == "ANNUAL"
                && request.StartDate <= monthEnd
                && request.EndDate >= monthStart)
            .Select(request => new LeaveSnapshot(
                request.EmployeeId,
                request.StartDate,
                request.EndDate,
                request.RequestedDays,
                request.ApprovedDays))
            .ToListAsync();

        SalaryCalculatedInputs inputs = CalculateInputs(
            salary.EmployeeId,
            monthStart,
            salary.StandardWorkDays,
            contract,
            attendances,
            paidLeaves);

        salary.SalaryPeriod = monthStart;
        salary.ActualWorkDays = inputs.ActualWorkDays;
        salary.PaidLeaveDays = inputs.PaidLeaveDays;
        salary.BasicSalary = inputs.EffectiveBasicSalary;
        salary.OvertimePay = inputs.OvertimePay;
        salary.Note = BuildGenerationNote(inputs);

        ValidateFinancialValues(salary);
        await context.SaveChangesAsync();

        return new SalaryRecalculationResult(
            inputs,
            CalculateGrossPreview(salary),
            CalculateNetPreview(salary));
    }

    public static decimal CalculateGrossPreview(Salary salary)
    {
        if (salary.StandardWorkDays <= 0)
        {
            return 0m;
        }

        decimal salaryByWorkDays = Math.Round(
            salary.BasicSalary
            * (salary.ActualWorkDays + salary.PaidLeaveDays)
            / salary.StandardWorkDays,
            2,
            MidpointRounding.AwayFromZero);

        return salaryByWorkDays
               + salary.AllowanceAmount
               + salary.OvertimePay
               + salary.RewardAmount;
    }

    public static decimal CalculateNetPreview(Salary salary)
    {
        return CalculateGrossPreview(salary)
               - salary.DisciplineDeduction
               - salary.InsuranceDeduction
               - salary.TaxDeduction
               - salary.OtherDeduction;
    }

    public static void ValidateFinancialValues(Salary salary)
    {
        if (salary.SalaryPeriod.Day != 1)
        {
            throw new InvalidOperationException(
                "Kỳ lương phải là ngày đầu tiên của tháng.");
        }

        if (salary.StandardWorkDays <= 0 || salary.StandardWorkDays > 31)
        {
            throw new InvalidOperationException(
                "Số ngày công chuẩn phải lớn hơn 0 và không vượt quá 31.");
        }

        if (salary.ActualWorkDays < 0 || salary.PaidLeaveDays < 0)
        {
            throw new InvalidOperationException(
                "Ngày công thực tế và ngày nghỉ hưởng lương không được âm.");
        }

        if (salary.ActualWorkDays + salary.PaidLeaveDays > salary.StandardWorkDays)
        {
            throw new InvalidOperationException(
                "Tổng ngày công thực tế và ngày nghỉ hưởng lương không được vượt ngày công chuẩn.");
        }

        decimal[] nonnegativeValues =
        [
            salary.BasicSalary,
            salary.AllowanceAmount,
            salary.OvertimePay,
            salary.RewardAmount,
            salary.DisciplineDeduction,
            salary.InsuranceDeduction,
            salary.TaxDeduction,
            salary.OtherDeduction
        ];

        if (nonnegativeValues.Any(value => value < 0))
        {
            throw new InvalidOperationException(
                "Các khoản tiền trong bảng lương không được âm.");
        }

        if (CalculateNetPreview(salary) < 0)
        {
            throw new InvalidOperationException(
                "Tổng khấu trừ không được lớn hơn tổng thu nhập.");
        }
    }

    private static SalaryCalculatedInputs CalculateInputs(
        long employeeId,
        DateOnly monthStart,
        decimal standardWorkDays,
        ContractSnapshot contract,
        IReadOnlyCollection<AttendanceSnapshot> attendances,
        IReadOnlyCollection<LeaveSnapshot> paidLeaves)
    {
        DateOnly monthEnd = monthStart.AddMonths(1).AddDays(-1);

        List<AttendanceSnapshot> employeeAttendances = attendances
            .Where(attendance => attendance.EmployeeId == employeeId)
            .ToList();

        decimal actualWorkDays = employeeAttendances.Count(attendance =>
            attendance.AttendanceStatus is "PRESENT" or "LATE" or "REMOTE");

        int overtimeMinutes = employeeAttendances.Sum(attendance =>
            attendance.OvertimeMinutes);

        decimal paidLeaveDays = paidLeaves
            .Where(leave => leave.EmployeeId == employeeId)
            .Sum(leave => AllocateApprovedDaysToMonth(
                leave,
                monthStart,
                monthEnd));

        actualWorkDays = Math.Min(actualWorkDays, standardWorkDays);
        paidLeaveDays = Math.Min(
            paidLeaveDays,
            Math.Max(0m, standardWorkDays - actualWorkDays));

        decimal effectiveBasicSalary = contract.BasicSalary;

        if (contract.ContractType == "PROBATION"
            && contract.ProbationSalaryRate.HasValue)
        {
            effectiveBasicSalary = Math.Round(
                contract.BasicSalary
                * contract.ProbationSalaryRate.Value
                / 100m,
                2,
                MidpointRounding.AwayFromZero);
        }

        decimal hourlyRate = effectiveBasicSalary
                             / standardWorkDays
                             / (StandardMinutesPerWorkDay / 60m);

        decimal overtimePay = Math.Round(
            hourlyRate
            * (overtimeMinutes / 60m)
            * OvertimeRateMultiplier,
            2,
            MidpointRounding.AwayFromZero);

        return new SalaryCalculatedInputs(
            actualWorkDays,
            paidLeaveDays,
            overtimeMinutes,
            effectiveBasicSalary,
            overtimePay,
            contract.ContractId,
            contract.ContractType);
    }

    private static decimal AllocateApprovedDaysToMonth(
        LeaveSnapshot leave,
        DateOnly monthStart,
        DateOnly monthEnd)
    {
        if (!leave.ApprovedDays.HasValue || leave.ApprovedDays.Value <= 0)
        {
            return 0m;
        }

        DateOnly overlapStart = leave.StartDate > monthStart
            ? leave.StartDate
            : monthStart;

        DateOnly overlapEnd = leave.EndDate < monthEnd
            ? leave.EndDate
            : monthEnd;

        if (overlapEnd < overlapStart)
        {
            return 0m;
        }

        int totalCalendarDays = leave.EndDate.DayNumber
                                - leave.StartDate.DayNumber
                                + 1;

        int overlapCalendarDays = overlapEnd.DayNumber
                                  - overlapStart.DayNumber
                                  + 1;

        if (totalCalendarDays <= 0)
        {
            return 0m;
        }

        decimal allocated = leave.ApprovedDays.Value
                            * overlapCalendarDays
                            / totalCalendarDays;

        return Math.Round(
            allocated,
            2,
            MidpointRounding.AwayFromZero);
    }

    private static string BuildGenerationNote(
        SalaryCalculatedInputs inputs)
    {
        return "Tạo từ dữ liệu hợp đồng/chấm công/nghỉ phép. "
               + $"Hợp đồng #{inputs.ContractId}; "
               + $"loại {inputs.ContractType}; "
               + $"tăng ca {inputs.OvertimeMinutes:N0} phút; "
               + $"hệ số tăng ca {OvertimeRateMultiplier:0.##}.";
    }

    private static DateOnly FirstDayOfMonth(DateOnly value) =>
        new(value.Year, value.Month, 1);

    private static void ValidatePeriodInput(
        DateOnly salaryPeriod,
        decimal standardWorkDays,
        params decimal[] amounts)
    {
        if (salaryPeriod.Day != 1)
        {
            throw new InvalidOperationException(
                "Kỳ lương phải được chuẩn hóa về ngày đầu tháng.");
        }

        if (standardWorkDays <= 0 || standardWorkDays > 31)
        {
            throw new InvalidOperationException(
                "Ngày công chuẩn phải lớn hơn 0 và không vượt 31.");
        }

        if (amounts.Any(amount => amount < 0))
        {
            throw new InvalidOperationException(
                "Các giá trị mặc định không được âm.");
        }
    }
}

public sealed record SalaryGenerationResult(
    int CreatedCount,
    int SkippedCount,
    IReadOnlyList<string> SkippedMessages,
    decimal EstimatedNetTotal);

public sealed record SalaryRecalculationResult(
    SalaryCalculatedInputs Inputs,
    decimal GrossPreview,
    decimal NetPreview);

public sealed record SalaryCalculatedInputs(
    decimal ActualWorkDays,
    decimal PaidLeaveDays,
    int OvertimeMinutes,
    decimal EffectiveBasicSalary,
    decimal OvertimePay,
    long ContractId,
    string ContractType);

internal sealed record SalaryEmployeeCandidate(
    long EmployeeId,
    string EmployeeCode,
    string FullName,
    long DepartmentId,
    string DepartmentName);

internal sealed record ContractSnapshot(
    long ContractId,
    long EmployeeId,
    string ContractType,
    DateOnly StartDate,
    DateOnly? EndDate,
    DateOnly? TerminationDate,
    decimal BasicSalary,
    decimal? ProbationSalaryRate);

internal sealed record AttendanceSnapshot(
    long EmployeeId,
    DateOnly WorkDate,
    string AttendanceStatus,
    int OvertimeMinutes);

internal sealed record LeaveSnapshot(
    long EmployeeId,
    DateOnly StartDate,
    DateOnly EndDate,
    decimal RequestedDays,
    decimal? ApprovedDays);