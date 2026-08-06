using Microsoft.EntityFrameworkCore;
using PM_QuanLyNhanSu.Models;
using PM_QuanLyNhanSu.Models.Reports;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace PM_QuanLyNhanSu.Services;

public sealed class DepartmentSalaryReportService
{
    public async Task<IReadOnlyList<DepartmentSalaryFilterOption>>
        LoadDepartmentOptionsAsync(
            QuanLyNhanSuContext context,
            DepartmentSalaryReportAccess access)
    {
        ArgumentNullException.ThrowIfNull(context);
        ValidateAccess(access);

        IQueryable<Department> query =
            context.Departments.AsNoTracking();

        query = access.RoleCode switch
        {
            "ADMIN" or "HR" =>
                query,

            "MANAGER" =>
                query.Where(department =>
                    department.ManagerEmployeeId ==
                        access.CurrentEmployeeId),

            _ =>
                query.Where(_ => false)
        };

        List<DepartmentSalaryFilterOption> departments =
            await query
                .OrderByDescending(department =>
                    department.IsActive)
                .ThenBy(department =>
                    department.DepartmentName)
                .Select(department =>
                    new DepartmentSalaryFilterOption(
                        department.DepartmentId,
                        department.DepartmentCode,
                        department.DepartmentName))
                .ToListAsync();

        string allText =
            access.IsManager
                ? "Tất cả phòng ban phụ trách"
                : "Tất cả phòng ban";

        return
        [
            new DepartmentSalaryFilterOption(
                null,
                string.Empty,
                allText),
            .. departments
        ];
    }

    public async Task<DepartmentSalaryReportResult>
        LoadSummaryAsync(
            QuanLyNhanSuContext context,
            DepartmentSalaryReportFilter filter,
            DepartmentSalaryReportAccess access)
    {
        ArgumentNullException.ThrowIfNull(context);
        ValidateFilter(filter, access);

        IQueryable<Salary> query =
            BuildScopedSalaryQuery(
                context,
                filter,
                access);

        List<DepartmentSalarySummaryRow> rows =
            await query
                .GroupBy(salary =>
                    new
                    {
                        salary.Employee.DepartmentId,
                        salary.Employee.DepartmentNavigation.DepartmentCode,
                        salary.Employee.DepartmentNavigation.DepartmentName
                    })
                .Select(group =>
                    new DepartmentSalarySummaryRow
                    {
                        DepartmentId =
                            group.Key.DepartmentId,

                        DepartmentCode =
                            group.Key.DepartmentCode,

                        DepartmentName =
                            group.Key.DepartmentName,

                        EmployeeCount =
                            group.Count(),

                        DraftCount =
                            group.Count(salary =>
                                salary.SalaryStatus ==
                                    "DRAFT"),

                        ApprovedCount =
                            group.Count(salary =>
                                salary.SalaryStatus ==
                                    "APPROVED"),

                        PaidCount =
                            group.Count(salary =>
                                salary.SalaryStatus ==
                                    "PAID"),

                        BasicSalary =
                            group.Sum(salary =>
                                salary.BasicSalary),

                        AllowanceAmount =
                            group.Sum(salary =>
                                salary.AllowanceAmount),

                        OvertimePay =
                            group.Sum(salary =>
                                salary.OvertimePay),

                        RewardAmount =
                            group.Sum(salary =>
                                salary.RewardAmount),

                        DisciplineDeduction =
                            group.Sum(salary =>
                                salary.DisciplineDeduction),

                        InsuranceDeduction =
                            group.Sum(salary =>
                                salary.InsuranceDeduction),

                        TaxDeduction =
                            group.Sum(salary =>
                                salary.TaxDeduction),

                        OtherDeduction =
                            group.Sum(salary =>
                                salary.OtherDeduction),

                        GrossSalary =
                            group.Sum(salary =>
                                salary.GrossSalary ?? 0m),

                        NetSalary =
                            group.Sum(salary =>
                                salary.NetSalary ?? 0m)
                    })
                .OrderBy(row =>
                    row.DepartmentName)
                .ToListAsync();

        return new DepartmentSalaryReportResult
        {
            Departments =
                rows,

            DepartmentCount =
                rows.Count,

            EmployeeCount =
                rows.Sum(row =>
                    row.EmployeeCount),

            DraftCount =
                rows.Sum(row =>
                    row.DraftCount),

            ApprovedCount =
                rows.Sum(row =>
                    row.ApprovedCount),

            PaidCount =
                rows.Sum(row =>
                    row.PaidCount),

            TotalBasicSalary =
                rows.Sum(row =>
                    row.BasicSalary),

            TotalAllowance =
                rows.Sum(row =>
                    row.AllowanceAmount),

            TotalOvertimePay =
                rows.Sum(row =>
                    row.OvertimePay),

            TotalReward =
                rows.Sum(row =>
                    row.RewardAmount),

            TotalGrossSalary =
                rows.Sum(row =>
                    row.GrossSalary),

            TotalDeduction =
                rows.Sum(row =>
                    row.TotalDeduction),

            TotalNetSalary =
                rows.Sum(row =>
                    row.NetSalary)
        };
    }

