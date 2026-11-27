using System.Data;
using System.Data.Common;
using BusinessCore.Application.Scheduling;
using BusinessCore.Domain.Appointments;
using BusinessCore.Domain.Audit;
using BusinessCore.Domain.Scheduling;
using BusinessCore.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace BusinessCore.Infrastructure.Persistence;

internal sealed class CalendarManagementService(IServiceScopeFactory scopes, string? deploymentBusinessId) : ICalendarManagementService
{
    public Task<CalendarReadResult> ListBusinessHoursAsync(int page, int pageSize, Guid actorId,
        CancellationToken token = default) =>
        !ValidPage(page, pageSize)
            ? Task.FromResult<CalendarReadResult>(new CalendarReadResult.Failed(CalendarFailure.InvalidInput))
            : ReadAsync(actorId, allowBooking: false, async (db, businessId, _, ct) =>
            {
                var query = db.BusinessWorkingHours.AsNoTracking().Where(h => h.BusinessId == businessId);
                var total = await query.CountAsync(ct);
                var items = await query.OrderBy(h => h.IsoWeekday).ThenBy(h => h.StartMinute).ThenBy(h => h.Id)
                    .Skip((page - 1) * pageSize).Take(pageSize)
                    .Select(h => new BusinessHourRecord(h.Id, h.IsoWeekday, h.StartMinute, h.EndMinute)).ToListAsync(ct);
                return new CalendarReadResult.BusinessHours(items, total);
            }, token);

    public Task<CalendarReadResult> ListStaffHoursAsync(Guid staffId, int page, int pageSize, Guid actorId,
        CancellationToken token = default) =>
        !ValidPage(page, pageSize)
            ? Task.FromResult<CalendarReadResult>(new CalendarReadResult.Failed(CalendarFailure.InvalidInput))
            : ReadAsync(actorId, allowBooking: false, async (db, businessId, _, ct) =>
            {
                var active = await db.StaffMembers.AsNoTracking().AnyAsync(s => s.BusinessId == businessId
                    && s.Id == staffId && s.ArchivedAt == null, ct);
                if (!active) return new CalendarReadResult.Failed(CalendarFailure.StaffUnavailable);
                var query = db.StaffWorkingHours.AsNoTracking()
                    .Where(h => h.BusinessId == businessId && h.StaffId == staffId);
                var total = await query.CountAsync(ct);
                var items = await query.OrderBy(h => h.IsoWeekday).ThenBy(h => h.StartMinute).ThenBy(h => h.Id)
                    .Skip((page - 1) * pageSize).Take(pageSize)
                    .Select(h => new StaffHourRecord(h.Id, h.StaffId, h.IsoWeekday, h.StartMinute, h.EndMinute))
                    .ToListAsync(ct);
                return new CalendarReadResult.StaffHours(items, total);
            }, token);

    public Task<CalendarReadResult> ListExceptionsAsync(int page, int pageSize, Guid actorId,
        CancellationToken token = default) =>
        !ValidPage(page, pageSize)
            ? Task.FromResult<CalendarReadResult>(new CalendarReadResult.Failed(CalendarFailure.InvalidInput))
            : ReadAsync(actorId, allowBooking: false, async (db, businessId, _, ct) =>
            {
                var query = db.ScheduleExceptions.AsNoTracking().Where(e => e.BusinessId == businessId);
                var total = await query.CountAsync(ct);
                var items = await query.OrderBy(e => e.StartsAt).ThenBy(e => e.Id)
                    .Skip((page - 1) * pageSize).Take(pageSize)
                    .Select(e => new ScheduleExceptionRecord(e.Id, e.Kind, e.StartsAt, e.EndsAt, e.StaffId))
                    .ToListAsync(ct);
                return new CalendarReadResult.Exceptions(items, total);
            }, token);

