using System.Globalization;
using BusinessCore.Application.Catalog;
using BusinessCore.Application.Memberships;
using BusinessCore.Application.Scheduling;
using BusinessCore.Domain.Veterinary;
using BusinessCore.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using VetPooint.Web.Infrastructure;
using VetPooint.Web.Models;

namespace VetPooint.Web.Services;

// Admin operations. Whatever BusinessCore already validates (services, assignments, working hours) goes through its services.
public sealed class AdminService(BusinessCoreDbContext db, ClinicContext clinic,
    IServiceCatalogManagementService services, IStaffManagementService staff, IStaffServiceManagementService assignments,
    ICalendarManagementService calendar, IMembershipManagementService memberships)
{
    // ---------- Services (Hizmet)
    public async Task<Result<Guid>> SaveServiceAsync(Guid actor, ServiceForm form)
    {
        var result = await services.ApplyAsync(new ServiceChange.Save(form.Name, form.DurationMinutes, form.Price, form.Id), actor);
        if (result is CatalogResult.Failed failed) return Result<Guid>.Fail(Failure.Invalid, Messages.Describe(failed.Reason));
        var id = result is CatalogResult.Saved saved ? saved.Id : form.Id!.Value;
        var profile = await db.ServiceProfiles.FirstOrDefaultAsync(p => p.BusinessId == clinic.BusinessId && p.ServiceId == id);
        if (profile == null) db.ServiceProfiles.Add(new ServiceProfile(clinic.BusinessId, id, form.Description, form.Category));
        else profile.Update(form.Description, form.Category);
        await db.SaveChangesAsync();
        return Result<Guid>.Success(id);
    }

    public async Task<Result> ArchiveServiceAsync(Guid actor, Guid id)
    {
        var result = await services.ApplyAsync(new ServiceChange.Archive(id), actor);
        return result is CatalogResult.Failed failed ? Result.Fail(Failure.Conflict, Messages.Describe(failed.Reason)) : Result.Success;
    }

    // ---------- Vets (Veteriner)
    public async Task<Result> SyncVetServicesAsync(Guid actor, Guid staffId, IReadOnlyCollection<Guid> desired)
    {
        var current = await assignments.ListAsync(staffId, 1, 100, actor);
        if (current is not AssignmentReadResult.Listed listed) return Result.Fail(Failure.Invalid, "Hizmet atamaları okunamadı.");
        var known = listed.Assignments.ToDictionary(a => a.ServiceId);
        var active = await db.Services.AsNoTracking().Where(s => s.BusinessId == clinic.BusinessId && s.ArchivedAt == null)
            .Select(s => s.Id).ToListAsync();
        var errors = new List<string>();
        foreach (var serviceId in active)
        {
            var wanted = desired.Contains(serviceId);
            known.TryGetValue(serviceId, out var existing);
            AssignmentChange? change = null;
            if (wanted && existing == null) change = new AssignmentChange(staffId, serviceId, AssignmentOperation.Assign);
            else if (wanted && existing!.DisabledAt != null) change = new AssignmentChange(staffId, serviceId, AssignmentOperation.Reactivate);
            else if (!wanted && existing != null && existing.DisabledAt == null) change = new AssignmentChange(staffId, serviceId, AssignmentOperation.Disable);
            if (change == null) continue;
            var applied = await assignments.ApplyAsync(change, actor);
            if (applied is CatalogResult.Failed failed) errors.Add(Messages.Describe(failed.Reason));
        }
        return errors.Count == 0 ? Result.Success : Result.Fail(Failure.Conflict, string.Join(" ", errors.Distinct()));
    }

    public async Task<Result> ArchiveVetAsync(Guid actor, Guid staffId)
    {
        var member = await db.StaffMembers.AsNoTracking().FirstOrDefaultAsync(s => s.BusinessId == clinic.BusinessId && s.Id == staffId);
        var result = await staff.ApplyAsync(new StaffChange.Archive(staffId), actor);
        if (result is CatalogResult.Failed failed) return Result.Fail(Failure.Conflict, Messages.Describe(failed.Reason));
        if (member?.UserId is { } userId) await memberships.ApplyAsync(new MembershipChange.Revoke(userId), actor);
        return Result.Success;
    }

    // ---------- Working hours (shared by the clinic and each vet)
    public async Task<(string?[] Start, string?[] End)> GetHoursAsync(Guid actor, Guid? staffId)
    {
        var start = new string?[7];
        var end = new string?[7];
        var rows = new List<(short Day, short From, short To)>();
        if (staffId is { } sid)
        {
            if (await calendar.ListStaffHoursAsync(sid, 1, 100, actor) is CalendarReadResult.StaffHours hours)
                rows.AddRange(hours.Items.Select(h => (h.IsoWeekday, h.StartMinute, h.EndMinute)));
        }
        else if (await calendar.ListBusinessHoursAsync(1, 100, actor) is CalendarReadResult.BusinessHours businessHours)
        {
            rows.AddRange(businessHours.Items.Select(h => (h.IsoWeekday, h.StartMinute, h.EndMinute)));
        }
        foreach (var row in rows)
        {
            start[row.Day - 1] = Format(row.From);
            end[row.Day - 1] = Format(row.To);
        }
        return (start, end);
    }

    public async Task<Result> SaveHoursAsync(Guid actor, Guid? staffId, string?[] start, string?[] end)
    {
        var wanted = new (short From, short To)?[7];
        for (var day = 0; day < 7; day++)
        {
            var s = day < start.Length ? start[day] : null;
            var e = day < end.Length ? end[day] : null;
            if (string.IsNullOrWhiteSpace(s) && string.IsNullOrWhiteSpace(e)) continue;
            if (!TryParse(s, out var from) || !TryParse(e, out var to) || to <= from)
                return Result.Fail(Failure.Invalid, "Çalışma saatleri geçersiz: her gün için başlangıç bitişten önce olmalı (SS:dd).");
            wanted[day] = (from, to);
        }

        var existing = new List<(Guid Id, short Day)>();
        if (staffId is { } sid)
        {
            if (await calendar.ListStaffHoursAsync(sid, 1, 100, actor) is CalendarReadResult.StaffHours hours)
                existing.AddRange(hours.Items.Select(h => (h.Id, h.IsoWeekday)));
        }
        else if (await calendar.ListBusinessHoursAsync(1, 100, actor) is CalendarReadResult.BusinessHours businessHours)
        {
            existing.AddRange(businessHours.Items.Select(h => (h.Id, h.IsoWeekday)));
        }

        for (short day = 1; day <= 7; day++)
        {
            var rows = existing.Where(r => r.Day == day).ToList();
            var target = wanted[day - 1];
            var keep = target.HasValue && rows.Count > 0 ? rows[0].Id : (Guid?)null;
            foreach (var row in rows.Where(r => r.Id != keep))
            {
                CalendarChange delete = staffId is null ? new CalendarChange.DeleteBusinessHour(row.Id) : new CalendarChange.DeleteStaffHour(row.Id);
                var removed = await calendar.ApplyAsync(delete, actor);
                if (removed is CalendarResult.Failed failed) return Result.Fail(Failure.Conflict, Messages.Describe(failed.Reason));
            }
            if (target is not { } t) continue;
            var window = new WeeklyWindow(day, t.From, t.To);
            CalendarChange set = staffId is { } staff2
                ? new CalendarChange.SetStaffHour(staff2, window, keep)
                : new CalendarChange.SetBusinessHour(window, keep);
            var applied = await calendar.ApplyAsync(set, actor);
            if (applied is CalendarResult.Failed bad) return Result.Fail(Failure.Conflict, Messages.Describe(bad.Reason));
        }
        return Result.Success;
    }

    private static string Format(int minutes) => $"{minutes / 60:00}:{minutes % 60:00}";

    private static bool TryParse(string? text, out short minutes)
    {
        minutes = 0;
        if (!TimeOnly.TryParseExact(text?.Trim(), ["HH:mm", "H:mm"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var time)) return false;
        minutes = (short)(time.Hour * 60 + time.Minute);
        return true;
    }

    // ---------- Clinic profile
    public async Task<Result> SaveClinicAsync(ClinicForm form)
    {
        var bid = clinic.BusinessId;
        var profile = await db.ClinicProfiles.FirstOrDefaultAsync(p => p.BusinessId == bid);
        try
        {
            if (profile == null)
            {
                profile = new ClinicProfile(bid, form.Phone, form.Address);
                db.ClinicProfiles.Add(profile);
            }
            profile.Update(form.Phone, form.Address, form.Email, form.HoursText, form.About);
            await db.SaveChangesAsync();
            return Result.Success;
        }
        catch (ArgumentException ex)
        {
            return Result.Fail(Failure.Invalid, ex.Message.Split('\n')[0]);
        }
    }

    public async Task<List<(Guid Id, string Name, string? Email)>> MembersAsync()
    {
        var bid = clinic.BusinessId;
        var rows = await db.Customers.AsNoTracking().Where(c => c.BusinessId == bid && c.ArchivedAt == null && c.UserId != null)
            .OrderBy(c => c.DisplayName).Select(c => new { c.Id, c.DisplayName, c.Email }).ToListAsync();
        return rows.Select(r => (r.Id, r.DisplayName, r.Email)).ToList();
    }
}
