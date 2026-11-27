using BusinessCore.Domain.Veterinary;
using BusinessCore.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using VetPooint.Web.Infrastructure;
using VetPooint.Web.Models;

namespace VetPooint.Web.Services;

// Read models for the public catalog (services, vets, clinic). Core catalog services are staff-gated, so public reads go direct.
public sealed class CatalogQueries(BusinessCoreDbContext db, ClinicContext clinic)
{
    public async Task<List<ServiceDto>> ServicesAsync()
    {
        var bid = clinic.BusinessId;
        var currency = await clinic.GetCurrencyAsync();
        var services = await db.Services.AsNoTracking()
            .Where(s => s.BusinessId == bid && s.ArchivedAt == null).OrderBy(s => s.Name).ToListAsync();
        var profiles = await db.ServiceProfiles.AsNoTracking().Where(p => p.BusinessId == bid)
            .ToDictionaryAsync(p => p.ServiceId);
        return services.Select(s =>
        {
            profiles.TryGetValue(s.Id, out var p);
            return new ServiceDto(s.Id, s.Name, s.DurationMinutes, s.Price, currency, p?.Description, p?.Category);
        }).ToList();
    }

    public async Task<ServiceDto?> ServiceAsync(Guid id) => (await ServicesAsync()).FirstOrDefault(s => s.Id == id);

    public async Task<List<VetDto>> VetsAsync()
    {
        var bid = clinic.BusinessId;
        var staff = await db.StaffMembers.AsNoTracking()
            .Where(s => s.BusinessId == bid && s.ArchivedAt == null).OrderBy(s => s.DisplayName).ToListAsync();
        var profiles = await db.StaffProfiles.AsNoTracking().Where(p => p.BusinessId == bid).ToDictionaryAsync(p => p.StaffId);
        var assignments = await db.StaffServices.AsNoTracking()
            .Where(a => a.BusinessId == bid && a.DisabledAt == null).ToListAsync();
        var serviceNames = await db.Services.AsNoTracking().Where(s => s.BusinessId == bid && s.ArchivedAt == null)
            .ToDictionaryAsync(s => s.Id, s => s.Name);
        var userIds = staff.Where(s => s.UserId != null).Select(s => s.UserId!.Value).ToList();
        var emails = await db.Users.AsNoTracking().Where(u => userIds.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.Email);
        return staff.Select(s =>
        {
            profiles.TryGetValue(s.Id, out var p);
            var ids = assignments.Where(a => a.StaffId == s.Id && serviceNames.ContainsKey(a.ServiceId))
                .Select(a => a.ServiceId).ToList();
            var names = ids.Select(i => serviceNames[i]).OrderBy(n => n).ToList();
            string? email = null;
            if (s.UserId is { } uid) emails.TryGetValue(uid, out email);
            return new VetDto(s.Id, s.DisplayName, p?.Title, p?.Specialty, p?.Phone, p?.Bio, email, ids, names);
        }).ToList();
    }

    public async Task<VetDto?> VetAsync(Guid id) => (await VetsAsync()).FirstOrDefault(v => v.Id == id);

    public async Task<Guid?> StaffIdForUserAsync(Guid userId)
    {
        var bid = clinic.BusinessId;
        return await db.StaffMembers.AsNoTracking()
            .Where(s => s.BusinessId == bid && s.UserId == userId && s.ArchivedAt == null)
            .Select(s => (Guid?)s.Id).FirstOrDefaultAsync();
    }

    public async Task<Guid?> CustomerIdForUserAsync(Guid userId)
    {
        var bid = clinic.BusinessId;
        return await db.Customers.AsNoTracking()
            .Where(c => c.BusinessId == bid && c.UserId == userId && c.ArchivedAt == null)
            .Select(c => (Guid?)c.Id).FirstOrDefaultAsync();
    }

    public async Task<ClinicDto> ClinicAsync()
    {
        var bid = clinic.BusinessId;
        var business = await db.Businesses.AsNoTracking().FirstOrDefaultAsync(b => b.Id == bid);
        var profile = await db.ClinicProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.BusinessId == bid);
        var zone = await clinic.GetZoneAsync();
        var currency = await clinic.GetCurrencyAsync();
        return new ClinicDto(business?.Name ?? "VET POOINT", profile?.Phone ?? "", profile?.Address ?? "",
            profile?.Email, profile?.HoursText, profile?.About, zone.Id, currency);
    }

    public static string SpeciesLabel(PetSpecies species) => species switch
    {
        PetSpecies.Dog => "Köpek",
        PetSpecies.Cat => "Kedi",
        PetSpecies.Bird => "Kuş",
        PetSpecies.Rabbit => "Tavşan",
        _ => "Diğer"
    };

    public static string GenderLabel(PetGender gender) => gender switch
    {
        PetGender.Male => "Erkek",
        PetGender.Female => "Dişi",
        _ => "Belirtilmedi"
    };

    public static string AgeText(DateOnly? birth, DateOnly today)
    {
        if (birth is not { } b) return "Yaş bilinmiyor";
        var months = (today.Year - b.Year) * 12 + today.Month - b.Month - (today.Day < b.Day ? 1 : 0);
        if (months < 0) months = 0;
        if (months < 12) return months + " aylık";
        return months / 12 + " yaş";
    }
}
