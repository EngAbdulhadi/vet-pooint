using BusinessCore.Domain.Veterinary;
using BusinessCore.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using VetPooint.Web.Infrastructure;
using VetPooint.Web.Models;

namespace VetPooint.Web.Services;

// Pets and vaccination records, with ownership rules: members see their own, vets see their patients, admins see all.
public sealed class PetService(BusinessCoreDbContext db, ClinicContext clinic, CatalogQueries catalog)
{
    private PetDto ToDto(Pet p, string ownerName, DateOnly today) => new(p.Id, p.CustomerId, ownerName, p.Name,
        p.Species.ToString(), CatalogQueries.SpeciesLabel(p.Species), p.Breed, p.BirthDate, CatalogQueries.GenderLabel(p.Gender),
        p.WeightKg, p.Color, p.Notes, CatalogQueries.AgeText(p.BirthDate, today));

    public async Task<Dictionary<Guid, VaccineSummary>> SummariesAsync(IEnumerable<Guid> petIds)
    {
        var ids = petIds.ToList();
        var today = await TodayAsync();
        var rows = await db.VaccinationRecords.AsNoTracking()
            .Where(v => v.BusinessId == clinic.BusinessId && ids.Contains(v.PetId)).ToListAsync();
        var result = new Dictionary<Guid, VaccineSummary>();
        foreach (var id in ids)
        {
            var own = rows.Where(r => r.PetId == id).ToList();
            if (own.Count == 0) { result[id] = new VaccineSummary("Aşı kaydı yok", "b-i"); continue; }
            // Only the latest record of each vaccine counts; older ones are superseded.
            var latest = own.GroupBy(r => r.VaccineName).Select(g => g.OrderByDescending(r => r.AdministeredOn).First())
                .Where(r => r.NextDueOn != null).ToList();
            var overdue = latest.Where(r => r.NextDueOn!.Value < today).OrderBy(r => r.NextDueOn).FirstOrDefault();
            var soon = latest.Where(r => r.NextDueOn!.Value >= today && r.NextDueOn.Value <= today.AddDays(60))
                .OrderBy(r => r.NextDueOn).FirstOrDefault();
            if (overdue != null) result[id] = new VaccineSummary("Aşısı gecikmiş: " + overdue.VaccineName, "b-p");
            else if (soon != null)
                result[id] = new VaccineSummary("Sıradaki aşı " + soon.NextDueOn!.Value.ToString("d MMMM", new System.Globalization.CultureInfo("tr-TR")), "b-p");
            else result[id] = new VaccineSummary("Aşıları güncel", "b-o");
        }
        return result;
    }

    private async Task<DateOnly> TodayAsync() => DateOnly.FromDateTime(await clinic.NowLocalAsync());

    public async Task<List<PetDto>> ListAsync(Guid actor, string? role)
    {
        var bid = clinic.BusinessId;
        var today = await TodayAsync();
        IQueryable<Pet> query = db.Pets.AsNoTracking().Where(p => p.BusinessId == bid && p.ArchivedAt == null);
        if (role == Roles.Member)
        {
            var own = await catalog.CustomerIdForUserAsync(actor);
            if (own is null) return [];
            query = query.Where(p => p.CustomerId == own.Value);
        }
        else if (role == Roles.Vet)
        {
            var staffId = await catalog.StaffIdForUserAsync(actor);
            if (staffId is null) return [];
            var sid = staffId.Value;
            query = query.Where(p => db.AppointmentDetails.Any(d => d.BusinessId == bid && d.PetId == p.Id
                && db.Appointments.Any(a => a.BusinessId == bid && a.Id == d.AppointmentId && a.StaffId == sid)));
        }
        else if (role != Roles.Admin) return [];
        var pets = await query.OrderBy(p => p.Name).ToListAsync();
        var owners = await db.Customers.AsNoTracking().Where(c => c.BusinessId == bid).ToDictionaryAsync(c => c.Id, c => c.DisplayName);
        return pets.Select(p => ToDto(p, owners.GetValueOrDefault(p.CustomerId, "-"), today)).ToList();
    }

