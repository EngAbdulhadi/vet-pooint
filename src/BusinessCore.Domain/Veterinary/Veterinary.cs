namespace BusinessCore.Domain.Veterinary;

public enum PetSpecies { Dog = 1, Cat, Bird, Rabbit, Other }

public enum PetGender { Unknown = 0, Male = 1, Female = 2 }

// Product extension: a pet belongs to a customer of the business.
public sealed class Pet
{
    private Pet() { }

    public Pet(Guid businessId, Guid customerId, string name, PetSpecies species, string? breed,
        DateOnly? birthDate, PetGender gender, decimal? weightKg, string? color, string? notes)
    {
        if (businessId == Guid.Empty) throw new ArgumentException("Business ID is required.", nameof(businessId));
        if (customerId == Guid.Empty) throw new ArgumentException("Customer ID is required.", nameof(customerId));
        BusinessId = businessId;
        CustomerId = customerId;
        Id = Guid.CreateVersion7();
        Update(name, species, breed, birthDate, gender, weightKg, color, notes);
    }

    public void Update(string name, PetSpecies species, string? breed, DateOnly? birthDate,
        PetGender gender, decimal? weightKg, string? color, string? notes)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        name = name.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(name.Length, 80, nameof(name));
        if (!Enum.IsDefined(species)) throw new ArgumentOutOfRangeException(nameof(species));
        if (!Enum.IsDefined(gender)) throw new ArgumentOutOfRangeException(nameof(gender));
        if (weightKg is <= 0 or > 200) throw new ArgumentOutOfRangeException(nameof(weightKg), "Weight must be between 0 and 200 kg.");
        if (birthDate is { } born && born > DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)))
            throw new ArgumentOutOfRangeException(nameof(birthDate), "Birth date cannot be in the future.");
        Name = name;
        Species = species;
        Breed = Clean(breed, 80);
        BirthDate = birthDate;
        Gender = gender;
        WeightKg = weightKg is null ? null : decimal.Round(weightKg.Value, 2);
        Color = Clean(color, 80);
        Notes = Clean(notes, 1000);
    }

    private static string? Clean(string? value, int max)
    {
        value = value?.Trim();
        if (string.IsNullOrEmpty(value)) return null;
        return value.Length > max ? value[..max] : value;
    }

    public Guid BusinessId { get; private set; }
    public Guid Id { get; private set; }
    public Guid CustomerId { get; private set; }
    public string Name { get; private set; } = null!;
    public PetSpecies Species { get; private set; }
    public string? Breed { get; private set; }
    public DateOnly? BirthDate { get; private set; }
    public PetGender Gender { get; private set; }
    public decimal? WeightKg { get; private set; }
    public string? Color { get; private set; }
    public string? Notes { get; private set; }
    public DateTime? ArchivedAt { get; private set; }

    public void Archive() => ArchivedAt ??= DateTime.UtcNow;
}

public sealed class VaccinationRecord
{
    private VaccinationRecord() { }

    public VaccinationRecord(Guid businessId, Guid petId, string vaccineName, DateOnly administeredOn,
        DateOnly? nextDueOn, Guid? staffId, string? notes)
    {
        if (businessId == Guid.Empty) throw new ArgumentException("Business ID is required.", nameof(businessId));
        if (petId == Guid.Empty) throw new ArgumentException("Pet ID is required.", nameof(petId));
        if (staffId == Guid.Empty) throw new ArgumentException("Staff ID must be nonempty.", nameof(staffId));
        BusinessId = businessId;
        Id = Guid.CreateVersion7();
        PetId = petId;
        StaffId = staffId;
        Update(vaccineName, administeredOn, nextDueOn, notes);
    }

    public void Update(string vaccineName, DateOnly administeredOn, DateOnly? nextDueOn, string? notes)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(vaccineName);
        vaccineName = vaccineName.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(vaccineName.Length, 120, nameof(vaccineName));
        if (nextDueOn is { } due && due < administeredOn)
            throw new ArgumentOutOfRangeException(nameof(nextDueOn), "Next due date cannot precede the administration date.");
        VaccineName = vaccineName;
        AdministeredOn = administeredOn;
        NextDueOn = nextDueOn;
        notes = notes?.Trim();
        Notes = string.IsNullOrEmpty(notes) ? null : (notes.Length > 500 ? notes[..500] : notes);
    }

    public Guid BusinessId { get; private set; }
    public Guid Id { get; private set; }
    public Guid PetId { get; private set; }
    public string VaccineName { get; private set; } = null!;
    public DateOnly AdministeredOn { get; private set; }
    public DateOnly? NextDueOn { get; private set; }
    public Guid? StaffId { get; private set; }
    public string? Notes { get; private set; }
}

