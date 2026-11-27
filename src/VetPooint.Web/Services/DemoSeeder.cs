using BusinessCore.Domain.Appointments;
using BusinessCore.Domain.Businesses;
using BusinessCore.Domain.Catalog;
using BusinessCore.Domain.Customers;
using BusinessCore.Domain.Scheduling;
using BusinessCore.Domain.Staff;
using BusinessCore.Domain.Veterinary;
using BusinessCore.Infrastructure.Identity;
using BusinessCore.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetPooint.Web.Infrastructure;

namespace VetPooint.Web.Services;

// Creates the demo clinic once (only when the database holds no business yet). Development only.
public sealed class DemoSeeder(BusinessCoreDbContext db, UserManager<ApplicationUser> users, IConfiguration configuration)
{
    private Guid bid;
    private string password = "Demo123!";

    public async Task SeedAsync()
    {
        if (!Guid.TryParse(configuration["BusinessCore:BusinessId"], out bid) || bid == Guid.Empty) return;
        if (await db.Businesses.AnyAsync()) return;
        password = configuration["Seed:DemoPassword"] ?? password;
        var zoneId = configuration["Clinic:TimeZone"] ?? "Europe/Istanbul";
        var business = new Business(bid, configuration["Clinic:Name"] ?? "VET POOINT", zoneId, configuration["Clinic:Currency"] ?? "TRY");
        var zone = TimeZoneInfo.FindSystemTimeZoneById(business.Settings.TimeZone);

        await using var tx = await db.Database.BeginTransactionAsync();
        db.Businesses.Add(business);
        await db.SaveChangesAsync();

        // Accounts and memberships
        var admin = await CreateUserAsync("admin@vetpooint.example", "0500 000 00 00");
        var elifUser = await CreateUserAsync("elif@vetpooint.example", "0500 000 00 01");
        var mehmetUser = await CreateUserAsync("mehmet@vetpooint.example", "0500 000 00 02");
        var zeynepUser = await CreateUserAsync("zeynep@vetpooint.example", "0500 000 00 03");
        var ayseUser = await CreateUserAsync("ayse@vetpooint.example", "0532 000 00 01");
        var hasanUser = await CreateUserAsync("hasan@vetpooint.example", "0532 000 00 02");
        var bernaUser = await CreateUserAsync("berna@vetpooint.example", "0532 000 00 03");
        db.BusinessMemberships.Add(new BusinessMembership(bid, admin.Id, Roles.OwnerRoleId));
        foreach (var vet in new[] { elifUser, mehmetUser, zeynepUser })
            db.BusinessMemberships.Add(new BusinessMembership(bid, vet.Id, Roles.StaffRoleId));
        foreach (var member in new[] { ayseUser, hasanUser, bernaUser })
            db.BusinessMemberships.Add(new BusinessMembership(bid, member.Id, Roles.CustomerRoleId));
        await db.SaveChangesAsync();

        db.ClinicProfiles.Add(new ClinicProfile(bid, "0532 267 68 97", "Şeker Mah. Sedat Kirtetepe Cad. No:57/B, Adapazarı / Sakarya"));
        for (short day = 1; day <= 6; day++) db.BusinessWorkingHours.Add(new BusinessWorkingHour(bid, day, 540, 1140));

        // Services
        var catalog = new (string Name, int Minutes, decimal Price, string Category, string Description)[]
        {
            ("Muayene", 30, 500m, "Muayene", "Genel kontrol ve tedavi planı"),
            ("Aşı", 20, 350m, "Aşı", "Karma, kuduz ve parazit aşıları"),
            ("Kısırlaştırma", 90, 3500m, "Cerrahi", "Ameliyat ve kontrol muayenesi"),
            ("Diş temizliği", 45, 1200m, "Muayene", "Tartar temizliği ve ağız bakımı"),
            ("Tıraş ve bakım", 60, 700m, "Bakım", "Banyo, tıraş ve tırnak bakımı"),
            ("Laboratuvar", 20, 450m, "Muayene", "Kan ve idrar tahlili"),
            ("Beslenme danışmanlığı", 20, 300m, "Bakım", "Yaşa ve kiloya uygun mama planı"),
            ("Acil muayene", 30, 900m, "Muayene", "Önce arayın, hazırlıklı bekleyelim")
        };
        var service = new Dictionary<string, Service>();
        foreach (var item in catalog)
        {
            var created = new Service(bid, item.Name, item.Minutes, item.Price);
            service[item.Name] = created;
            db.Services.Add(created);
            db.ServiceProfiles.Add(new ServiceProfile(bid, created.Id, item.Description, item.Category));
        }
        await db.SaveChangesAsync();

        // Vets, their services and weekly hours
        var elif = new StaffMember(bid, "Dr. Elif Yılmaz", elifUser.Id);
        var mehmet = new StaffMember(bid, "Dr. Mehmet Demir", mehmetUser.Id);
        var zeynep = new StaffMember(bid, "Zeynep Kaya", zeynepUser.Id);
        db.StaffMembers.AddRange(elif, mehmet, zeynep);
        await db.SaveChangesAsync();
        db.StaffProfiles.AddRange(
            new StaffProfile(bid, elif.Id, "Veteriner Hekim", "Genel veteriner hekim", "0500 000 00 01", "Kedi ve köpeklerde koruyucu hekimlik ve genel muayene."),
            new StaffProfile(bid, mehmet.Id, "Veteriner Hekim", "Cerrahi", "0500 000 00 02", "Kısırlaştırma ve planlı operasyonlar."),
            new StaffProfile(bid, zeynep.Id, "Bakım Uzmanı", "Bakım", "0500 000 00 03", "Tıraş, banyo ve tırnak bakımı."));
        var assignments = new (StaffMember Staff, string[] Services)[]
        {
            (elif, new[] { "Muayene", "Aşı", "Laboratuvar", "Beslenme danışmanlığı", "Acil muayene" }),
            (mehmet, new[] { "Muayene", "Kısırlaştırma", "Diş temizliği", "Acil muayene" }),
            (zeynep, new[] { "Tıraş ve bakım" })
        };
        foreach (var (member, names) in assignments)
            foreach (var name in names) db.StaffServices.Add(new StaffService(bid, member.Id, service[name].Id));
        for (short day = 1; day <= 6; day++) db.StaffWorkingHours.Add(new StaffWorkingHour(bid, elif.Id, day, 540, 1080));
        for (short day = 1; day <= 5; day++) db.StaffWorkingHours.Add(new StaffWorkingHour(bid, mehmet.Id, day, 600, 1080));
        for (short day = 2; day <= 6; day++) db.StaffWorkingHours.Add(new StaffWorkingHour(bid, zeynep.Id, day, 600, 1080));
        await db.SaveChangesAsync();

        // Customers and pets
        var ayse = new Customer(bid, "Ayşe Korkmaz", ayseUser.Email, "0532 000 00 01", ayseUser.Id);
        var hasan = new Customer(bid, "Hasan Ekin", hasanUser.Email, "0532 000 00 02", hasanUser.Id);
        var berna = new Customer(bid, "Berna Şahin", bernaUser.Email, "0532 000 00 03", bernaUser.Id);
        db.Customers.AddRange(ayse, hasan, berna);
        await db.SaveChangesAsync();
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone));
        var pamuk = new Pet(bid, ayse.Id, "Pamuk", PetSpecies.Cat, "Tekir", new DateOnly(2023, 3, 15), PetGender.Female, 4.2m, "Gri tekir", null);
        var max = new Pet(bid, ayse.Id, "Max", PetSpecies.Dog, "Golden Retriever", new DateOnly(2021, 7, 10), PetGender.Male, 29m, "Altın sarısı", null);
        var luna = new Pet(bid, ayse.Id, "Luna", PetSpecies.Cat, "British Shorthair", new DateOnly(2024, 1, 20), PetGender.Female, 3.8m, "Gri", null);
        var duman = new Pet(bid, hasan.Id, "Duman", PetSpecies.Dog, "Terrier", new DateOnly(2022, 5, 5), PetGender.Male, 9m, "Gri-beyaz", null);
        var karamel = new Pet(bid, berna.Id, "Karamel", PetSpecies.Cat, "Sarman", new DateOnly(2023, 9, 1), PetGender.Male, 4.8m, "Sarı", null);
        db.Pets.AddRange(pamuk, max, luna, duman, karamel);
        await db.SaveChangesAsync();

        db.VaccinationRecords.AddRange(
            new VaccinationRecord(bid, pamuk.Id, "Karma aşı (FVRCP) — yıllık", today.AddYears(-1).AddDays(13), today.AddDays(13), elif.Id, null),
            new VaccinationRecord(bid, pamuk.Id, "Kuduz aşısı", today.AddMonths(-9), today.AddMonths(3), elif.Id, null),
            new VaccinationRecord(bid, pamuk.Id, "İç ve dış parazit", today.AddMonths(-12), null, mehmet.Id, null),
            new VaccinationRecord(bid, max.Id, "Kuduz aşısı", today.AddMonths(-9), today.AddMonths(3), elif.Id, null),
            new VaccinationRecord(bid, max.Id, "Karma aşı (DHPP)", today.AddMonths(-14), today.AddMonths(-2), elif.Id, "Hatırlatma gerekiyor"),
            new VaccinationRecord(bid, luna.Id, "Karma aşı (FVRCP)", today.AddMonths(-5), today.AddMonths(7), elif.Id, null),
            new VaccinationRecord(bid, duman.Id, "Kuduz aşısı", today.AddDays(-24), today.AddYears(1).AddDays(-24), elif.Id, null));
        await db.SaveChangesAsync();

        // Appointments: history, today and upcoming
        var busy = new HashSet<(Guid, DateTime)>();
        bool Works(StaffMember s, DayOfWeek d) =>
            s == mehmet ? d is >= DayOfWeek.Monday and <= DayOfWeek.Friday :
            s == zeynep ? d is >= DayOfWeek.Tuesday and <= DayOfWeek.Saturday : d != DayOfWeek.Sunday;
        DateTime Slot(DateOnly day, int minutes, StaffMember s)
        {
            var local = day.ToDateTime(TimeOnly.MinValue).AddMinutes(minutes);
            var utc = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), zone);
            while (!busy.Add((s.Id, utc))) utc = utc.AddMinutes(30);
            return utc;
        }
        DateOnly Past(int daysAgo, StaffMember s)
        {
            var d = today.AddDays(-daysAgo);
            while (!Works(s, d.DayOfWeek)) d = d.AddDays(-1);
            return d;
        }
        DateOnly Next(int daysAhead, StaffMember s)
        {
            var d = today.AddDays(daysAhead);
            while (!Works(s, d.DayOfWeek)) d = d.AddDays(1);
            return d;
        }
        void AddAppointment(Customer owner, Pet pet, StaffMember vet, string serviceName, DateOnly day, int minutes,
            AppointmentStatus status, string? reason = null, string? notes = null, string? rejection = null)
        {
            var startUtc = Slot(day, minutes, vet);
            var appointment = new Appointment(owner.Id, vet.Id, service[serviceName], business.Settings, startUtc);
            db.Appointments.Add(appointment);
            var detail = new AppointmentDetail(bid, appointment.Id, pet.Id, reason);
            if (rejection != null) detail.SetRejectionReason(rejection);
            if (notes != null) detail.SetVetNotes(notes);
            db.AppointmentDetails.Add(detail);
            var actor = status is AppointmentStatus.Cancelled ? (Guid?)owner.UserId : null;
            var created = startUtc < DateTime.UtcNow ? startUtc.AddDays(-2) : DateTime.UtcNow;
            db.Entry(appointment).Property(a => a.CreatedAt).CurrentValue = created;
            var steps = status switch
            {
                AppointmentStatus.Confirmed => new[] { AppointmentStatus.Confirmed },
                AppointmentStatus.Completed => new[] { AppointmentStatus.Confirmed, AppointmentStatus.Completed },
                AppointmentStatus.Rejected => new[] { AppointmentStatus.Rejected },
                AppointmentStatus.Cancelled => new[] { AppointmentStatus.Cancelled },
                _ => Array.Empty<AppointmentStatus>()
            };
            var from = AppointmentStatus.Pending;
            var version = 1;
            db.AppointmentStatusHistory.Add(new AppointmentStatusHistory(bid, appointment.Id, 1, null, AppointmentStatus.Pending, owner.UserId, created));
            foreach (var step in steps)
            {
                version++;
                db.AppointmentStatusHistory.Add(new AppointmentStatusHistory(bid, appointment.Id, version, from, step,
                    actor ?? admin.Id, created.AddHours(version)));
                from = step;
            }
            db.Entry(appointment).Property(a => a.Status).CurrentValue = status;
            db.Entry(appointment).Property(a => a.StatusVersion).CurrentValue = version;
        }

        var past = new (int DaysAgo, StaffMember Vet, string Service, Customer Owner, Pet Pet, int Minutes, string? Notes)[]
        {
            (1, elif, "Muayene", ayse, pamuk, 600, "Genel durum iyi. Kilo stabil. Diş taşı başlangıç düzeyinde, altı ayda bir kontrol önerildi."),
            (1, elif, "Aşı", hasan, duman, 660, "Aşı sonrası tepki yok."),
            (2, mehmet, "Diş temizliği", ayse, max, 600, "Tartar temizlendi, iki gün yumuşak mama önerildi."),
            (3, elif, "Muayene", berna, karamel, 660, "Hafif sindirim şikâyeti, diyet düzenlendi."),
            (4, mehmet, "Kısırlaştırma", ayse, luna, 840, "Operasyon sorunsuz. Kontrol 10 gün sonra."),
            (5, zeynep, "Tıraş ve bakım", ayse, luna, 630, null),
            (6, elif, "Aşı", ayse, pamuk, 900, null),
            (8, elif, "Muayene", ayse, max, 600, null),
            (9, elif, "Laboratuvar", hasan, duman, 660, "Kan değerleri normal."),
            (10, zeynep, "Tıraş ve bakım", berna, karamel, 780, null),
            (12, mehmet, "Muayene", ayse, max, 600, null),
            (13, elif, "Aşı", ayse, luna, 960, null),
            (15, elif, "Muayene", ayse, pamuk, 600, null)
        };
        foreach (var item in past)
            AddAppointment(item.Owner, item.Pet, item.Vet, item.Service, Past(item.DaysAgo, item.Vet), item.Minutes,
                AppointmentStatus.Completed, notes: item.Notes);
        AddAppointment(ayse, max, mehmet, "Diş temizliği", Past(20, mehmet), 600, AppointmentStatus.Rejected,
            rejection: "Bu saatte ameliyat vardı, lütfen başka bir gün seçin.");
        AddAppointment(ayse, luna, elif, "Aşı", Past(30, elif), 960, AppointmentStatus.Cancelled);

        var nowLocal = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone);
        if (Works(elif, today.DayOfWeek))
        {
            if (nowLocal.Hour >= 11) AddAppointment(berna, karamel, elif, "Muayene", today, 570, AppointmentStatus.Completed, notes: "Kontrol muayenesi tamamlandı.");
            if (nowLocal.Hour < 15) AddAppointment(hasan, duman, elif, "Muayene", today, 1020, AppointmentStatus.Confirmed, "Topallama şikâyeti");
        }
        AddAppointment(ayse, max, mehmet, "Muayene", Next(3, mehmet), 660, AppointmentStatus.Pending, "Yemek yemiyor");
        AddAppointment(ayse, pamuk, elif, "Aşı", Next(7, elif), 870, AppointmentStatus.Confirmed, "Yıllık karma aşı");
        AddAppointment(ayse, luna, mehmet, "Diş temizliği", Next(14, mehmet), 600, AppointmentStatus.Confirmed);
        AddAppointment(berna, karamel, elif, "Aşı", Next(4, elif), 570, AppointmentStatus.Pending);
        AddAppointment(hasan, duman, elif, "Muayene", Next(4, elif), 840, AppointmentStatus.Pending, "Kaşıntı");
        AddAppointment(berna, karamel, elif, "Muayene", Next(1, elif), 600, AppointmentStatus.Confirmed);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    private async Task<ApplicationUser> CreateUserAsync(string email, string phone)
    {
        var user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, PhoneNumber = phone };
        var result = await users.CreateAsync(user, password);
        if (!result.Succeeded)
            throw new InvalidOperationException("Demo user could not be created: " + string.Join(", ", result.Errors.Select(e => e.Code)));
        return user;
    }
}
