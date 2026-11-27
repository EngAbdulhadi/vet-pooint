using BusinessCore.Domain.Businesses;
using BusinessCore.Domain.Catalog;

namespace BusinessCore.Domain.Appointments;

public enum AppointmentStatus
{
    Pending = 1, Confirmed, Rejected, Cancelled, Completed
}

public sealed class Appointment
{
    private Appointment() { }

    public Appointment(Guid customerId, Guid staffId, Service service, BusinessSettings settings, DateTime startsAt)
    {
        if (customerId == Guid.Empty) throw new ArgumentException("Customer ID is required.", nameof(customerId));
        if (staffId == Guid.Empty) throw new ArgumentException("Staff ID is required.", nameof(staffId));
        if (service.BusinessId != settings.BusinessId) throw new ArgumentException("Settings must belong to the service's business.", nameof(settings));
        if (startsAt.Kind != DateTimeKind.Utc || startsAt.Ticks < TimeSpan.TicksPerMicrosecond)
            throw new ArgumentException("A finite UTC start is required.", nameof(startsAt));

        Id = Guid.CreateVersion7();
        BusinessId = service.BusinessId;
        CustomerId = customerId;
        StaffId = staffId;
        ServiceId = service.Id;
        StartsAt = startsAt.AddTicks(-(startsAt.Ticks % TimeSpan.TicksPerMicrosecond));
        DurationMinutes = service.DurationMinutes;
        EndsAt = StartsAt.AddMinutes(DurationMinutes);
        Price = service.Price;
        Currency = settings.Currency;
        BookingTimeZone = settings.TimeZone;
        var createdAt = DateTime.UtcNow;
        CreatedAt = createdAt.AddTicks(-(createdAt.Ticks % TimeSpan.TicksPerMicrosecond));
        Status = AppointmentStatus.Pending;
        StatusVersion = 1;
    }

    public Guid BusinessId { get; private set; }
    public Guid Id { get; private set; }
    public Guid CustomerId { get; private set; }
    public Guid StaffId { get; private set; }
    public Guid ServiceId { get; private set; }
    public DateTime StartsAt { get; private set; }
    public DateTime EndsAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public AppointmentStatus Status { get; private set; }
    public int StatusVersion { get; private set; }
    public int DurationMinutes { get; private set; }
    public decimal Price { get; private set; }
    public string Currency { get; private set; } = null!;
    public string BookingTimeZone { get; private set; } = null!;

    public static bool CanTransition(AppointmentStatus current, AppointmentStatus target) => (current, target) switch
    {
        (AppointmentStatus.Pending, AppointmentStatus.Confirmed or AppointmentStatus.Rejected or AppointmentStatus.Cancelled) => true,
        (AppointmentStatus.Confirmed, AppointmentStatus.Cancelled or AppointmentStatus.Completed) => true,
        _ => false
    };
}
