using BusinessCore.Domain.Appointments;

namespace BusinessCore.Application.Appointments;

// The calling adapter obtains the actor ID from the authenticated principal.
public sealed record ChangeAppointmentStatus(Guid AppointmentId, AppointmentStatus TargetStatus,
    int ExpectedStatusVersion, Guid AuthenticatedActorUserId);

public enum AppointmentStatusFailure
{
    BusinessNotConfigured, BusinessUnavailable, Forbidden, NotFound, VersionConflict,
    InvalidTransition, OutsideTimeWindow, StorageFailure
}

public abstract record AppointmentStatusResult
{
    public sealed record Updated(Guid AppointmentId, AppointmentStatus Status, int StatusVersion) : AppointmentStatusResult;
    public sealed record Failed(AppointmentStatusFailure Reason) : AppointmentStatusResult;
}

public interface IAppointmentStatusService
{
    Task<AppointmentStatusResult> ChangeAsync(ChangeAppointmentStatus request, CancellationToken cancellationToken = default);
}
