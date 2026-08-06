using System;
using System.Collections.Generic;
using System.Globalization;

namespace PM_QuanLyNhanSu.Models.Reports;

public sealed record DepartmentSalaryReportAccess(
    string RoleCode,
    long CurrentEmployeeId)
{
    public bool CanViewEmployeeDetails =>
        RoleCode is "ADMIN" or "HR";

    public bool CanIncludeDraft =>
        RoleCode is "ADMIN" or "HR";

    public bool IsManager =>
        RoleCode == "MANAGER";
}

public sealed record DepartmentSalaryReportFilter(
    DateOnly SalaryPeriod,
    long? DepartmentId,
    bool IncludeDraft);

public sealed record DepartmentSalaryFilterOption(
    long? DepartmentId,
    string DepartmentCode,
    string DepartmentName)
{
    public string DisplayName =>
        DepartmentId.HasValue
            ? $"{DepartmentCode} - {DepartmentName}"
            : DepartmentName;
}

public sealed class DepartmentSalaryReportResult
{
    public IReadOnlyList<DepartmentSalarySummaryRow> Departments { get; init; } =
        [];

    public int DepartmentCount { get; init; }

    public int EmployeeCount { get; init; }

    public int DraftCount { get; init; }

    public int ApprovedCount { get; init; }

    public int PaidCount { get; init; }

    public decimal TotalBasicSalary { get; init; }

    public decimal TotalAllowance { get; init; }

    public decimal TotalOvertimePay { get; init; }

    public decimal TotalReward { get; init; }

    public decimal TotalGrossSalary { get; init; }

    public decimal TotalDeduction { get; init; }

    public decimal TotalNetSalary { get; init; }
}

public sealed class DepartmentSalarySummaryRow
{
    public long DepartmentId { get; init; }

    public string DepartmentCode { get; init; } =
        string.Empty;

    public string DepartmentName { get; init; } =
        string.Empty;

    public int EmployeeCount { get; init; }

    public int DraftCount { get; init; }

    public int ApprovedCount { get; init; }

    public int PaidCount { get; init; }

    public decimal BasicSalary { get; init; }

    public decimal AllowanceAmount { get; init; }

    public decimal OvertimePay { get; init; }

    public decimal RewardAmount { get; init; }

    public decimal DisciplineDeduction { get; init; }

    public decimal InsuranceDeduction { get; init; }

    public decimal TaxDeduction { get; init; }

    public decimal OtherDeduction { get; init; }

    public decimal GrossSalary { get; init; }

    public decimal NetSalary { get; init; }

    public decimal TotalDeduction =>
        DisciplineDeduction
        + InsuranceDeduction
        + TaxDeduction
        + OtherDeduction;

    public string EmployeeCountText =>
        EmployeeCount.ToString("N0");

    public string BasicSalaryText =>
        FormatMoney(BasicSalary);

    public string AllowanceAmountText =>
        FormatMoney(AllowanceAmount);

    public string OvertimePayText =>
        FormatMoney(OvertimePay);

    public string RewardAmountText =>
        FormatMoney(RewardAmount);

    public string GrossSalaryText =>
        FormatMoney(GrossSalary);

    public string TotalDeductionText =>
        FormatMoney(TotalDeduction);

    public string NetSalaryText =>
        FormatMoney(NetSalary);

    public string StatusCountText =>
        $"DRAFT {DraftCount:N0} · APPROVED {ApprovedCount:N0} · PAID {PaidCount:N0}";

    private static string FormatMoney(decimal value) =>
        $"{value:N0} đ";
}

public sealed class DepartmentSalaryEmployeeRow
{
    public long SalaryId { get; init; }

    public long EmployeeId { get; init; }

    public string EmployeeCode { get; init; } =
        string.Empty;

    public string EmployeeFullName { get; init; } =
        string.Empty;

    public string PositionName { get; init; } =
        string.Empty;

    public decimal StandardWorkDays { get; init; }

    public decimal ActualWorkDays { get; init; }

    public decimal PaidLeaveDays { get; init; }

    public decimal BasicSalary { get; init; }

    public decimal AllowanceAmount { get; init; }

    public decimal OvertimePay { get; init; }

    public decimal RewardAmount { get; init; }

    public decimal DisciplineDeduction { get; init; }

    public decimal InsuranceDeduction { get; init; }

    public decimal TaxDeduction { get; init; }

    public decimal OtherDeduction { get; init; }

    public decimal GrossSalary { get; init; }

    public decimal NetSalary { get; init; }

    public string SalaryStatus { get; init; } =
        string.Empty;

    public string? PaymentMethod { get; init; }

    public DateOnly? PaymentDate { get; init; }

    public string EmployeeDisplayName =>
        $"{EmployeeCode} - {EmployeeFullName}";

    public string WorkDaysText =>
        $"{ActualWorkDays:0.##} + {PaidLeaveDays:0.##} / {StandardWorkDays:0.##}";

    public decimal TotalDeduction =>
        DisciplineDeduction
        + InsuranceDeduction
        + TaxDeduction
        + OtherDeduction;

    public string BasicSalaryText =>
        FormatMoney(BasicSalary);

    public string AllowanceAmountText =>
        FormatMoney(AllowanceAmount);

    public string OvertimePayText =>
        FormatMoney(OvertimePay);

    public string RewardAmountText =>
        FormatMoney(RewardAmount);

    public string GrossSalaryText =>
        FormatMoney(GrossSalary);

    public string TotalDeductionText =>
        FormatMoney(TotalDeduction);

    public string NetSalaryText =>
        FormatMoney(NetSalary);

    public string StatusText =>
        SalaryStatus switch
        {
            "DRAFT" => "Bản nháp",
            "APPROVED" => "Đã duyệt",
            "PAID" => "Đã thanh toán",
            _ => SalaryStatus
        };

    public string PaymentText =>
        SalaryStatus != "PAID"
            ? "Chưa thanh toán"
            : PaymentMethod switch
            {
                "CASH" => $"Tiền mặt · {FormatDate(PaymentDate)}",
                "BANK_TRANSFER" => $"Chuyển khoản · {FormatDate(PaymentDate)}",
                _ => FormatDate(PaymentDate)
            };

    private static string FormatDate(DateOnly? value) =>
        value.HasValue
            ? value.Value.ToString(
                "dd/MM/yyyy",
                CultureInfo.CurrentCulture)
            : "--";

    private static string FormatMoney(decimal value) =>
        $"{value:N0} đ";
}