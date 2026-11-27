namespace BusinessCore.Application.Scheduling;

public interface IAvailabilityService
{
    Task<AvailabilityResult> CheckAsync(Guid businessId, Guid staffId, Guid serviceId,
        DateTime startUtc, CancellationToken cancellationToken = default);
}

public enum AvailabilityStatus
{
    Available, InvalidStart, StartNotInFuture,
    BusinessMissing, BusinessInactive, StaffMissing, StaffInactive, ServiceMissing, ServiceInactive,
    StaffNotQualified, BusinessTimeZoneUnavailable, OutsideBusinessHours, OutsideStaffHours,
    BusinessClosure, StaffAbsence, AppointmentConflict
}

public sealed record AvailabilityResult(AvailabilityStatus Status, DateTime? StartUtc, DateTime? EndUtc)
{
    public bool IsAvailable => Status == AvailabilityStatus.Available;
}