    private async Task<(Pet? Pet, Failure Failure)> LoadAsync(Guid petId, Guid actor, string? role, bool tracking)
    {
        var bid = clinic.BusinessId;
        var query = tracking ? db.Pets.AsQueryable() : db.Pets.AsNoTracking();
        var pet = await query.FirstOrDefaultAsync(p => p.BusinessId == bid && p.Id == petId && p.ArchivedAt == null);
        if (pet == null) return (null, Failure.NotFound);
        if (role == Roles.Admin) return (pet, Failure.None);
        if (role == Roles.Member)
        {
            var own = await catalog.CustomerIdForUserAsync(actor);
            return own == pet.CustomerId ? (pet, Failure.None) : (null, Failure.Forbidden);
        }
        if (role == Roles.Vet)
        {
            var staffId = await catalog.StaffIdForUserAsync(actor);
            if (staffId is null) return (null, Failure.Forbidden);
            var sid = staffId.Value;
            var treated = await db.AppointmentDetails.AnyAsync(d => d.BusinessId == bid && d.PetId == petId
                && db.Appointments.Any(a => a.BusinessId == bid && a.Id == d.AppointmentId && a.StaffId == sid));
            return treated ? (pet, Failure.None) : (null, Failure.Forbidden);
        }
        return (null, Failure.Forbidden);
    }

    public async Task<Result<PetDto>> GetAsync(Guid petId, Guid actor, string? role)
    {
        var (pet, failure) = await LoadAsync(petId, actor, role, false);
        if (pet == null)
            return Result<PetDto>.Fail(failure, failure == Failure.NotFound ? "Hayvan bulunamadı." : "Bu hayvanın dosyasına erişim yetkiniz yok.");
        var owner = await db.Customers.AsNoTracking().Where(c => c.BusinessId == clinic.BusinessId && c.Id == pet.CustomerId)
            .Select(c => c.DisplayName).FirstOrDefaultAsync() ?? "-";
        return Result<PetDto>.Success(ToDto(pet, owner, await TodayAsync()));
    }

    public async Task<Result<Guid>> CreateAsync(Guid actor, string? role, PetForm form)
    {
        Guid owner;
        if (role == Roles.Member)
        {
            var own = await catalog.CustomerIdForUserAsync(actor);
            if (own is null) return Result<Guid>.Fail(Failure.Forbidden, "Üye kaydınız bulunamadı.");
            owner = own.Value;
        }
        else if (role == Roles.Admin)
        {
            if (form.CustomerId is null) return Result<Guid>.Fail(Failure.Invalid, "Hayvan sahibini seçin.");
            owner = form.CustomerId.Value;
            var exists = await db.Customers.AnyAsync(c => c.BusinessId == clinic.BusinessId && c.Id == owner && c.ArchivedAt == null);
            if (!exists) return Result<Guid>.Fail(Failure.Invalid, "Hayvan sahibi bulunamadı.");
        }
        else return Result<Guid>.Fail(Failure.Forbidden, "Hayvan ekleme yetkiniz yok.");

        try
        {
            var pet = new Pet(clinic.BusinessId, owner, form.Name, form.Species, form.Breed, form.BirthDate, form.Gender,
                form.WeightKg, form.Color, form.Notes);
            db.Pets.Add(pet);
            await db.SaveChangesAsync();
            return Result<Guid>.Success(pet.Id);
        }
        catch (ArgumentException ex)
        {
            return Result<Guid>.Fail(Failure.Invalid, ex.Message);
        }
    }

    public async Task<Result> UpdateAsync(Guid actor, string? role, Guid petId, PetForm form)
    {
        if (role is not (Roles.Member or Roles.Admin)) return Result.Fail(Failure.Forbidden, "Hayvan düzenleme yetkiniz yok.");
        var (pet, failure) = await LoadAsync(petId, actor, role, true);
        if (pet == null) return Result.Fail(failure, "Hayvan bulunamadı veya erişim yetkiniz yok.");
        try
        {
            pet.Update(form.Name, form.Species, form.Breed, form.BirthDate, form.Gender, form.WeightKg, form.Color, form.Notes);
            await db.SaveChangesAsync();
            return Result.Success;
        }
        catch (ArgumentException ex)
        {
            return Result.Fail(Failure.Invalid, ex.Message);
        }
    }

    // "Delete" archives the pet; its vaccination history and appointments stay for the clinic's records.
    public async Task<Result> ArchiveAsync(Guid actor, string? role, Guid petId)
    {
        if (role is not (Roles.Member or Roles.Admin)) return Result.Fail(Failure.Forbidden, "Hayvan silme yetkiniz yok.");
        var (pet, failure) = await LoadAsync(petId, actor, role, true);
        if (pet == null) return Result.Fail(failure, "Hayvan bulunamadı veya erişim yetkiniz yok.");
        var bid = clinic.BusinessId;
        var open = await db.AppointmentDetails.AnyAsync(d => d.BusinessId == bid && d.PetId == petId
            && db.Appointments.Any(a => a.BusinessId == bid && a.Id == d.AppointmentId
                && (a.Status == BusinessCore.Domain.Appointments.AppointmentStatus.Pending
                    || a.Status == BusinessCore.Domain.Appointments.AppointmentStatus.Confirmed)
                && a.StartsAt > DateTime.UtcNow));
        if (open) return Result.Fail(Failure.Conflict, "Bu hayvanın yaklaşan randevusu var. Önce randevuyu iptal edin.");
        pet.Archive();
        await db.SaveChangesAsync();
        return Result.Success;
    }

