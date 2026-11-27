using BusinessCore.Domain.Appointments;

namespace BusinessCore.Application.Appointments;

public sealed record AppointmentFilter(int Page, int PageSize, AppointmentStatus? Status = null,
    Guid? CustomerId = null, Guid? StaffId = null, Guid? ServiceId = null,
    DateTime? FromUtc = null, DateTime? ToUtc = null);

public sealed record AppointmentRecord(Guid Id, Guid CustomerId, Guid StaffId, Guid ServiceId,
    DateTime StartsAtUtc, DateTime EndsAtUtc, DateTime CreatedAtUtc, AppointmentStatus Status,
    int StatusVersion, int DurationMinutes, decimal Price, string Currency, string BookingTimeZone);

public enum AppointmentReadFailure
{
    BusinessNotConfigured, BusinessUnavailable, Forbidden, NotFound, InvalidFilter, StorageFailure
}

public abstract record AppointmentReadResult
{
    public sealed record Found(AppointmentRecord Appointment) : AppointmentReadResult;
    public sealed record Listed(IReadOnlyList<AppointmentRecord> Appointments, int Total) : AppointmentReadResult;
    public sealed record Failed(AppointmentReadFailure Reason) : AppointmentReadResult;
}

public interface IAppointmentReadService
{
    Task<AppointmentReadResult> GetAsync(Guid id, Guid authenticatedActorUserId,
        CancellationToken cancellationToken = default);
    Task<AppointmentReadResult> ListAsync(AppointmentFilter filter, Guid authenticatedActorUserId,
        CancellationToken cancellationToken = default);
}