// One row per appointment: the pet, the owner's reason, and the clinical outcome.
public sealed class AppointmentDetail
{
    private AppointmentDetail() { }

    public AppointmentDetail(Guid businessId, Guid appointmentId, Guid petId, string? reason)
    {
        if (businessId == Guid.Empty) throw new ArgumentException("Business ID is required.", nameof(businessId));
        if (appointmentId == Guid.Empty) throw new ArgumentException("Appointment ID is required.", nameof(appointmentId));
        if (petId == Guid.Empty) throw new ArgumentException("Pet ID is required.", nameof(petId));
        BusinessId = businessId;
        AppointmentId = appointmentId;
        PetId = petId;
        Reason = Trim(reason, 500);
    }

    private static string? Trim(string? v, int max)
    {
        v = v?.Trim();
        if (string.IsNullOrEmpty(v)) return null;
        return v.Length > max ? v[..max] : v;
    }

    public void SetRejectionReason(string reason) => RejectionReason = Trim(reason, 500);
    public void SetVetNotes(string? notes) => VetNotes = Trim(notes, 2000);

    public Guid BusinessId { get; private set; }
    public Guid AppointmentId { get; private set; }
    public Guid PetId { get; private set; }
    public string? Reason { get; private set; }
    public string? RejectionReason { get; private set; }
    public string? VetNotes { get; private set; }
}

public sealed class ClinicProfile
{
    private ClinicProfile() { }

    public ClinicProfile(Guid businessId, string phone, string address)
    {
        if (businessId == Guid.Empty) throw new ArgumentException("Business ID is required.", nameof(businessId));
        BusinessId = businessId;
        Update(phone, address, null, null, null);
    }

    public void Update(string phone, string address, string? email, string? hoursText, string? about)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(phone);
        ArgumentException.ThrowIfNullOrWhiteSpace(address);
        Phone = phone.Trim();
        Address = address.Trim();
        Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim();
        HoursText = string.IsNullOrWhiteSpace(hoursText) ? null : hoursText.Trim();
        About = string.IsNullOrWhiteSpace(about) ? null : about.Trim();
    }

    public Guid BusinessId { get; private set; }
    public string Phone { get; private set; } = null!;
    public string Address { get; private set; } = null!;
    public string? Email { get; private set; }
    public string? HoursText { get; private set; }
    public string? About { get; private set; }
}

public sealed class StaffProfile
{
    private StaffProfile() { }

    public StaffProfile(Guid businessId, Guid staffId, string? title, string? specialty, string? phone, string? bio)
    {
        if (businessId == Guid.Empty) throw new ArgumentException("Business ID is required.", nameof(businessId));
        if (staffId == Guid.Empty) throw new ArgumentException("Staff ID is required.", nameof(staffId));
        BusinessId = businessId;
        StaffId = staffId;
        Update(title, specialty, phone, bio);
    }

    public void Update(string? title, string? specialty, string? phone, string? bio)
    {
        static string? C(string? v, int max) { v = v?.Trim(); return string.IsNullOrEmpty(v) ? null : (v.Length > max ? v[..max] : v); }
        Title = C(title, 80);
        Specialty = C(specialty, 120);
        Phone = C(phone, 40);
        Bio = C(bio, 1000);
    }

    public Guid BusinessId { get; private set; }
    public Guid StaffId { get; private set; }
    public string? Title { get; private set; }
    public string? Specialty { get; private set; }
    public string? Phone { get; private set; }
    public string? Bio { get; private set; }
}

public sealed class ServiceProfile
{
    private ServiceProfile() { }

    public ServiceProfile(Guid businessId, Guid serviceId, string? description, string? category)
    {
        if (businessId == Guid.Empty) throw new ArgumentException("Business ID is required.", nameof(businessId));
        if (serviceId == Guid.Empty) throw new ArgumentException("Service ID is required.", nameof(serviceId));
        BusinessId = businessId;
        ServiceId = serviceId;
        Update(description, category);
    }

    public void Update(string? description, string? category)
    {
        static string? C(string? v, int max) { v = v?.Trim(); return string.IsNullOrEmpty(v) ? null : (v.Length > max ? v[..max] : v); }
        Description = C(description, 300);
        Category = C(category, 40);
    }

    public Guid BusinessId { get; private set; }
    public Guid ServiceId { get; private set; }
    public string? Description { get; private set; }
    public string? Category { get; private set; }
}
