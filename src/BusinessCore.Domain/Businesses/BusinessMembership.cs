namespace BusinessCore.Domain.Businesses;

public sealed class BusinessMembership
{
    private BusinessMembership() { }

    public BusinessMembership(Guid businessId, Guid userId, Guid roleId, DateTimeOffset? joinedAt = null)
    {
        if (businessId == Guid.Empty) throw new ArgumentException("Business ID is required.", nameof(businessId));
        if (userId == Guid.Empty) throw new ArgumentException("User ID is required.", nameof(userId));
        if (roleId == Guid.Empty) throw new ArgumentException("Role ID is required.", nameof(roleId));

        BusinessId = businessId;
        UserId = userId;
        RoleId = roleId;
        JoinedAt = joinedAt?.UtcDateTime ?? DateTime.UtcNow;
    }

    public Guid BusinessId { get; private set; }
    public Guid UserId { get; private set; }
    public Guid RoleId { get; private set; }
    public DateTime JoinedAt { get; private set; }
    public DateTime? RevokedAt { get; private set; }

    public void ChangeRole(Guid roleId)
    {
        if (roleId == Guid.Empty) throw new ArgumentException("Role ID is required.", nameof(roleId));
        RoleId = roleId;
    }

    public void Revoke(DateTimeOffset? at = null)
    {
        if (RevokedAt.HasValue) return;
        var instant = at?.UtcDateTime ?? DateTime.UtcNow;
        if (instant < JoinedAt) throw new ArgumentOutOfRangeException(nameof(at));
        RevokedAt = instant;
    }

    public void Reactivate()
    {
        RevokedAt = null;
    }
}
