namespace BusinessCore.Domain.Scheduling;

public enum ScheduleExceptionKind
{
    Holiday = 1,
    Closure,
    Absence
}

public sealed class ScheduleException
{
    private ScheduleException() { }

    public ScheduleException(Guid businessId, ScheduleExceptionKind kind, DateTime startsAt, DateTime endsAt, Guid? staffId = null)
    {
        if (businessId == Guid.Empty) throw new ArgumentException("Business ID is required.", nameof(businessId));
        BusinessId = businessId;
        Id = Guid.CreateVersion7();
        Update(kind, startsAt, endsAt, staffId);
    }

    public void Update(ScheduleExceptionKind kind, DateTime startsAt, DateTime endsAt, Guid? staffId)
    {
        if (staffId == Guid.Empty) throw new ArgumentException("A staff ID must be nonempty.", nameof(staffId));
        if (!Enum.IsDefined(kind)) throw new ArgumentOutOfRangeException(nameof(kind));
        if ((kind == ScheduleExceptionKind.Absence) != staffId.HasValue)
        {
            throw new ArgumentException("Only a staff absence takes a staff ID.", nameof(staffId));
        }

        startsAt = ToUtcMicroseconds(startsAt, nameof(startsAt));
        endsAt = ToUtcMicroseconds(endsAt, nameof(endsAt));
        if (endsAt <= startsAt) throw new ArgumentOutOfRangeException(nameof(endsAt));

        StartsAt = startsAt;
        EndsAt = endsAt;
        StaffId = staffId;
        Kind = kind;
    }

    public Guid BusinessId { get; private set; }
    public Guid Id { get; private set; }
    public Guid? StaffId { get; private set; }
    public ScheduleExceptionKind Kind { get; private set; }
    public DateTime StartsAt { get; private set; }
    public DateTime EndsAt { get; private set; }

    private static DateTime ToUtcMicroseconds(DateTime value, string parameterName)
    {
        var ticks = value.Ticks - value.Ticks % TimeSpan.TicksPerMicrosecond;
        if (value.Kind != DateTimeKind.Utc || ticks == 0 || value == DateTime.MaxValue)
        {
            throw new ArgumentException("A finite UTC instant is required.", parameterName);
        }
        return new DateTime(ticks, DateTimeKind.Utc);
    }
}
