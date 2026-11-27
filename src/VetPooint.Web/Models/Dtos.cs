using BusinessCore.Domain.Appointments;

namespace VetPooint.Web.Models;

public enum Failure { None, NotFound, Forbidden, Invalid, Conflict }

public sealed record Result(bool Ok, Failure Failure = Failure.None, string? Message = null)
{
    public static Result Success { get; } = new(true);
    public static Result Fail(Failure failure, string message) => new(false, failure, message);
}

public sealed record Result<T>(bool Ok, T? Value, Failure Failure = Failure.None, string? Message = null)
{
    public static Result<T> Success(T value) => new(true, value);
    public static Result<T> Fail(Failure failure, string message) => new(false, default, failure, message);
}

public sealed record ServiceDto(Guid Id, string Name, int DurationMinutes, decimal Price, string Currency,
    string? Description, string? Category);

public sealed record VetDto(Guid Id, string Name, string? Title, string? Specialty, string? Phone, string? Bio,
    string? Email, IReadOnlyList<Guid> ServiceIds, IReadOnlyList<string> ServiceNames);

public sealed record PetDto(Guid Id, Guid CustomerId, string OwnerName, string Name, string Species, string SpeciesLabel,
    string? Breed, DateOnly? BirthDate, string Gender, decimal? WeightKg, string? Color, string? Notes, string AgeText);

public sealed record VaccinationDto(Guid Id, Guid PetId, string VaccineName, DateOnly AdministeredOn, DateOnly? NextDueOn,
    string? StaffName, string? Notes);

public sealed record AppointmentDto(Guid Id, DateTime StartUtc, DateTime StartLocal, DateTime EndLocal,
    AppointmentStatus Status, int StatusVersion, int DurationMinutes, decimal Price, string Currency,
    Guid CustomerId, string CustomerName, Guid StaffId, string StaffName, Guid ServiceId, string ServiceName,
    Guid? PetId, string? PetName, string? PetSpecies, string? Reason, string? RejectionReason, string? VetNotes)
{
    public string ShortId => "#" + Id.ToString("N")[^6..].ToUpperInvariant();
}

public sealed record PagedList<T>(IReadOnlyList<T> Items, int Total);

public sealed record SlotItem(DateTime StartUtc, DateTime StartLocal, bool Free);

public sealed record StaffSlots(Guid StaffId, string StaffName, string? Specialty, IReadOnlyList<SlotItem> Slots);

public sealed record ServiceReportRow(string ServiceName, int Count, decimal Total);

public sealed record ClinicDto(string Name, string Phone, string Address, string? Email, string? HoursText, string? About,
    string TimeZone, string Currency);

public sealed record DashboardDto(int TodayCount, int PendingCount, int MemberCount, decimal MonthRevenue,
    IReadOnlyList<(DateOnly Day, int Count)> Last7Days, IReadOnlyList<AppointmentDto> Today, IReadOnlyList<AppointmentDto> Pending);

public sealed record VaccineSummary(string Text, string Css);
