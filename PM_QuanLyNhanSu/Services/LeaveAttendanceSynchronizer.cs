using Microsoft.EntityFrameworkCore;
using PM_QuanLyNhanSu.Models;

namespace PM_QuanLyNhanSu.Services;

public static class LeaveAttendanceSynchronizer
{
    private const string MarkerPrefix = "[LEAVE_REQUEST:";

    public static async Task<LeaveAttendanceSyncResult> ApplyApprovedLeaveAsync(
        QuanLyNhanSuContext context,
        Leaverequest request,
        decimal approvedDays)
    {
        decimal calendarDays = request.EndDate.DayNumber - request.StartDate.DayNumber + 1;

        // Schema chỉ lưu approved_days, không lưu những ngày cụ thể khi duyệt một phần.
        if (approvedDays != calendarDays)
        {
            return new LeaveAttendanceSyncResult(
                false,
                "Đơn được duyệt một phần nên hệ thống chưa xác định được chính xác ngày nào phải ghi LEAVE. "
                + "HR cần cập nhật chấm công thủ công cho các ngày thực tế được duyệt.");
        }

        await EnsureSalaryPeriodsEditableAsync(
            context,
            request.EmployeeId,
            request.StartDate,
            request.EndDate);

        string marker = BuildMarker(request.LeaveRequestId);

        List<Attendance> existingRows = await context.Attendances
            .Where(attendance =>
                attendance.EmployeeId == request.EmployeeId
                && attendance.WorkDate >= request.StartDate
                && attendance.WorkDate <= request.EndDate)
            .ToListAsync();

        Dictionary<DateOnly, Attendance> existingByDate = existingRows
            .ToDictionary(attendance => attendance.WorkDate);

        for (DateOnly date = request.StartDate;
             date <= request.EndDate;
             date = date.AddDays(1))
        {
            if (existingByDate.TryGetValue(date, out Attendance? attendance))
            {
                bool hasWorkingData =
                    attendance.CheckInAt.HasValue
                    || attendance.CheckOutAt.HasValue
                    || attendance.WorkingMinutes > 0
                    || attendance.LateMinutes > 0
                    || attendance.EarlyLeaveMinutes > 0
                    || attendance.OvertimeMinutes > 0;

                if (hasWorkingData || attendance.AttendanceStatus != "LEAVE")
                {
                    throw new InvalidOperationException(
                        $"Ngày {date:dd/MM/yyyy} đã có dữ liệu chấm công khác nghỉ phép. "
                        + "Hãy xử lý bản ghi chấm công trước khi duyệt đơn.");
                }

                // LEAVE nhập thủ công được giữ nguyên, tránh xóa nhầm khi hủy đơn.
                continue;
            }

            context.Attendances.Add(new Attendance
            {
                EmployeeId = request.EmployeeId,
                WorkDate = date,
                CheckInAt = null,
                CheckOutAt = null,
                WorkingMinutes = 0,
                LateMinutes = 0,
                EarlyLeaveMinutes = 0,
                OvertimeMinutes = 0,
                AttendanceStatus = "LEAVE",
                Note = $"{marker} Nghỉ phép đã được duyệt."
            });
        }

        return new LeaveAttendanceSyncResult(
            true,
            "Đã chuẩn bị bản ghi chấm công LEAVE cho toàn bộ khoảng ngày được duyệt.");
    }

    public static async Task<LeaveAttendanceSyncResult> RemoveCancelledApprovedLeaveAsync(
        QuanLyNhanSuContext context,
        Leaverequest request)
    {
        decimal calendarDays = request.EndDate.DayNumber - request.StartDate.DayNumber + 1;

        if (!request.ApprovedDays.HasValue || request.ApprovedDays.Value != calendarDays)
        {
            return new LeaveAttendanceSyncResult(
                false,
                "Đơn duyệt một phần không tạo attendance tự động nên không có bản ghi tự động để gỡ bỏ.");
        }

        await EnsureSalaryPeriodsEditableAsync(
            context,
            request.EmployeeId,
            request.StartDate,
            request.EndDate);

        string marker = BuildMarker(request.LeaveRequestId);

        List<Attendance> generatedRows = await context.Attendances
            .Where(attendance =>
                attendance.EmployeeId == request.EmployeeId
                && attendance.WorkDate >= request.StartDate
                && attendance.WorkDate <= request.EndDate
                && attendance.AttendanceStatus == "LEAVE"
                && attendance.CheckInAt == null
                && attendance.CheckOutAt == null
                && attendance.Note != null
                && attendance.Note.Contains(marker))
            .ToListAsync();

        context.Attendances.RemoveRange(generatedRows);

        return new LeaveAttendanceSyncResult(
            generatedRows.Count > 0,
            generatedRows.Count > 0
                ? $"Đã gỡ {generatedRows.Count:N0} bản ghi LEAVE do đơn này tạo."
                : "Không tìm thấy bản ghi attendance tự động của đơn để gỡ bỏ.");
    }

    private static async Task EnsureSalaryPeriodsEditableAsync(
        QuanLyNhanSuContext context,
        long employeeId,
        DateOnly startDate,
        DateOnly endDate)
    {
        List<DateOnly> periods = [];
        DateOnly current = new(startDate.Year, startDate.Month, 1);
        DateOnly last = new(endDate.Year, endDate.Month, 1);

        while (current <= last)
        {
            periods.Add(current);
            current = current.AddMonths(1);
        }

        string? lockedStatus = await context.Salaries
            .AsNoTracking()
            .Where(salary =>
                salary.EmployeeId == employeeId
                && periods.Contains(salary.SalaryPeriod)
                && (salary.SalaryStatus == "APPROVED" || salary.SalaryStatus == "PAID"))
            .Select(salary => salary.SalaryStatus)
            .FirstOrDefaultAsync();

        if (lockedStatus is not null)
        {
            throw new InvalidOperationException(
                "Không thể đồng bộ nghỉ phép với chấm công vì một kỳ lương liên quan "
                + $"đã ở trạng thái {lockedStatus}.");
        }
    }

    private static string BuildMarker(long leaveRequestId) =>
        $"{MarkerPrefix}{leaveRequestId}]";
}

public sealed record LeaveAttendanceSyncResult(
    bool ChangedAttendance,
    string Message);