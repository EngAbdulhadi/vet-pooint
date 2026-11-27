namespace BusinessCore.Application.Scheduling;

public readonly record struct WeeklyWindow(short IsoWeekday, short StartMinute, short EndMinute);

public sealed class WeeklyCoverage
{
    private const int MinutesPerDay = 1440;

    private readonly bool[] open = new bool[7 * MinutesPerDay];

    public static bool Covers(IEnumerable<WeeklyWindow> windows, TimeZoneInfo zone, DateTime startUtc, DateTime endUtc) =>
        new WeeklyCoverage(windows).Covers(zone, startUtc, endUtc);

    public WeeklyCoverage(IEnumerable<WeeklyWindow> windows)
    {
        // Each entry describes a civil minute in the recurring calendar, independent of its UTC offset.
        foreach (var window in windows)
        {
            var dayStart = (window.IsoWeekday - 1) * MinutesPerDay;
            Array.Fill(open, true, dayStart + window.StartMinute, window.EndMinute - window.StartMinute);
        }
    }

    public bool Covers(TimeZoneInfo zone, DateTime startUtc, DateTime endUtc)
    {
        if (startUtc.Kind != DateTimeKind.Utc || endUtc.Kind != DateTimeKind.Utc || endUtc <= startUtc)
            throw new ArgumentException("Expected a nonempty UTC interval.");

        bool OpenAt(long utcTicks)
        {
            var local = TimeZoneInfo.ConvertTimeFromUtc(new DateTime(utcTicks, DateTimeKind.Utc), zone);
            int day = ((int)local.DayOfWeek + 6) % 7; // Monday = index 0
            return open[day * MinutesPerDay + local.Hour * 60 + local.Minute];
        }

        // Walk real minutes, including the partial first and last minutes. Offsets have whole-minute
        // precision; check both sides if a zone transition falls inside a UTC minute.
        for (long ticks = startUtc.Ticks; ticks < endUtc.Ticks;)
        {
            var nextMinute = ticks - ticks % TimeSpan.TicksPerMinute + TimeSpan.TicksPerMinute;
            var limit = Math.Min(nextMinute, endUtc.Ticks);
            if (!OpenAt(ticks) || !OpenAt(limit - 1)) return false;
            ticks = limit;
        }
        return true;
    }
}