    public async Task<List<VaccinationDto>> VaccinesAsync(Guid petId)
    {
        var bid = clinic.BusinessId;
        var rows = await db.VaccinationRecords.AsNoTracking().Where(v => v.BusinessId == bid && v.PetId == petId)
            .OrderByDescending(v => v.AdministeredOn).ToListAsync();
        var staff = await db.StaffMembers.AsNoTracking().Where(s => s.BusinessId == bid).ToDictionaryAsync(s => s.Id, s => s.DisplayName);
        return rows.Select(v => new VaccinationDto(v.Id, v.PetId, v.VaccineName, v.AdministeredOn, v.NextDueOn,
            v.StaffId is { } sid ? staff.GetValueOrDefault(sid) : null, v.Notes)).ToList();
    }

    public async Task<Result<Guid>> AddVaccineAsync(Guid actor, string? role, Guid petId, VaccineForm form)
    {
        if (role is not (Roles.Admin or Roles.Vet)) return Result<Guid>.Fail(Failure.Forbidden, "Aşı kaydı ekleme yetkiniz yok.");
        var (pet, failure) = await LoadAsync(petId, actor, role, false);
        if (pet == null) return Result<Guid>.Fail(failure, "Hayvan bulunamadı veya erişim yetkiniz yok.");
        Guid? staffId = role == Roles.Vet ? await catalog.StaffIdForUserAsync(actor) : null;
        try
        {
            var record = new VaccinationRecord(clinic.BusinessId, petId, form.VaccineName, form.AdministeredOn!.Value,
                form.NextDueOn, staffId, form.Notes);
            db.VaccinationRecords.Add(record);
            await db.SaveChangesAsync();
            return Result<Guid>.Success(record.Id);
        }
        catch (ArgumentException ex)
        {
            return Result<Guid>.Fail(Failure.Invalid, ex.Message);
        }
    }

    public async Task<Result> UpdateVaccineAsync(Guid actor, string? role, Guid vaccineId, VaccineForm form)
    {
        if (role is not (Roles.Admin or Roles.Vet)) return Result.Fail(Failure.Forbidden, "Aşı kaydı düzenleme yetkiniz yok.");
        var record = await db.VaccinationRecords.FirstOrDefaultAsync(v => v.BusinessId == clinic.BusinessId && v.Id == vaccineId);
        if (record == null) return Result.Fail(Failure.NotFound, "Aşı kaydı bulunamadı.");
        var (pet, failure) = await LoadAsync(record.PetId, actor, role, false);
        if (pet == null) return Result.Fail(failure, "Bu kayda erişim yetkiniz yok.");
        try
        {
            record.Update(form.VaccineName, form.AdministeredOn!.Value, form.NextDueOn, form.Notes);
            await db.SaveChangesAsync();
            return Result.Success;
        }
        catch (ArgumentException ex)
        {
            return Result.Fail(Failure.Invalid, ex.Message);
        }
    }

    public async Task<Result> DeleteVaccineAsync(Guid actor, string? role, Guid vaccineId)
    {
        if (role is not (Roles.Admin or Roles.Vet)) return Result.Fail(Failure.Forbidden, "Aşı kaydı silme yetkiniz yok.");
        var record = await db.VaccinationRecords.FirstOrDefaultAsync(v => v.BusinessId == clinic.BusinessId && v.Id == vaccineId);
        if (record == null) return Result.Fail(Failure.NotFound, "Aşı kaydı bulunamadı.");
        var (pet, failure) = await LoadAsync(record.PetId, actor, role, false);
        if (pet == null) return Result.Fail(failure, "Bu kayda erişim yetkiniz yok.");
        db.VaccinationRecords.Remove(record);
        await db.SaveChangesAsync();
        return Result.Success;
    }

    public async Task<VaccinationDto?> GetVaccineAsync(Guid vaccineId)
    {
        var all = await db.VaccinationRecords.AsNoTracking()
            .FirstOrDefaultAsync(v => v.BusinessId == clinic.BusinessId && v.Id == vaccineId);
        return all == null ? null : new VaccinationDto(all.Id, all.PetId, all.VaccineName, all.AdministeredOn, all.NextDueOn, null, all.Notes);
    }
}
