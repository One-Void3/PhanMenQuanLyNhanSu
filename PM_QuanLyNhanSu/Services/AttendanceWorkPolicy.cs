namespace PM_QuanLyNhanSu.Services;

public static class AttendanceWorkPolicy
{
    /*
     * CSDL hiện chưa có bảng ca làm việc/lịch làm việc.
     * Đây là chính sách mặc định để tính tự động trên WPF.
     * Thay đổi các mốc dưới đây cho phù hợp doanh nghiệp.
     */
    public static TimeSpan StandardStart { get; } =
        new(8, 0, 0);

    public static TimeSpan StandardEnd { get; } =
        new(17, 0, 0);

    public static TimeSpan LunchStart { get; } =
        new(12, 0, 0);

    public static TimeSpan LunchEnd { get; } =
        new(13, 0, 0);

    public static AttendanceMetrics Calculate(
        DateTime checkInLocal,
        DateTime? checkOutLocal,
        string preferredStatus = "PRESENT")
    {
        int lateMinutes = Math.Max(
            0,
            (int)Math.Floor(
                (checkInLocal.TimeOfDay - StandardStart)
                .TotalMinutes));

        if (!checkOutLocal.HasValue)
        {
            return new AttendanceMetrics(
                WorkingMinutes: 0,
                LateMinutes: lateMinutes,
                EarlyLeaveMinutes: 0,
                OvertimeMinutes: 0,
                SuggestedStatus: ResolveStatus(
                    preferredStatus,
                    lateMinutes));
        }

        DateTime checkOut = checkOutLocal.Value;

        if (checkOut < checkInLocal)
        {
            throw new InvalidOperationException(
                "Giờ check-out không được trước giờ check-in.");
        }

        int totalMinutes = Math.Max(
            0,
            (int)Math.Floor(
                (checkOut - checkInLocal)
                .TotalMinutes));

        DateTime lunchStart =
            checkInLocal.Date + LunchStart;

        DateTime lunchEnd =
            checkInLocal.Date + LunchEnd;

        DateTime overlapStart =
            checkInLocal > lunchStart
                ? checkInLocal
                : lunchStart;

        DateTime overlapEnd =
            checkOut < lunchEnd
                ? checkOut
                : lunchEnd;

        int lunchMinutes =
            overlapEnd > overlapStart
                ? (int)Math.Floor(
                    (overlapEnd - overlapStart)
                    .TotalMinutes)
                : 0;

        int workingMinutes = Math.Max(
            0,
            totalMinutes - lunchMinutes);

        DateTime standardEnd =
            checkInLocal.Date + StandardEnd;

        int earlyLeaveMinutes = Math.Max(
            0,
            (int)Math.Floor(
                (standardEnd - checkOut)
                .TotalMinutes));

        int overtimeMinutes = Math.Max(
            0,
            (int)Math.Floor(
                (checkOut - standardEnd)
                .TotalMinutes));

        return new AttendanceMetrics(
            WorkingMinutes: workingMinutes,
            LateMinutes: lateMinutes,
            EarlyLeaveMinutes: earlyLeaveMinutes,
            OvertimeMinutes: overtimeMinutes,
            SuggestedStatus: ResolveStatus(
                preferredStatus,
                lateMinutes));
    }

    private static string ResolveStatus(
        string preferredStatus,
        int lateMinutes)
    {
        if (string.Equals(
                preferredStatus,
                "REMOTE",
                StringComparison.OrdinalIgnoreCase))
        {
            return "REMOTE";
        }

        return lateMinutes > 0
            ? "LATE"
            : "PRESENT";
    }
}

public sealed record AttendanceMetrics(
    int WorkingMinutes,
    int LateMinutes,
    int EarlyLeaveMinutes,
    int OvertimeMinutes,
    string SuggestedStatus);