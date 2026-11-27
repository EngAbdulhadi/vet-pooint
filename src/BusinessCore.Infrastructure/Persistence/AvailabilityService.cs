using System.Data;
using BusinessCore.Application.Scheduling;
using Microsoft.EntityFrameworkCore;

namespace BusinessCore.Infrastructure.Persistence;

internal sealed class AvailabilityService(BusinessCoreDbContext db, TimeProvider clock) : IAvailabilityService
{
    public async Task<AvailabilityResult> CheckAsync(Guid businessId, Guid staffId, Guid serviceId,
        DateTime startUtc, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (startUtc.Kind != DateTimeKind.Utc || startUtc == DateTime.MinValue || startUtc == DateTime.MaxValue)
            return new(AvailabilityStatus.InvalidStart, null, null);

        // Match the instant that Appointment will persist at PostgreSQL's microsecond precision.
        startUtc = startUtc.AddTicks(-(startUtc.Ticks % TimeSpan.TicksPerMicrosecond));
        if (startUtc <= clock.GetUtcNow().UtcDateTime)
            return new(AvailabilityStatus.StartNotInFuture, startUtc, null);

        // Separate reads share one snapshot. A transactional caller owns its transaction and locks.
        await using var snapshot = db.Database.CurrentTransaction == null && System.Transactions.Transaction.Current == null
            ? await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, cancellationToken)
            : null;
        var result = await ReadAsync(businessId, staffId, serviceId, startUtc, cancellationToken);
        if (snapshot != null) await snapshot.CommitAsync(cancellationToken);
        return result;
    }

    private async Task<AvailabilityResult> ReadAsync(Guid businessId, Guid staffId, Guid serviceId,
        DateTime startUtc, CancellationToken token)
    {
        var subject = await (
            from business in db.Businesses
            where business.Id == businessId
            from staff in db.StaffMembers.Where(s => s.BusinessId == business.Id && s.Id == staffId).DefaultIfEmpty()
            from service in db.Services.Where(s => s.BusinessId == business.Id && s.Id == serviceId).DefaultIfEmpty()
            select new
            {
                BusinessInactive = business.ArchivedAt != null,
                TimeZone = db.BusinessSettings.Where(s => s.BusinessId == business.Id).Select(s => s.TimeZone).FirstOrDefault(),
                StaffExists = staff != null,
                StaffInactive = staff.ArchivedAt != null,
                Duration = (int?)service.DurationMinutes,
                ServiceInactive = service.ArchivedAt != null,
                Qualified = db.StaffServices.Any(a => a.BusinessId == business.Id && a.StaffId == staffId
                    && a.ServiceId == serviceId && a.DisabledAt == null)
            }).SingleOrDefaultAsync(token);

        DateTime? end = null;
        AvailabilityResult Outcome(AvailabilityStatus status) => new(status, startUtc, end);
        if (subject == null) return Outcome(AvailabilityStatus.BusinessMissing);
        if (subject.Duration is int minutes)
        {
            if (DateTime.MaxValue.Ticks - startUtc.Ticks < minutes * TimeSpan.TicksPerMinute)
                return Outcome(AvailabilityStatus.InvalidStart);
            end = startUtc.AddMinutes(minutes);
        }
        if (subject.BusinessInactive) return Outcome(AvailabilityStatus.BusinessInactive);
        if (!subject.StaffExists) return Outcome(AvailabilityStatus.StaffMissing);
        if (subject.StaffInactive) return Outcome(AvailabilityStatus.StaffInactive);
        if (!end.HasValue) return Outcome(AvailabilityStatus.ServiceMissing);
        if (subject.ServiceInactive) return Outcome(AvailabilityStatus.ServiceInactive);
        if (!subject.Qualified) return Outcome(AvailabilityStatus.StaffNotQualified);
        if (subject.TimeZone == null || !TimeZoneInfo.TryFindSystemTimeZoneById(subject.TimeZone, out var zone) || !zone.HasIanaId)
            return Outcome(AvailabilityStatus.BusinessTimeZoneUnavailable);

        var hours = await db.BusinessWorkingHours.Where(h => h.BusinessId == businessId)
            .Select(h => new { Staff = false, h.IsoWeekday, h.StartMinute, h.EndMinute })
            .Concat(db.StaffWorkingHours.Where(h => h.BusinessId == businessId && h.StaffId == staffId)
                .Select(h => new { Staff = true, h.IsoWeekday, h.StartMinute, h.EndMinute }))
            .ToListAsync(token);
        var calendars = hours.ToLookup(h => h.Staff, h => new WeeklyWindow(h.IsoWeekday, h.StartMinute, h.EndMinute));
        if (!WeeklyCoverage.Covers(calendars[false], zone, startUtc, end.Value)) return Outcome(AvailabilityStatus.OutsideBusinessHours);
        if (!WeeklyCoverage.Covers(calendars[true], zone, startUtc, end.Value)) return Outcome(AvailabilityStatus.OutsideStaffHours);

        // These expressions match the partial GiST indexes for exceptions and reserved appointments.
        var blockers = await db.Database.SqlQuery<Blockers>($"""
            SELECT EXISTS (
                SELECT 1 FROM schedule_exception
                WHERE business_id = {businessId} AND staff_id IS NULL
                  AND tstzrange(starts_at, ends_at, '[)') && tstzrange({startUtc}, {end.Value}, '[)')
            ) AS "BusinessClosure", EXISTS (
                SELECT 1 FROM schedule_exception
                WHERE business_id = {businessId} AND staff_id = {staffId}
                  AND tstzrange(starts_at, ends_at, '[)') && tstzrange({startUtc}, {end.Value}, '[)')
            ) AS "StaffAbsence", EXISTS (
                SELECT 1 FROM appointment
                WHERE business_id = {businessId} AND staff_id = {staffId}
                  AND status IN ('Pending', 'Confirmed', 'Completed')
                  AND tstzrange(starts_at, ends_at, '[)') && tstzrange({startUtc}, {end.Value}, '[)')
            ) AS "Booking"
            """).SingleAsync(token);
        if (blockers.BusinessClosure) return Outcome(AvailabilityStatus.BusinessClosure);
        if (blockers.StaffAbsence) return Outcome(AvailabilityStatus.StaffAbsence);
        if (blockers.Booking) return Outcome(AvailabilityStatus.AppointmentConflict);
        return Outcome(AvailabilityStatus.Available);
    }

    private sealed class Blockers
    {
        public bool BusinessClosure { get; init; }
        public bool StaffAbsence { get; init; }
        public bool Booking { get; init; }
    }
}
