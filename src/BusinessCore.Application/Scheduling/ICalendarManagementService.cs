using BusinessCore.Domain.Scheduling;

namespace BusinessCore.Application.Scheduling;

// A null ID on a Set command creates a row. A supplied ID must already exist.
public abstract record CalendarChange
{
    public sealed record SetBusinessHour(WeeklyWindow Window, Guid? Id = null) : CalendarChange;
    public sealed record SetStaffHour(Guid StaffId, WeeklyWindow Window, Guid? Id = null) : CalendarChange;
    public sealed record SetException(ScheduleExceptionKind Kind, DateTime StartUtc, DateTime EndUtc,
        Guid? StaffId = null, Guid? Id = null) : CalendarChange;
    public sealed record DeleteBusinessHour(Guid Id) : CalendarChange;
    public sealed record DeleteStaffHour(Guid Id) : CalendarChange;
    public sealed record DeleteException(Guid Id) : CalendarChange;
}

public enum CalendarFailure
{
    BusinessNotConfigured, BusinessUnavailable, Forbidden, NotFound, InvalidInput, StaffUnavailable,
    WorkingHoursOverlap, AppointmentConflict, TimeZoneUnavailable, StorageFailure
}

public abstract record CalendarResult
{
    public sealed record Applied(Guid Id) : CalendarResult;
    public sealed record Failed(CalendarFailure Reason) : CalendarResult;
}

public sealed record BusinessHourRecord(Guid Id, short IsoWeekday, short StartMinute, short EndMinute);
public sealed record StaffHourRecord(Guid Id, Guid StaffId, short IsoWeekday, short StartMinute, short EndMinute);
public sealed record ScheduleExceptionRecord(Guid Id, ScheduleExceptionKind Kind, DateTime StartsAt, DateTime EndsAt, Guid? StaffId);

public abstract record CalendarReadResult
{
    public sealed record BusinessHours(IReadOnlyList<BusinessHourRecord> Items, int Total) : CalendarReadResult;
    public sealed record StaffHours(IReadOnlyList<StaffHourRecord> Items, int Total) : CalendarReadResult;
    public sealed record Exceptions(IReadOnlyList<ScheduleExceptionRecord> Items, int Total) : CalendarReadResult;
    public sealed record Availability(AvailabilityResult Result) : CalendarReadResult;
    public sealed record Failed(CalendarFailure Reason) : CalendarReadResult;
}

public interface ICalendarManagementService
{
    // The calling adapter supplies the actor ID from its authenticated principal.
    Task<CalendarResult> ApplyAsync(CalendarChange change, Guid authenticatedActorUserId, CancellationToken cancellationToken = default);
    Task<CalendarReadResult> ListBusinessHoursAsync(int page, int pageSize, Guid authenticatedActorUserId,
        CancellationToken cancellationToken = default);
    Task<CalendarReadResult> ListStaffHoursAsync(Guid staffId, int page, int pageSize, Guid authenticatedActorUserId,
        CancellationToken cancellationToken = default);
    Task<CalendarReadResult> ListExceptionsAsync(int page, int pageSize, Guid authenticatedActorUserId,
        CancellationToken cancellationToken = default);
    Task<CalendarReadResult> CheckAvailabilityAsync(Guid staffId, Guid serviceId, DateTime startUtc,
        Guid authenticatedActorUserId, CancellationToken cancellationToken = default);
}
