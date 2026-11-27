namespace BusinessCore.Domain.Scheduling;

internal static class WeeklyInterval
{
    public static void Validate(short isoWeekday, short startMinute, short endMinute)
    {
        if (isoWeekday is < 1 or > 7) throw new ArgumentOutOfRangeException(nameof(isoWeekday));
        if (startMinute is < 0 or >= 1440) throw new ArgumentOutOfRangeException(nameof(startMinute));
        if (endMinute <= startMinute || endMinute > 1440) throw new ArgumentOutOfRangeException(nameof(endMinute));
    }
}
