using System.Data;
using System.Data.Common;
using BusinessCore.Application.Appointments;
using BusinessCore.Domain.Appointments;
using BusinessCore.Domain.Audit;
using BusinessCore.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace BusinessCore.Infrastructure.Persistence;

internal sealed class AppointmentStatusService(IServiceScopeFactory scopeFactory, string? deploymentBusinessId) : IAppointmentStatusService
{
    public async Task<AppointmentStatusResult> ChangeAsync(ChangeAppointmentStatus request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!Guid.TryParse(deploymentBusinessId, out var businessId) || businessId == Guid.Empty)
            return Failed(AppointmentStatusFailure.BusinessNotConfigured);
        var actor = request.AuthenticatedActorUserId;
        if (actor == Guid.Empty) return Failed(AppointmentStatusFailure.Forbidden);

        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BusinessCoreDbContext>();
        var clock = scope.ServiceProvider.GetRequiredService<TimeProvider>();
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
            if (await AppointmentAccess.LockBusinessAsync(db, businessId, cancellationToken) != true)
                return Failed(AppointmentStatusFailure.BusinessUnavailable);

            var grants = await AppointmentAccess.ReadPermissionsAsync(db, businessId, actor, clock.GetUtcNow(), cancellationToken);
            var manage = grants.Contains(BookingPermissions.Manage);
            var target = request.TargetStatus;
            var appointments = db.Appointments.Where(a => a.BusinessId == businessId && a.Id == request.AppointmentId);
            var accessible = appointments;
            if (!manage)
            {
                if (target == AppointmentStatus.Cancelled && grants.Contains(BookingPermissions.CancelSelf))
                    accessible = appointments.Where(a => db.Customers.Any(c => c.BusinessId == a.BusinessId
                        && c.Id == a.CustomerId && c.UserId == actor && c.ArchivedAt == null));
                else if (target is AppointmentStatus.Confirmed or AppointmentStatus.Rejected or AppointmentStatus.Completed
                    && grants.Contains(BookingPermissions.ManageAssigned))
                    accessible = appointments.Where(a => db.StaffMembers.Any(s => s.BusinessId == a.BusinessId
                        && s.Id == a.StaffId && s.UserId == actor && s.ArchivedAt == null));
                else
                    return Failed(AppointmentStatusFailure.Forbidden);
            }

            var appointment = await accessible.AsNoTracking().SingleOrDefaultAsync(cancellationToken);
            if (appointment == null) return Failed(manage ? AppointmentStatusFailure.NotFound : AppointmentStatusFailure.Forbidden);
            if (appointment.StatusVersion != request.ExpectedStatusVersion) return Failed(AppointmentStatusFailure.VersionConflict);
            if (!Appointment.CanTransition(appointment.Status, target)) return Failed(AppointmentStatusFailure.InvalidTransition);

            var now = clock.GetUtcNow();
            var requiresFutureStart = target is AppointmentStatus.Confirmed or AppointmentStatus.Rejected
                || target == AppointmentStatus.Cancelled && !manage;
            if ((requiresFutureStart && now.UtcDateTime >= appointment.StartsAt)
                || (target == AppointmentStatus.Completed && now.UtcDateTime <= appointment.EndsAt))
                return Failed(AppointmentStatusFailure.OutsideTimeWindow);

            var version = checked(appointment.StatusVersion + 1);
            var changed = await appointments.Where(a => a.Status == appointment.Status && a.StatusVersion == request.ExpectedStatusVersion)
                .ExecuteUpdateAsync(update => update.SetProperty(a => a.Status, target)
                    .SetProperty(a => a.StatusVersion, version), cancellationToken);
            if (changed == 0) return Failed(AppointmentStatusFailure.VersionConflict);

            db.AddRange(
                new AppointmentStatusHistory(businessId, appointment.Id, version, appointment.Status, target, actor, now),
                new AuditLog(businessId, AuditAction.StatusChanged, "Appointment",
                    new Dictionary<string, Guid> { ["business_id"] = businessId, ["id"] = appointment.Id }, actor, now));
            await db.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            return new AppointmentStatusResult.Updated(appointment.Id, target, version);
        }
        catch (Exception ex) when (ex is DbException or DbUpdateException)
        {
            scope.ServiceProvider.GetRequiredService<ILogger<AppointmentStatusService>>()
                .LogError("Appointment status persistence failed ({ErrorType}, SQLSTATE {SqlState}).",
                    ex.GetType().Name, (ex.GetBaseException() as DbException)?.SqlState);
            return Failed(AppointmentStatusFailure.StorageFailure);
        }
    }

    private static AppointmentStatusResult.Failed Failed(AppointmentStatusFailure reason) => new(reason);
}
