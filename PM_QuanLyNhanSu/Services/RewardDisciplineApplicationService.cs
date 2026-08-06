using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using PM_QuanLyNhanSu.Models;
using System.Data;

namespace PM_QuanLyNhanSu.Services;

public sealed class RewardDisciplineApplicationService
{
    public async Task<RewardDisciplineApplyResult> ApplyToSalaryAsync(
        QuanLyNhanSuContext context,
        long salaryId,
        IReadOnlyCollection<long> decisionIds)
    {
        long[] normalizedIds = decisionIds
            .Where(id => id > 0)
            .Distinct()
            .ToArray();

        if (normalizedIds.Length == 0)
        {
            throw new InvalidOperationException(
                "Vui lòng chọn ít nhất một quyết định đã duyệt.");
        }

        await using IDbContextTransaction transaction =
            await context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        try
        {
            Salary salary = await context.Salaries
                .SingleOrDefaultAsync(item => item.SalaryId == salaryId)
                ?? throw new InvalidOperationException(
                    "Bảng lương được chọn không còn tồn tại.");

            if (salary.SalaryStatus != "DRAFT")
            {
                throw new InvalidOperationException(
                    "Chỉ bảng lương DRAFT mới được nhận thưởng/kỷ luật.");
            }

            List<Rewarddiscipline> decisions =
                await context.Rewarddisciplines
                    .Where(item =>
                        normalizedIds.Contains(item.RewardDisciplineId))
                    .ToListAsync();

            if (decisions.Count != normalizedIds.Length)
            {
                throw new InvalidOperationException(
                    "Một hoặc nhiều quyết định không còn tồn tại.");
            }

            DateOnly expectedPeriod = salary.SalaryPeriod;

            foreach (Rewarddiscipline decision in decisions)
            {
                if (decision.RewardDisciplineStatus != "APPROVED"
                    || decision.AppliedSalaryId.HasValue)
                {
                    throw new InvalidOperationException(
                        $"Quyết định {decision.DecisionCode} không còn ở trạng thái APPROVED chưa áp dụng.");
                }

                if (decision.EmployeeId != salary.EmployeeId)
                {
                    throw new InvalidOperationException(
                        $"Quyết định {decision.DecisionCode} không thuộc nhân viên của bảng lương.");
                }

                DateOnly effectivePeriod = new(
                    decision.EffectiveDate.Year,
                    decision.EffectiveDate.Month,
                    1);

                if (effectivePeriod != expectedPeriod)
                {
                    throw new InvalidOperationException(
                        $"Quyết định {decision.DecisionCode} có ngày hiệu lực "
                        + $"{decision.EffectiveDate:dd/MM/yyyy}, không thuộc kỳ "
                        + $"{expectedPeriod:MM/yyyy}.");
                }

                if (decision.Amount <= 0)
                {
                    throw new InvalidOperationException(
                        $"Quyết định {decision.DecisionCode} có số tiền không hợp lệ.");
                }
            }

            decimal rewardTotal = decisions
                .Where(item => item.RecordType == "REWARD")
                .Sum(item => item.Amount);

            decimal disciplineTotal = decisions
                .Where(item => item.RecordType == "DISCIPLINE")
                .Sum(item => item.Amount);

            decimal newRewardAmount =
                salary.RewardAmount + rewardTotal;

            decimal newDisciplineDeduction =
                salary.DisciplineDeduction + disciplineTotal;

            decimal grossPreview = CalculateGrossPreview(
                salary,
                newRewardAmount);

            decimal netPreview = grossPreview
                                 - newDisciplineDeduction
                                 - salary.InsuranceDeduction
                                 - salary.TaxDeduction
                                 - salary.OtherDeduction;

            if (netPreview < 0)
            {
                throw new InvalidOperationException(
                    "Không thể áp dụng vì tổng khấu trừ sẽ lớn hơn tổng thu nhập của bảng lương.");
            }

            salary.RewardAmount = newRewardAmount;
            salary.DisciplineDeduction = newDisciplineDeduction;

            foreach (Rewarddiscipline decision in decisions)
            {
                decision.AppliedSalaryId = salary.SalaryId;
                decision.RewardDisciplineStatus = "APPLIED";
            }

            await context.SaveChangesAsync();
            await transaction.CommitAsync();

            return new RewardDisciplineApplyResult(
                salary.SalaryId,
                decisions.Count,
                rewardTotal,
                disciplineTotal,
                grossPreview,
                netPreview);
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    private static decimal CalculateGrossPreview(
        Salary salary,
        decimal rewardAmount)
    {
        if (salary.StandardWorkDays <= 0)
        {
            throw new InvalidOperationException(
                "Bảng lương có số ngày công chuẩn không hợp lệ.");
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
               + rewardAmount;
    }
}

public sealed record RewardDisciplineApplyResult(
    long SalaryId,
    int AppliedDecisionCount,
    decimal RewardTotal,
    decimal DisciplineTotal,
    decimal GrossPreview,
    decimal NetPreview);