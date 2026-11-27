using System.Text;

namespace BusinessCore.Domain.Staff;

public sealed class StaffMember
{
    private StaffMember() { }

    public StaffMember(Guid businessId, string displayName, Guid? userId = null)
    {
        if (businessId == Guid.Empty) throw new ArgumentException("Business ID is required.", nameof(businessId));
        if (userId == Guid.Empty) throw new ArgumentException("A linked user ID must be nonempty.", nameof(userId));
        UserId = userId;

        BusinessId = businessId;
        Id = Guid.CreateVersion7();
        Update(displayName);
    }

    public void Update(string displayName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        displayName = displayName.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(displayName.EnumerateRunes().Count(), 160, nameof(displayName));
        if (displayName.Contains('\0')) throw new ArgumentException("Invalid display name.", nameof(displayName));
        DisplayName = displayName;
    }

    public Guid BusinessId { get; private set; }
    public Guid Id { get; private set; }
    public string DisplayName { get; private set; } = null!;
    public Guid? UserId { get; private set; }
    public DateTime? ArchivedAt { get; private set; }

    public void Archive(DateTimeOffset? at = null)
    {
        ArchivedAt ??= at?.UtcDateTime ?? DateTime.UtcNow;
    }
}
