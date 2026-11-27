using BusinessCore.Domain.Appointments;
using BusinessCore.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using VetPooint.Web.Infrastructure;
using VetPooint.Web.Models;

namespace VetPooint.Web.Services;

public sealed class ReportService(BusinessCoreDbContext db, ClinicContext clinic, AppointmentFacade appointments)
{
    // LINQ aggregation: completed appointments grouped by service (count and revenue).
    public async Task<List<ServiceReportRow>> ByServiceAsync(DateTime fromUtc, DateTime toUtc)
    {
        var bid = clinic.BusinessId;
        var groups = await db.Appointments.AsNoTracking()
            .Where(a => a.BusinessId == bid && a.Status == AppointmentStatus.Completed && a.StartsAt >= fromUtc && a.StartsAt < toUtc)
            .GroupBy(a => a.ServiceId)
            .Select(g => new { ServiceId = g.Key, Count = g.Count(), Total = g.Sum(x => x.Price) })
            .ToListAsync();
        var names = await db.Services.AsNoTracking().Where(s => s.BusinessId == bid).ToDictionaryAsync(s => s.Id, s => s.Name);
        return groups.Select(g => new ServiceReportRow(names.GetValueOrDefault(g.ServiceId, "-"), g.Count, g.Total))
            .OrderByDescending(r => r.Count).ThenBy(r => r.ServiceName).ToList();
    }

    public async Task<(DateTime FromUtc, DateTime ToUtc, DateTime FromLocal)> MonthRangeAsync(int? year, int? month)
    {
        var nowLocal = await clinic.NowLocalAsync();
        var first = new DateTime(year ?? nowLocal.Year, month ?? nowLocal.Month, 1);
        return (clinic.ToUtc(first), clinic.ToUtc(first.AddMonths(1)), first);
    }

    public async Task<DashboardDto> DashboardAsync(Guid actor)
    {
        var bid = clinic.BusinessId;
        var nowLocal = await clinic.NowLocalAsync();
        var todayStart = clinic.ToUtc(nowLocal.Date);
        var todayEnd = clinic.ToUtc(nowLocal.Date.AddDays(1));
        var today = await appointments.ListAsync(actor, new AppointmentQuery(FromUtc: todayStart, ToUtc: todayEnd));
        var todayItems = today.Items.Where(a => a.Status is not (AppointmentStatus.Rejected or AppointmentStatus.Cancelled)).ToList();
        var pending = await appointments.ListAsync(actor, new AppointmentQuery(Status: AppointmentStatus.Pending, PageSize: 20));
        var memberCount = await db.BusinessMemberships.CountAsync(m => m.BusinessId == bid && m.RevokedAt == null
            && m.RoleId == Roles.CustomerRoleId);
        var (monthFrom, monthTo, _) = await MonthRangeAsync(null, null);
        var revenue = (await db.Appointments.AsNoTracking()
            .Where(a => a.BusinessId == bid && a.Status == AppointmentStatus.Completed && a.StartsAt >= monthFrom && a.StartsAt < monthTo)
            .Select(a => (decimal?)a.Price).SumAsync()) ?? 0m;

        var weekStartLocal = nowLocal.Date.AddDays(-6);
        var weekStartUtc = clinic.ToUtc(weekStartLocal);
        var starts = await db.Appointments.AsNoTracking()
            .Where(a => a.BusinessId == bid && a.StartsAt >= weekStartUtc && a.StartsAt < todayEnd
                && a.Status != AppointmentStatus.Rejected && a.Status != AppointmentStatus.Cancelled)
            .Select(a => a.StartsAt).ToListAsync();
        var days = new List<(DateOnly, int)>();
        for (var i = 0; i < 7; i++)
        {
            var day = weekStartLocal.AddDays(i);
            days.Add((DateOnly.FromDateTime(day), starts.Count(s => clinic.ToLocal(s).Date == day)));
        }
        return new DashboardDto(todayItems.Count, pending.Total, memberCount, revenue, days,
            todayItems.OrderBy(a => a.StartUtc).ToList(), pending.Items.OrderBy(a => a.StartUtc).ToList());
    }
}
