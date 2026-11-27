using BusinessCore.Application.Appointments;
using BusinessCore.Domain.Appointments;
using BusinessCore.Domain.Veterinary;
using BusinessCore.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using VetPooint.Web.Infrastructure;
using VetPooint.Web.Models;

namespace VetPooint.Web.Services;

public sealed record AppointmentQuery(AppointmentStatus? Status = null, DateTime? FromUtc = null, DateTime? ToUtc = null,
    Guid? StaffId = null, Guid? CustomerId = null, string? Text = null, int Page = 1, int PageSize = 100);

// Product-level appointment workflow. Rules (conflicts, permissions, status transitions) stay in BusinessCore.
public sealed class AppointmentFacade(BusinessCoreDbContext db, ClinicContext clinic, CatalogQueries catalog,
    IBookingService booking, IAppointmentReadService reads, IAppointmentStatusService statuses)
{
    public async Task<PagedList<AppointmentDto>> ListAsync(Guid actor, AppointmentQuery query)
    {
        var zone = await clinic.GetZoneAsync();
        var filter = new AppointmentFilter(query.Page, query.PageSize, query.Status, query.CustomerId, query.StaffId, null,
            query.FromUtc, query.ToUtc);
        var result = await reads.ListAsync(filter, actor);
        if (result is not AppointmentReadResult.Listed listed) return new PagedList<AppointmentDto>([], 0);
        var items = await EnrichAsync(listed.Appointments);
        if (!string.IsNullOrWhiteSpace(query.Text))
        {
            var text = query.Text.Trim();
            items = items.Where(i => Contains(i.PetName, text) || Contains(i.CustomerName, text) || Contains(i.StaffName, text)
                || Contains(i.ServiceName, text)).ToList();
        }
        return new PagedList<AppointmentDto>(items, listed.Total);
    }

    private static bool Contains(string? value, string text) =>
        value != null && value.Contains(text, StringComparison.CurrentCultureIgnoreCase);

    public async Task<Result<AppointmentDto>> GetAsync(Guid id, Guid actor)
    {
        var result = await reads.GetAsync(id, actor);
        switch (result)
        {
            case AppointmentReadResult.Found found:
                var list = await EnrichAsync([found.Appointment]);
                return Result<AppointmentDto>.Success(list[0]);
            case AppointmentReadResult.Failed { Reason: AppointmentReadFailure.NotFound }:
                // The core read service hides other people's rows; probe so a foreign id answers 403, not 404.
                var exists = await db.Appointments.AsNoTracking().AnyAsync(a => a.BusinessId == clinic.BusinessId && a.Id == id);
                return exists
                    ? Result<AppointmentDto>.Fail(Failure.Forbidden, "Bu randevuya erişim yetkiniz yok.")
                    : Result<AppointmentDto>.Fail(Failure.NotFound, "Randevu bulunamadı.");
            case AppointmentReadResult.Failed { Reason: AppointmentReadFailure.Forbidden }:
                return Result<AppointmentDto>.Fail(Failure.Forbidden, "Bu randevuya erişim yetkiniz yok.");
            default:
                return Result<AppointmentDto>.Fail(Failure.Invalid, "Randevu okunamadı.");
        }
    }

    private async Task<List<AppointmentDto>> EnrichAsync(IReadOnlyList<AppointmentRecord> records)
    {
        await clinic.GetZoneAsync();
        var bid = clinic.BusinessId;
        var staff = await db.StaffMembers.AsNoTracking().Where(s => s.BusinessId == bid).ToDictionaryAsync(s => s.Id, s => s.DisplayName);
        var services = await db.Services.AsNoTracking().Where(s => s.BusinessId == bid).ToDictionaryAsync(s => s.Id, s => s.Name);
        var customers = await db.Customers.AsNoTracking().Where(c => c.BusinessId == bid).ToDictionaryAsync(c => c.Id, c => c.DisplayName);
        var ids = records.Select(r => r.Id).ToList();
        var details = await db.AppointmentDetails.AsNoTracking().Where(d => d.BusinessId == bid && ids.Contains(d.AppointmentId))
            .ToDictionaryAsync(d => d.AppointmentId);
        var petIds = details.Values.Select(d => d.PetId).Distinct().ToList();
        var pets = await db.Pets.AsNoTracking().Where(p => p.BusinessId == bid && petIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id);
        return records.Select(r =>
        {
            details.TryGetValue(r.Id, out var d);
            Pet? pet = null;
            if (d != null) pets.TryGetValue(d.PetId, out pet);
            return new AppointmentDto(r.Id, r.StartsAtUtc, clinic.ToLocal(r.StartsAtUtc), clinic.ToLocal(r.EndsAtUtc), r.Status,
                r.StatusVersion, r.DurationMinutes, r.Price, r.Currency,
                r.CustomerId, customers.GetValueOrDefault(r.CustomerId, "-"), r.StaffId, staff.GetValueOrDefault(r.StaffId, "-"),
                r.ServiceId, services.GetValueOrDefault(r.ServiceId, "-"),
                pet?.Id, pet?.Name, pet == null ? null : CatalogQueries.SpeciesLabel(pet.Species),
                d?.Reason, d?.RejectionReason, d?.VetNotes);
        }).ToList();
    }

    public async Task<Result<Guid>> BookAsync(Guid actor, string? role, Guid? customerId, Guid petId, Guid serviceId,
        Guid staffId, DateTime startUtc, string? reason)
    {
        var bid = clinic.BusinessId;
        Guid owner;
        if (role == Roles.Member)
        {
            var own = await catalog.CustomerIdForUserAsync(actor);
            if (own is null) return Result<Guid>.Fail(Failure.Forbidden, "Üye kaydınız bulunamadı.");
            owner = own.Value;
        }
        else if (role == Roles.Admin)
        {
            if (customerId is null) return Result<Guid>.Fail(Failure.Invalid, "Üye seçin.");
            owner = customerId.Value;
        }
        else return Result<Guid>.Fail(Failure.Forbidden, "Randevu oluşturma yetkiniz yok.");

        var pet = await db.Pets.AsNoTracking().FirstOrDefaultAsync(p => p.BusinessId == bid && p.Id == petId && p.ArchivedAt == null);
        if (pet == null || pet.CustomerId != owner)
            return Result<Guid>.Fail(Failure.Invalid, "Seçilen hayvan bu üyeye ait değil.");

        startUtc = DateTime.SpecifyKind(startUtc, DateTimeKind.Utc);
        var created = await booking.CreateAsync(new CreateBookingRequest(bid, owner, staffId, serviceId, startUtc, actor));
        if (created is BookingResult.Failed failed)
        {
            var (failure, message) = Messages.Describe(failed);
            return Result<Guid>.Fail(failure, message);
        }
        var ok = (BookingResult.Created)created;
        db.AppointmentDetails.Add(new AppointmentDetail(bid, ok.AppointmentId, petId, reason));
        await db.SaveChangesAsync();
        return Result<Guid>.Success(ok.AppointmentId);
    }

    public async Task<Result> ChangeStatusAsync(Guid actor, Guid appointmentId, AppointmentStatus target, int version,
        string? rejectionReason = null, string? notes = null)
    {
        if (target == AppointmentStatus.Rejected && string.IsNullOrWhiteSpace(rejectionReason))
            return Result.Fail(Failure.Invalid, "Ret nedeni yazmadan randevu reddedilemez.");
        var changed = await statuses.ChangeAsync(new ChangeAppointmentStatus(appointmentId, target, version, actor));
        if (changed is AppointmentStatusResult.Failed failed)
        {
            var (failure, message) = Messages.Describe(failed.Reason);
            return Result.Fail(failure, message);
        }
        var detail = await db.AppointmentDetails.FirstOrDefaultAsync(d => d.BusinessId == clinic.BusinessId && d.AppointmentId == appointmentId);
        if (detail != null)
        {
            if (target == AppointmentStatus.Rejected) detail.SetRejectionReason(rejectionReason!);
            if (target == AppointmentStatus.Completed && !string.IsNullOrWhiteSpace(notes)) detail.SetVetNotes(notes);
            await db.SaveChangesAsync();
        }
        return Result.Success;
    }

    public async Task<Result> SaveNotesAsync(Guid actor, Guid appointmentId, string? notes)
    {
        // Notes are visible only for appointments the actor may read (vets: their own).
        var read = await reads.GetAsync(appointmentId, actor);
        if (read is not AppointmentReadResult.Found)
            return Result.Fail(Failure.Forbidden, "Bu randevuya erişim yetkiniz yok.");
        var detail = await db.AppointmentDetails.FirstOrDefaultAsync(d => d.BusinessId == clinic.BusinessId && d.AppointmentId == appointmentId);
        if (detail == null) return Result.Fail(Failure.NotFound, "Randevu ayrıntısı bulunamadı.");
        detail.SetVetNotes(notes);
        await db.SaveChangesAsync();
        return Result.Success;
    }

    // Reschedule = book the new time first; only then cancel the old appointment, so a conflict never loses the old one.
    public async Task<Result<Guid>> RescheduleAsync(Guid actor, string? role, Guid oldId, Guid serviceId, Guid staffId,
        DateTime startUtc, string? reason)
    {
        var old = await GetAsync(oldId, actor);
        if (!old.Ok) return Result<Guid>.Fail(old.Failure, old.Message ?? "Randevu bulunamadı.");
        var previous = old.Value!;
        if (previous.Status is not (AppointmentStatus.Pending or AppointmentStatus.Confirmed) || previous.StartUtc <= DateTime.UtcNow)
            return Result<Guid>.Fail(Failure.Conflict, "Bu randevu artık değiştirilemez.");
        if (previous.PetId is null) return Result<Guid>.Fail(Failure.Invalid, "Randevuda hayvan bilgisi yok.");
        var created = await BookAsync(actor, role, previous.CustomerId, previous.PetId.Value, serviceId, staffId, startUtc,
            reason ?? previous.Reason);
        if (!created.Ok) return created;
        var cancelled = await ChangeStatusAsync(actor, oldId, AppointmentStatus.Cancelled, previous.StatusVersion);
        if (!cancelled.Ok)
        {
            // Roll the new booking back so the customer is not left with two appointments.
            var fresh = await GetAsync(created.Value, actor);
            if (fresh.Ok) await ChangeStatusAsync(actor, created.Value, AppointmentStatus.Cancelled, fresh.Value!.StatusVersion);
            return Result<Guid>.Fail(cancelled.Failure, cancelled.Message ?? "Eski randevu iptal edilemedi.");
        }
        return created;
    }
}
