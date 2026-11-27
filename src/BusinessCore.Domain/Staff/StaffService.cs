namespace BusinessCore.Domain.Staff;

public sealed class StaffService
{
    private StaffService() { }

    public StaffService(Guid businessId, Guid staffId, Guid serviceId)
    {
        if (businessId == Guid.Empty) throw new ArgumentException("Business ID is required.", nameof(businessId));
        if (staffId == Guid.Empty) throw new ArgumentException("Staff ID is required.", nameof(staffId));
        if (serviceId == Guid.Empty) throw new ArgumentException("Service ID is required.", nameof(serviceId));

        BusinessId = businessId;
        StaffId = staffId;
        ServiceId = serviceId;
    }

    public Guid BusinessId { get; private set; }
    public Guid StaffId { get; private set; }
    public Guid ServiceId { get; private set; }
    public DateTime? DisabledAt { get; private set; }

    public void Disable(DateTimeOffset? at = null)
    {
        DisabledAt ??= at?.UtcDateTime ?? DateTime.UtcNow;
    }

    public void Reactivate()
    {
        DisabledAt = null;
    }
}