    public async Task<IReadOnlyList<DepartmentSalaryEmployeeRow>>
        LoadEmployeeDetailsAsync(
            QuanLyNhanSuContext context,
            DepartmentSalaryReportFilter filter,
            DepartmentSalaryReportAccess access,
            long departmentId)
    {
        ArgumentNullException.ThrowIfNull(context);
        ValidateFilter(filter, access);

        if (!access.CanViewEmployeeDetails)
        {
            throw new UnauthorizedAccessException(
                "MANAGER không được xem chi tiết lương từng nhân viên.");
        }

        if (departmentId <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(departmentId),
                "Phòng ban không hợp lệ.");
        }

        IQueryable<Salary> query =
            BuildScopedSalaryQuery(
                context,
                filter with
                {
                    DepartmentId =
                        departmentId
                },
                access);

        return await query
            .OrderBy(salary =>
                salary.Employee.FullName)
            .Select(salary =>
                new DepartmentSalaryEmployeeRow
                {
                    SalaryId =
                        salary.SalaryId,

                    EmployeeId =
                        salary.EmployeeId,

                    EmployeeCode =
                        salary.Employee.EmployeeCode,

                    EmployeeFullName =
                        salary.Employee.FullName,

                    PositionName =
                        salary.Employee.Position.PositionName,

                    StandardWorkDays =
                        salary.StandardWorkDays,

                    ActualWorkDays =
                        salary.ActualWorkDays,

                    PaidLeaveDays =
                        salary.PaidLeaveDays,

                    BasicSalary =
                        salary.BasicSalary,

                    AllowanceAmount =
                        salary.AllowanceAmount,

                    OvertimePay =
                        salary.OvertimePay,

                    RewardAmount =
                        salary.RewardAmount,

                    DisciplineDeduction =
                        salary.DisciplineDeduction,

                    InsuranceDeduction =
                        salary.InsuranceDeduction,

                    TaxDeduction =
                        salary.TaxDeduction,

                    OtherDeduction =
                        salary.OtherDeduction,

                    GrossSalary =
                        salary.GrossSalary ?? 0m,

                    NetSalary =
                        salary.NetSalary ?? 0m,

                    SalaryStatus =
                        salary.SalaryStatus,

                    PaymentMethod =
                        salary.PaymentMethod,

                    PaymentDate =
                        salary.PaymentDate
                })
            .ToListAsync();
    }

    private static IQueryable<Salary>
        BuildScopedSalaryQuery(
            QuanLyNhanSuContext context,
            DepartmentSalaryReportFilter filter,
            DepartmentSalaryReportAccess access)
    {
        DateOnly salaryPeriod =
            new(
                filter.SalaryPeriod.Year,
                filter.SalaryPeriod.Month,
                1);

        IQueryable<Salary> query =
            context.Salaries
                .AsNoTracking()
                .Where(salary =>
                    salary.SalaryPeriod ==
                        salaryPeriod);

        query =
            filter.IncludeDraft
                ? query.Where(salary =>
                    salary.SalaryStatus ==
                        "DRAFT"
                    || salary.SalaryStatus ==
                        "APPROVED"
                    || salary.SalaryStatus ==
                        "PAID")
                : query.Where(salary =>
                    salary.SalaryStatus ==
                        "APPROVED"
                    || salary.SalaryStatus ==
                        "PAID");

        query = access.RoleCode switch
        {
            "ADMIN" or "HR" =>
                query,

            "MANAGER" =>
                query.Where(salary =>
                    salary.Employee
                        .DepartmentNavigation
                        .ManagerEmployeeId ==
                            access.CurrentEmployeeId),

            _ =>
                query.Where(_ => false)
        };

        if (filter.DepartmentId.HasValue)
        {
            long departmentId =
                filter.DepartmentId.Value;

            query = query.Where(salary =>
                salary.Employee.DepartmentId ==
                    departmentId);
        }

        return query;
    }

    private static void ValidateFilter(
        DepartmentSalaryReportFilter filter,
        DepartmentSalaryReportAccess access)
    {
        ValidateAccess(access);

        if (filter.SalaryPeriod == default)
        {
            throw new InvalidOperationException(
                "Kỳ lương không hợp lệ.");
        }

        if (filter.DepartmentId.HasValue
            && filter.DepartmentId.Value <= 0)
        {
            throw new InvalidOperationException(
                "Phòng ban được chọn không hợp lệ.");
        }

        if (filter.IncludeDraft
            && !access.CanIncludeDraft)
        {
            throw new UnauthorizedAccessException(
                "Chỉ ADMIN và HR được xem bảng lương DRAFT.");
        }
    }

    private static void ValidateAccess(
        DepartmentSalaryReportAccess access)
    {
        if (access.RoleCode
            is not ("ADMIN" or "HR" or "MANAGER"))
        {
            throw new UnauthorizedAccessException(
                "Chỉ ADMIN, HR và MANAGER được truy cập thống kê lương theo phòng ban.");
        }

        if (access.CurrentEmployeeId <= 0)
        {
            throw new InvalidOperationException(
                "Không xác định được nhân viên đang đăng nhập.");
        }
    }
}