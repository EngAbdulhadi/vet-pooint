namespace BusinessCore.Domain.Scheduling;

public sealed class BusinessWorkingHour
{
    private BusinessWorkingHour() { }

    public BusinessWorkingHour(Guid businessId, short isoWeekday, short startMinute, short endMinute)
    {
        if (businessId == Guid.Empty) throw new ArgumentException("Business ID is required.", nameof(businessId));
        BusinessId = businessId;
        Id = Guid.CreateVersion7();
        Update(isoWeekday, startMinute, endMinute);
    }

    public void Update(short isoWeekday, short startMinute, short endMinute)
    {
        WeeklyInterval.Validate(isoWeekday, startMinute, endMinute);
        IsoWeekday = isoWeekday;
        StartMinute = startMinute;
        EndMinute = endMinute;
    }

    public Guid BusinessId { get; private set; }
    public Guid Id { get; private set; }
    public short IsoWeekday { get; private set; }
    public short StartMinute { get; private set; }
    public short EndMinute { get; private set; }
}
