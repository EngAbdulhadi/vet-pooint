using BusinessCore.Application.Scheduling;

namespace BusinessCore.Application.Appointments;

// The calling adapter must obtain AuthenticatedActorUserId from its authenticated principal.
public sealed record CreateBookingRequest(Guid BusinessId, Guid CustomerId, Guid StaffId,
    Guid ServiceId, DateTime StartUtc, Guid AuthenticatedActorUserId);

public enum BookingFailure
{
    BusinessNotConfigured, Forbidden, CustomerUnavailable, Unavailable, AppointmentConflict
}

public abstract record BookingResult
{
    public sealed record Created(Guid AppointmentId, DateTime StartsAtUtc, DateTime EndsAtUtc, DateTime CreatedAtUtc) : BookingResult;
    public sealed record Failed(BookingFailure Reason, AvailabilityStatus? Availability = null) : BookingResult;
}

public interface IBookingService
{
    Task<BookingResult> CreateAsync(CreateBookingRequest request, CancellationToken cancellationToken = default);
}

public sealed class BookingStorageException() : Exception("The booking operation could not be completed.");
