using BusinessCore.Domain.Appointments;

namespace VetPooint.Web.Models;

public sealed class HomeVm
{
    public ClinicDto Clinic { get; init; } = null!;
    public List<VetDto> Vets { get; init; } = [];
    public List<ServiceDto> Services { get; init; } = [];
    public ServiceDto? Service { get; init; }
    public DateOnly? Date { get; init; }
    public List<StaffSlots> Slots { get; init; } = [];
}

public sealed class ServicesVm
{
    public List<ServiceDto> Services { get; init; } = [];
    public List<string> Categories { get; init; } = [];
    public string? Category { get; init; }
}

public sealed class BookingVm
{
    public List<ServiceDto> Services { get; init; } = [];
    public List<PetDto> Pets { get; init; } = [];
    public List<VetDto> Vets { get; init; } = [];
    public List<(Guid Id, string Name, string? Email)> Members { get; init; } = [];
    public bool IsAdmin { get; init; }
    public Guid? ServiceId { get; init; }
    public Guid? PetId { get; init; }
    public Guid? StaffId { get; init; }
    public Guid? CustomerId { get; init; }
    public Guid? RescheduleId { get; init; }
    public DateOnly Date { get; init; }
    public DateOnly Today { get; init; }
    public List<DateOnly> Days { get; init; } = [];
    public List<StaffSlots> Slots { get; init; } = [];
    public ServiceDto? Service { get; init; }
    public PetDto? Pet { get; init; }
    public VetDto? Vet { get; init; }
    public string? Reason { get; init; }
    public int Step => Service == null ? 1 : Pet == null ? 2 : Vet == null ? 3 : 4;
}

public sealed class MyAppointmentsVm
{
    public List<AppointmentDto> Upcoming { get; init; } = [];
    public List<AppointmentDto> Past { get; init; } = [];
}

public sealed class PetCardVm
{
    public PetDto Pet { get; init; } = null!;
    public VaccineSummary Summary { get; init; } = null!;
}

public sealed class PetsVm
{
    public List<PetCardVm> Pets { get; init; } = [];
    public PetForm NewPet { get; init; } = new();
    public Guid? ConfirmDelete { get; init; }
    public string? Text { get; init; }
    public int Total { get; init; }
}

public sealed class PetDetailVm
{
    public PetDto Pet { get; init; } = null!;
    public List<VaccinationDto> Vaccines { get; init; } = [];
    public VaccineSummary Summary { get; init; } = null!;
    public AppointmentDto? Next { get; init; }
    public AppointmentDto? LastNote { get; init; }
    public bool CanEdit { get; init; }
    public bool CanAddVaccine { get; init; }
    public VaccineForm VaccineForm { get; init; } = new();
    public string BackUrl { get; init; } = "/Hayvanlarim";
}

public sealed class PetFormVm
{
    public PetForm Form { get; init; } = new();
    public Guid? PetId { get; init; }
    public List<(Guid Id, string Name, string? Email)> Members { get; init; } = [];
    public bool IsAdmin { get; init; }
}

public sealed class VetPanelVm
{
    public DashboardDto Dash { get; init; } = null!;
    public AppointmentDto? Selected { get; init; }
}

public sealed class AppointmentListVm
{
    public List<AppointmentDto> Items { get; init; } = [];
    public AppointmentStatus? Status { get; init; }
    public string? Text { get; init; }
    public int Total { get; init; }
    public int PendingCount { get; init; }
    public AppointmentDto? Rejecting { get; init; }
}

public sealed class VetListVm
{
    public List<VetDto> Vets { get; init; } = [];
}

public sealed class VetEditVm
{
    public VetForm Form { get; init; } = new();
    public List<ServiceDto> Services { get; init; } = [];
    public bool IsNew { get; init; }
}

public sealed class ServicesAdminVm
{
    public List<ServiceDto> Services { get; init; } = [];
    public ServiceForm Form { get; init; } = new();
    public bool Editing { get; init; }
}

public sealed class PetsAdminVm
{
    public string? Text { get; init; }
    public List<PetDto> Pets { get; init; } = [];
    public Dictionary<Guid, string> LastVaccine { get; init; } = [];
    public PetDto? Selected { get; init; }
    public List<VaccinationDto> Vaccines { get; init; } = [];
    public VaccineForm Form { get; init; } = new();
}

public sealed class ClinicVm
{
    public ClinicForm Form { get; init; } = new();
    public ClinicDto Clinic { get; init; } = null!;
}

public sealed class ReportVm
{
    public List<ServiceReportRow> Rows { get; init; } = [];
    public DateTime Month { get; init; }
}
