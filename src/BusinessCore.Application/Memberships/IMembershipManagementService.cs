namespace BusinessCore.Application.Memberships;

public abstract record MembershipChange(Guid UserId)
{
    public sealed record Grant(Guid UserId, Guid RoleId) : MembershipChange(UserId);
    public sealed record ChangeRole(Guid UserId, Guid RoleId) : MembershipChange(UserId);
    public sealed record Revoke(Guid UserId) : MembershipChange(UserId);
    public sealed record Reactivate(Guid UserId) : MembershipChange(UserId);
}

public sealed record MembershipDetails(Guid BusinessId, Guid UserId, Guid RoleId, DateTime JoinedAtUtc, DateTime? RevokedAtUtc);

public enum MembershipFailure
{
    BusinessNotConfigured, BusinessUnavailable, Forbidden, InvalidInput, UserNotFound, RoleNotFound,
    MembershipNotFound, AlreadyExists, AlreadyActive, AlreadyRevoked, RoleUnchanged, LastActiveOwner, StorageFailure
}

public abstract record MembershipResult
{
    public sealed record Success(MembershipDetails Membership) : MembershipResult;
    public sealed record Failed(MembershipFailure Reason) : MembershipResult;
}

public abstract record MembershipListResult
{
    public sealed record Listed(IReadOnlyList<MembershipDetails> Memberships, int Total) : MembershipListResult;
    public sealed record Failed(MembershipFailure Reason) : MembershipListResult;
}

public sealed record MembershipAccountOption(Guid UserId, string Email);
public sealed record MembershipRoleOption(Guid RoleId, string Name);

public abstract record MembershipLookupResult<T>
{
    public sealed record Found(IReadOnlyList<T> Items) : MembershipLookupResult<T>;
    public sealed record Failed(MembershipFailure Reason) : MembershipLookupResult<T>;
}

public interface IMembershipManagementService
{
    // The authenticated adapter supplies actorUserId separately from the target user's request.
    Task<MembershipResult> ApplyAsync(MembershipChange change, Guid actorUserId, CancellationToken cancellationToken = default);
    Task<MembershipResult> GetAsync(Guid userId, Guid actorUserId, CancellationToken cancellationToken = default);
    Task<MembershipListResult> ListAsync(int page, int pageSize, Guid actorUserId,
        CancellationToken cancellationToken = default);
    Task<MembershipLookupResult<MembershipAccountOption>> SearchAccountsAsync(string? query, Guid actorUserId,
        CancellationToken cancellationToken = default);
    Task<MembershipLookupResult<MembershipRoleOption>> SearchRolesAsync(string? query, Guid actorUserId,
        CancellationToken cancellationToken = default);
}
