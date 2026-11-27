namespace BusinessCore.Domain.Scheduling;

public sealed class StaffWorkingHour
{
    private StaffWorkingHour() { }

    public StaffWorkingHour(Guid businessId, Guid staffId, short isoWeekday, short startMinute, short endMinute)
    {
        if (businessId == Guid.Empty) throw new ArgumentException("Business ID is required.", nameof(businessId));
        BusinessId = businessId;
        Id = Guid.CreateVersion7();
        Update(staffId, isoWeekday, startMinute, endMinute);
    }

    public void Update(Guid staffId, short isoWeekday, short startMinute, short endMinute)
    {
        if (staffId == Guid.Empty) throw new ArgumentException("Staff ID is required.", nameof(staffId));
        WeeklyInterval.Validate(isoWeekday, startMinute, endMinute);
        StaffId = staffId;
        IsoWeekday = isoWeekday;
        StartMinute = startMinute;
        EndMinute = endMinute;
    }

    public Guid BusinessId { get; private set; }
    public Guid Id { get; private set; }
    public Guid StaffId { get; private set; }
    public short IsoWeekday { get; private set; }
    public short StartMinute { get; private set; }
    public short EndMinute { get; private set; }
}