    public Task<CalendarReadResult> CheckAvailabilityAsync(Guid staffId, Guid serviceId, DateTime startUtc,
        Guid actorId, CancellationToken token = default) =>
        ReadAsync(actorId, allowBooking: true, async (_, businessId, services, ct) =>
            new CalendarReadResult.Availability(await services.GetRequiredService<IAvailabilityService>()
                .CheckAsync(businessId, staffId, serviceId, startUtc, ct)), token);

    private static bool ValidPage(int page, int pageSize) => page is >= 1 and <= 10000 && pageSize is >= 1 and <= 100;

    private async Task<CalendarReadResult> ReadAsync(Guid actorId, bool allowBooking,
        Func<BusinessCoreDbContext, Guid, IServiceProvider, CancellationToken, Task<CalendarReadResult>> read,
        CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (!Guid.TryParse(deploymentBusinessId, out var businessId) || businessId == Guid.Empty)
            return new CalendarReadResult.Failed(CalendarFailure.BusinessNotConfigured);
        if (actorId == Guid.Empty) return new CalendarReadResult.Failed(CalendarFailure.Forbidden);
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BusinessCoreDbContext>();
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, token);
            if (await AppointmentAccess.LockBusinessAsync(db, businessId, token) != true)
                return new CalendarReadResult.Failed(CalendarFailure.BusinessUnavailable);
            var now = scope.ServiceProvider.GetRequiredService<TimeProvider>().GetUtcNow();
            var grants = await AppointmentAccess.ReadPermissionsAsync(db, businessId, actorId, now, token);
            if (!grants.Contains(BookingPermissions.ManageCalendar) && !(allowBooking &&
                (grants.Contains(BookingPermissions.Schedule) || grants.Contains(BookingPermissions.Self))))
                return new CalendarReadResult.Failed(CalendarFailure.Forbidden);
            var result = await read(db, businessId, scope.ServiceProvider, token);
            await tx.CommitAsync(token);
            return result;
        }
        catch (Exception ex) when (ex is DbException or DbUpdateException)
        {
            scope.ServiceProvider.GetRequiredService<ILogger<CalendarManagementService>>()
                .LogError("Calendar read failed ({ErrorType}, SQLSTATE {SqlState}).",
                    ex.GetType().Name, (ex.GetBaseException() as DbException)?.SqlState);
            return new CalendarReadResult.Failed(CalendarFailure.StorageFailure);
        }
    }

    public async Task<CalendarResult> ApplyAsync(CalendarChange change, Guid authenticatedActorUserId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!Guid.TryParse(deploymentBusinessId, out var businessId) || businessId == Guid.Empty)
            return new CalendarResult.Failed(CalendarFailure.BusinessNotConfigured);
        if (authenticatedActorUserId == Guid.Empty) return new CalendarResult.Failed(CalendarFailure.Forbidden);

        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BusinessCoreDbContext>();
        var clock = scope.ServiceProvider.GetRequiredService<TimeProvider>();
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
            if (await AppointmentAccess.LockBusinessAsync(db, businessId, cancellationToken) != true)
                return new CalendarResult.Failed(CalendarFailure.BusinessUnavailable);
            var now = clock.GetUtcNow();
            var grants = await AppointmentAccess.ReadPermissionsAsync(db, businessId, authenticatedActorUserId, now, cancellationToken);
            if (!grants.Contains(BookingPermissions.ManageCalendar)) return new CalendarResult.Failed(CalendarFailure.Forbidden);

            var edit = new CalendarEdit(db, businessId, authenticatedActorUserId, now, cancellationToken);
            var result = await edit.StageAsync(change);
            if (result is CalendarResult.Failed) return result;
            await db.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            return result;
        }
        catch (DbUpdateException ex) when (ex.GetBaseException() is PostgresException
            { SqlState: PostgresErrorCodes.ExclusionViolation, ConstraintName: "ex_business_working_hour_overlap" or "ex_staff_working_hour_overlap" })
        {
            return new CalendarResult.Failed(CalendarFailure.WorkingHoursOverlap);
        }
        catch (Exception ex) when (ex is DbException or DbUpdateException)
        {
            scope.ServiceProvider.GetRequiredService<ILogger<CalendarManagementService>>()
                .LogError("Calendar persistence failed ({ErrorType}, SQLSTATE {SqlState}).",
                    ex.GetType().Name, (ex.GetBaseException() as DbException)?.SqlState);
            return new CalendarResult.Failed(CalendarFailure.StorageFailure);
        }
    }

    private sealed class CalendarEdit(BusinessCoreDbContext db, Guid businessId, Guid actor, DateTimeOffset now, CancellationToken token)
    {
        private IQueryable<Appointment> Outstanding => db.Appointments.Where(a => a.BusinessId == businessId
            && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Confirmed));

        public async Task<CalendarResult> StageAsync(CalendarChange change)
        {
            try
            {
                return change switch
                {
                    CalendarChange.SetBusinessHour c => await BusinessHourAsync(c.Id, c.Window),
                    CalendarChange.DeleteBusinessHour c => await BusinessHourAsync(c.Id, null),
                    CalendarChange.SetStaffHour c => await StaffHourAsync(c.Id, c.StaffId, c.Window),
                    CalendarChange.DeleteStaffHour c => await StaffHourAsync(c.Id, null, null),
                    CalendarChange.SetException c => await ExceptionAsync(c.Id, c),
                    CalendarChange.DeleteException c => await ExceptionAsync(c.Id, null),
                    _ => new CalendarResult.Failed(CalendarFailure.InvalidInput)
                };
            }
            catch (ArgumentException ex) when (ex.ParamName is "isoWeekday" or "startMinute" or "endMinute" or "staffId"
                or "kind" or "startsAt" or "endsAt")
            {
                return new CalendarResult.Failed(CalendarFailure.InvalidInput);
            }
        }

        private async Task<CalendarResult> BusinessHourAsync(Guid? id, WeeklyWindow? next)
        {
            var row = id.HasValue ? await db.BusinessWorkingHours.FindAsync([businessId, id.Value], token) : null;
            if (id.HasValue && row == null) return new CalendarResult.Failed(CalendarFailure.NotFound);
            WeeklyWindow? old = row == null ? null : new(row.IsoWeekday, row.StartMinute, row.EndMinute);
            if (next is { } w)
            {
                if (row == null)
                    row = db.Add(new BusinessWorkingHour(businessId, w.IsoWeekday, w.StartMinute, w.EndMinute)).Entity;
                else row.Update(w.IsoWeekday, w.StartMinute, w.EndMinute);
            }
            else db.Remove(row!);

            var failure = await CheckRemovedHoursAsync(null, old, next);
            if (failure != null) return failure;
            return Audit(nameof(BusinessWorkingHour), row!.Id, id, next == null);
        }

        private async Task<CalendarResult> StaffHourAsync(Guid? id, Guid? staffId, WeeklyWindow? next)
        {
            var row = id.HasValue ? await db.StaffWorkingHours.FindAsync([businessId, id.Value], token) : null;
            if (id.HasValue && row == null) return new CalendarResult.Failed(CalendarFailure.NotFound);
            var oldStaff = row?.StaffId;
            WeeklyWindow? old = row == null ? null : new(row.IsoWeekday, row.StartMinute, row.EndMinute);
            if (next is { } w && staffId is { } staff)
            {
                if (!await ActiveStaffAsync(staff)) return new CalendarResult.Failed(CalendarFailure.StaffUnavailable);
                if (row == null)
                    row = db.Add(new StaffWorkingHour(businessId, staff, w.IsoWeekday, w.StartMinute, w.EndMinute)).Entity;
                else row.Update(staff, w.IsoWeekday, w.StartMinute, w.EndMinute);
            }
            else db.Remove(row!);

            var failure = await CheckRemovedHoursAsync(oldStaff, old, oldStaff == staffId ? next : null);
            if (failure != null) return failure;
            return Audit(nameof(StaffWorkingHour), row!.Id, id, next == null);
        }

        private async Task<CalendarResult> ExceptionAsync(Guid? id, CalendarChange.SetException? next)
        {
            var row = id.HasValue ? await db.ScheduleExceptions.FindAsync([businessId, id.Value], token) : null;
            if (id.HasValue && row == null) return new CalendarResult.Failed(CalendarFailure.NotFound);
            if (next == null) db.Remove(row!); // Removing a closure can only open capacity.
            else
            {
                if (row == null)
                    row = db.Add(new ScheduleException(businessId, next.Kind, next.StartUtc, next.EndUtc, next.StaffId)).Entity;
                else row.Update(next.Kind, next.StartUtc, next.EndUtc, next.StaffId);
                if (row.StaffId is { } staff && !await ActiveStaffAsync(staff))
                    return new CalendarResult.Failed(CalendarFailure.StaffUnavailable);
                var affected = Outstanding;
                if (row.StaffId is { } affectedStaff) affected = affected.Where(a => a.StaffId == affectedStaff);
                if (await affected.AnyAsync(a => a.StartsAt < row.EndsAt && row.StartsAt < a.EndsAt, token))
                    return new CalendarResult.Failed(CalendarFailure.AppointmentConflict);
            }
            return Audit(nameof(ScheduleException), row!.Id, id, next == null);
        }

        private Task<bool> ActiveStaffAsync(Guid staff) =>
            db.StaffMembers.AnyAsync(s => s.BusinessId == businessId && s.Id == staff && s.ArchivedAt == null, token);

        private async Task<CalendarResult.Failed?> CheckRemovedHoursAsync(Guid? staffId, WeeklyWindow? previous, WeeklyWindow? next)
        {
            if (previous is not { } old) return null;
            if (next is { } n && n.IsoWeekday == old.IsoWeekday && n.StartMinute <= old.StartMinute && n.EndMinute >= old.EndMinute)
                return null;

            // Weekly exclusions make this row the only source of its old minutes. Outside that
            // interval nothing is lost. Inside it, only the replacement in the same scope can preserve coverage.
            var preserved = new List<WeeklyWindow>();
            for (short day = 1; day <= 7; day++)
            {
                if (day != old.IsoWeekday) preserved.Add(new(day, 0, 1440));
                else
                {
                    if (old.StartMinute > 0) preserved.Add(new(day, 0, old.StartMinute));
                    if (old.EndMinute < 1440) preserved.Add(new(day, old.EndMinute, 1440));
                }
            }
            if (next.HasValue) preserved.Add(next.Value);
            var coverage = new WeeklyCoverage(preserved);
            var zoneId = await db.BusinessSettings.Where(s => s.BusinessId == businessId).Select(s => s.TimeZone).SingleOrDefaultAsync(token);
            if (zoneId == null || !TimeZoneInfo.TryFindSystemTimeZoneById(zoneId, out var zone) || !zone.HasIanaId)
                return new CalendarResult.Failed(CalendarFailure.TimeZoneUnavailable);
            var affected = Outstanding;
            if (staffId.HasValue) affected = affected.Where(a => a.StaffId == staffId.Value);
            var periods = affected.Select(a => new { a.StartsAt, a.EndsAt }).AsAsyncEnumerable();
            await foreach (var period in periods.WithCancellation(token))
                if (!coverage.Covers(zone, period.StartsAt, period.EndsAt))
                    return new CalendarResult.Failed(CalendarFailure.AppointmentConflict);
            return null;
        }

        private CalendarResult.Applied Audit(string target, Guid key, Guid? existingId, bool deleted)
        {
            var action = deleted ? AuditAction.Deleted : existingId.HasValue ? AuditAction.Updated : AuditAction.Created;
            db.Add(new AuditLog(businessId, action, target, new Dictionary<string, Guid> { ["business_id"] = businessId, ["id"] = key }, actor, now));
            return new CalendarResult.Applied(key);
        }
    }
}
