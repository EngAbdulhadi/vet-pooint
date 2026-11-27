using System.Text.Json;

namespace BusinessCore.Domain.Audit;

public enum AuditAction
{
    Created = 1, Updated, Archived, Reactivated, Revoked, Disabled, StatusChanged, Deleted
}

public sealed class AuditLog
{
    private AuditLog() { }

    // Only the business and target identifiers can enter the audit payload.
    public AuditLog(Guid businessId, AuditAction action, string targetType,
        IReadOnlyDictionary<string, Guid> targetKey, Guid? actorUserId = null, DateTimeOffset? occurredAt = null)
    {
        if (businessId == Guid.Empty) throw new ArgumentException("Business ID is required.", nameof(businessId));
        if (actorUserId == Guid.Empty) throw new ArgumentException("Actor ID must be nonempty.", nameof(actorUserId));
        if (!Enum.IsDefined(action)) throw new ArgumentOutOfRangeException(nameof(action));

        string[] keyFields = targetType switch
        {
            "Business" => ["id"],
            "BusinessSettings" => ["business_id"],
            "BusinessMembership" => ["business_id", "user_id"],
            "StaffService" => ["business_id", "staff_id", "service_id"],
            "Customer" or "StaffMember" or "Service" or "Appointment" or
            "BusinessWorkingHour" or "StaffWorkingHour" or "ScheduleException" => ["business_id", "id"],
            _ => throw new ArgumentOutOfRangeException(nameof(targetType))
        };

        if (targetKey.Count != keyFields.Length)
            throw new ArgumentException("Expected only the target's primary key fields.", nameof(targetKey));

        var keys = new Dictionary<string, Guid>();
        foreach (var field in keyFields)
        {
            if (!targetKey.TryGetValue(field, out var id) || id == Guid.Empty)
                throw new ArgumentException("Expected a nonempty target identifier.", nameof(targetKey));
            if ((field == "business_id" || targetType == "Business") && id != businessId)
                throw new ArgumentException("Audit target belongs to another business.", nameof(targetKey));
            keys.Add(field, id);
        }

        Id = Guid.CreateVersion7();
        BusinessId = businessId;
        Action = action.ToString();
        TargetType = targetType;
        TargetKey = JsonSerializer.Serialize(keys);
        ActorUserId = actorUserId;
        OccurredAt = occurredAt?.UtcDateTime ?? DateTime.UtcNow;
    }

    public Guid BusinessId { get; private set; }
    public Guid Id { get; private set; }
    public DateTime OccurredAt { get; private set; }
    public Guid? ActorUserId { get; private set; }
    public string Action { get; private set; } = null!;
    public string TargetType { get; private set; } = null!;
    public string TargetKey { get; private set; } = null!;
}
