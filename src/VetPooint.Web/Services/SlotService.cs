using BusinessCore.Domain.Appointments;
using BusinessCore.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using VetPooint.Web.Infrastructure;
using VetPooint.Web.Models;

namespace VetPooint.Web.Services;

// Builds the day grid shown while booking. The authoritative check still happens in BusinessCore's booking service.
public sealed class SlotService(BusinessCoreDbContext db, ClinicContext clinic)
{
    public const int StepMinutes = 30;
    private static readonly AppointmentStatus[] Blocking =
        [AppointmentStatus.Pending, AppointmentStatus.Confirmed, AppointmentStatus.Completed];

    public async Task<List<StaffSlots>> GetDayAsync(Guid serviceId, Guid? staffId, DateOnly date)
    {
        var bid = clinic.BusinessId;
        var zone = await clinic.GetZoneAsync();
        var service = await db.Services.AsNoTracking()
            .FirstOrDefaultAsync(s => s.BusinessId == bid && s.Id == serviceId && s.ArchivedAt == null);
        if (service == null) return [];

        var staffQuery = from a in db.StaffServices.AsNoTracking()
                         join s in db.StaffMembers.AsNoTracking() on new { a.BusinessId, Id = a.StaffId } equals new { s.BusinessId, s.Id }
                         where a.BusinessId == bid && a.ServiceId == serviceId && a.DisabledAt == null && s.ArchivedAt == null
                         select s;
        if (staffId is { } only) staffQuery = staffQuery.Where(s => s.Id == only);
        var staff = await staffQuery.OrderBy(s => s.DisplayName).ToListAsync();
        if (staff.Count == 0) return [];
        var staffIds = staff.Select(s => s.Id).ToList();

        var dayStartLocal = date.ToDateTime(TimeOnly.MinValue);
        var dayStartUtc = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(dayStartLocal, DateTimeKind.Unspecified), zone);
        var dayEndUtc = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(dayStartLocal.AddDays(1), DateTimeKind.Unspecified), zone);
        var weekday = (short)(((int)date.DayOfWeek + 6) % 7 + 1);
        var nowUtc = DateTime.UtcNow;

        var business = await db.BusinessWorkingHours.AsNoTracking()
            .Where(h => h.BusinessId == bid && h.IsoWeekday == weekday).ToListAsync();
        var staffHours = await db.StaffWorkingHours.AsNoTracking()
            .Where(h => h.BusinessId == bid && h.IsoWeekday == weekday && staffIds.Contains(h.StaffId)).ToListAsync();
        var exceptions = await db.ScheduleExceptions.AsNoTracking()
            .Where(e => e.BusinessId == bid && e.StartsAt < dayEndUtc && e.EndsAt > dayStartUtc).ToListAsync();
        var booked = await db.Appointments.AsNoTracking()
            .Where(a => a.BusinessId == bid && staffIds.Contains(a.StaffId) && a.StartsAt < dayEndUtc && a.EndsAt > dayStartUtc
                && Blocking.Contains(a.Status))
            .Select(a => new { a.StaffId, a.StartsAt, a.EndsAt }).ToListAsync();
        var profiles = await db.StaffProfiles.AsNoTracking()
            .Where(p => p.BusinessId == bid && staffIds.Contains(p.StaffId)).ToDictionaryAsync(p => p.StaffId);

        var result = new List<StaffSlots>();
        foreach (var member in staff)
        {
            var own = staffHours.Where(h => h.StaffId == member.Id).ToList();
            var slots = new List<SlotItem>();
            for (var minute = 0; minute + service.DurationMinutes <= 1440; minute += StepMinutes)
            {
                var end = minute + service.DurationMinutes;
                if (!business.Any(h => h.StartMinute <= minute && h.EndMinute >= end)) continue;
                if (!own.Any(h => h.StartMinute <= minute && h.EndMinute >= end)) continue;
                var startLocal = dayStartLocal.AddMinutes(minute);
                var startUtc = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(startLocal, DateTimeKind.Unspecified), zone);
                if (startUtc <= nowUtc) continue;
                var endUtc = startUtc.AddMinutes(service.DurationMinutes);
                var blocked = exceptions.Any(e => (e.StaffId == null || e.StaffId == member.Id) && e.StartsAt < endUtc && e.EndsAt > startUtc)
                    || booked.Any(b => b.StaffId == member.Id && b.StartsAt < endUtc && b.EndsAt > startUtc);
                slots.Add(new SlotItem(startUtc, startLocal, !blocked));
            }
            profiles.TryGetValue(member.Id, out var profile);
            result.Add(new StaffSlots(member.Id, member.DisplayName, profile?.Specialty, slots));
        }
        return result;
    }
}
