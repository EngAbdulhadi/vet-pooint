namespace BusinessCore.Domain.Appointments;

public sealed class AppointmentStatusHistory
{
    private AppointmentStatusHistory() { }

    public AppointmentStatusHistory(Guid businessId, Guid appointmentId, int sequence,
        AppointmentStatus? fromStatus, AppointmentStatus toStatus, Guid? actorUserId = null, DateTimeOffset? changedAt = null)
    {
        if (businessId == Guid.Empty) throw new ArgumentException("Business ID is required.", nameof(businessId));
        if (appointmentId == Guid.Empty) throw new ArgumentException("Appointment ID is required.", nameof(appointmentId));
        if (actorUserId == Guid.Empty) throw new ArgumentException("Actor ID must be nonempty.", nameof(actorUserId));
        ArgumentOutOfRangeException.ThrowIfLessThan(sequence, 1);
        BusinessId = businessId;
        AppointmentId = appointmentId;
        Sequence = sequence;
        FromStatus = fromStatus;
        ToStatus = toStatus;
        ActorUserId = actorUserId;
        ChangedAt = changedAt?.UtcDateTime ?? DateTime.UtcNow;
    }

    public Guid BusinessId { get; private set; }
    public Guid AppointmentId { get; private set; }
    public int Sequence { get; private set; }
    public AppointmentStatus? FromStatus { get; private set; }
    public AppointmentStatus ToStatus { get; private set; }
    public DateTime ChangedAt { get; private set; }
    public Guid? ActorUserId { get; private set; }
}
