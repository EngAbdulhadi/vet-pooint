using System.Data;
using System.Data.Common;
using BusinessCore.Application.Appointments;
using BusinessCore.Application.Scheduling;
using BusinessCore.Domain.Appointments;
using BusinessCore.Domain.Audit;
using BusinessCore.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace BusinessCore.Infrastructure.Persistence;

internal sealed class BookingService(IServiceScopeFactory scopeFactory, string? deploymentBusinessId) : IBookingService
{
    public async Task<BookingResult> CreateAsync(CreateBookingRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!Guid.TryParse(deploymentBusinessId, out var businessId) || businessId == Guid.Empty)
            return new BookingResult.Failed(BookingFailure.BusinessNotConfigured);
        if (request.BusinessId != businessId || request.AuthenticatedActorUserId == Guid.Empty)
            return new BookingResult.Failed(BookingFailure.Forbidden);

        // A command owns its context. Caller-tracked changes must never join (or survive) its save.
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BusinessCoreDbContext>();
        var availability = scope.ServiceProvider.GetRequiredService<IAvailabilityService>();
        var clock = scope.ServiceProvider.GetRequiredService<TimeProvider>();
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
            var active = await AppointmentAccess.LockBusinessAsync(db, businessId, cancellationToken);
            if (active == null)
                return new BookingResult.Failed(BookingFailure.Unavailable, AvailabilityStatus.BusinessMissing);
            if (active == false)
                return new BookingResult.Failed(BookingFailure.Unavailable, AvailabilityStatus.BusinessInactive);

            var grants = await AppointmentAccess.ReadPermissionsAsync(db, businessId, request.AuthenticatedActorUserId,
                clock.GetUtcNow(), cancellationToken);
            var scheduler = grants.Contains(BookingPermissions.Schedule);
            if (!scheduler && !grants.Contains(BookingPermissions.Self)) return new BookingResult.Failed(BookingFailure.Forbidden);
            var eligibleCustomer = await db.Customers.AnyAsync(c => c.BusinessId == businessId
                && c.Id == request.CustomerId && c.ArchivedAt == null
                && (scheduler || c.UserId == request.AuthenticatedActorUserId), cancellationToken);
            if (!eligibleCustomer)
                return new BookingResult.Failed(scheduler ? BookingFailure.CustomerUnavailable : BookingFailure.Forbidden);

            var check = await availability.CheckAsync(businessId, request.StaffId, request.ServiceId, request.StartUtc, cancellationToken);
            if (!check.IsAvailable)
                return check.Status == AvailabilityStatus.AppointmentConflict
                    ? Conflict()
                    : new BookingResult.Failed(BookingFailure.Unavailable, check.Status);

            var snapshot = await (
                from service in db.Services.AsNoTracking()
                join settings in db.BusinessSettings.AsNoTracking() on service.BusinessId equals settings.BusinessId
                where service.BusinessId == businessId && service.Id == request.ServiceId
                select new { Service = service, Settings = settings }).SingleAsync(cancellationToken);
            var appointment = new Appointment(request.CustomerId, request.StaffId, snapshot.Service, snapshot.Settings, check.StartUtc!.Value);
            var history = new AppointmentStatusHistory(businessId, appointment.Id, appointment.StatusVersion,
                null, appointment.Status, request.AuthenticatedActorUserId);
            var audit = new AuditLog(businessId, AuditAction.Created, "Appointment",
                new Dictionary<string, Guid> { ["business_id"] = businessId, ["id"] = appointment.Id }, request.AuthenticatedActorUserId);
            db.AddRange(appointment, history, audit);
            await db.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            return new BookingResult.Created(appointment.Id, appointment.StartsAt, appointment.EndsAt, appointment.CreatedAt);
        }
        catch (AppointmentOverlapException)
        {
            return Conflict();
        }
        catch (Exception ex) when (ex is DbException or DbUpdateException)
        {
            var logger = scope.ServiceProvider.GetRequiredService<ILogger<BookingService>>();
            logger.LogError("Booking persistence failed ({ErrorType}, SQLSTATE {SqlState}).",
                ex.GetType().Name, (ex.GetBaseException() as PostgresException)?.SqlState);
            throw new BookingStorageException();
        }
    }

    private static BookingResult.Failed Conflict() => new(BookingFailure.AppointmentConflict, AvailabilityStatus.AppointmentConflict);
}
