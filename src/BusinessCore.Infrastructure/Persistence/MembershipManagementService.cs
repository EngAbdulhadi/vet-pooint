using System.Data;
using System.Data.Common;
using BusinessCore.Application.Memberships;
using BusinessCore.Domain.Audit;
using BusinessCore.Domain.Businesses;
using BusinessCore.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace BusinessCore.Infrastructure.Persistence;

internal sealed class MembershipManagementService(IServiceScopeFactory scopes, string? deploymentBusinessId) : IMembershipManagementService
{
    public Task<MembershipResult> ApplyAsync(MembershipChange change, Guid actorUserId, CancellationToken cancellationToken = default) =>
        change == null ? Task.FromResult<MembershipResult>(Failed(MembershipFailure.InvalidInput))
            : RunAsync(change.UserId, actorUserId, change, cancellationToken);

    public Task<MembershipResult> GetAsync(Guid userId, Guid actorUserId, CancellationToken cancellationToken = default) =>
        RunAsync(userId, actorUserId, null, cancellationToken);

    public async Task<MembershipListResult> ListAsync(int page, int pageSize, Guid actorUserId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (page is < 1 or > 10000 || pageSize is < 1 or > 100)
            return new MembershipListResult.Failed(MembershipFailure.InvalidInput);
        if (!Guid.TryParse(deploymentBusinessId, out var businessId) || businessId == Guid.Empty)
            return new MembershipListResult.Failed(MembershipFailure.BusinessNotConfigured);
        if (actorUserId == Guid.Empty) return new MembershipListResult.Failed(MembershipFailure.Forbidden);

        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BusinessCoreDbContext>();
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
            if (await AppointmentAccess.LockBusinessAsync(db, businessId, cancellationToken) != true)
                return new MembershipListResult.Failed(MembershipFailure.BusinessUnavailable);
            var now = scope.ServiceProvider.GetRequiredService<TimeProvider>().GetUtcNow();
            var active = AppointmentAccess.ActiveMembers(db, businessId, now);
            var actor = await ReadActorAsync(db, active, businessId, actorUserId, now, cancellationToken);
            if (actor == null) return new MembershipListResult.Failed(MembershipFailure.Forbidden);

            var roleIds = await db.BusinessMemberships.Where(m => m.BusinessId == businessId)
                .Select(m => m.RoleId).Distinct().ToArrayAsync(cancellationToken);
            var visibleRoles = await ReadVisibleRoleIdsAsync(db, roleIds, actor, cancellationToken);
            var query = db.BusinessMemberships.AsNoTracking().Where(m => m.BusinessId == businessId
                && visibleRoles.Contains(m.RoleId));
            var total = await query.CountAsync(cancellationToken);
            var rows = await query.OrderBy(m => m.JoinedAt).ThenBy(m => m.UserId)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .Select(m => new MembershipDetails(m.BusinessId, m.UserId, m.RoleId, m.JoinedAt, m.RevokedAt))
                .ToListAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            return new MembershipListResult.Listed(rows, total);
        }
        catch (Exception ex) when (ex is DbException or DbUpdateException)
        {
            scope.ServiceProvider.GetRequiredService<ILogger<MembershipManagementService>>()
                .LogError("Membership read failed ({ErrorType}, SQLSTATE {SqlState}).",
                    ex.GetType().Name, (ex.GetBaseException() as DbException)?.SqlState);
            return new MembershipListResult.Failed(MembershipFailure.StorageFailure);
        }
    }

    public Task<MembershipLookupResult<MembershipAccountOption>> SearchAccountsAsync(string? query, Guid actorUserId,
        CancellationToken cancellationToken = default) => SearchAsync<MembershipAccountOption>(query, 3, actorUserId,
        async (db, _, _, term, token) => await db.Users.AsNoTracking()
            .Where(user => user.Email != null && user.NormalizedEmail != null
                && user.NormalizedEmail.StartsWith(term.ToUpperInvariant())
                && !db.BusinessMemberships.Any(member => member.UserId == user.Id))
            .OrderBy(user => user.NormalizedEmail).ThenBy(user => user.Id).Take(20)
            .Select(user => new MembershipAccountOption(user.Id, user.Email!)).ToListAsync(token), cancellationToken);

    public Task<MembershipLookupResult<MembershipRoleOption>> SearchRolesAsync(string? query, Guid actorUserId,
        CancellationToken cancellationToken = default) => SearchAsync<MembershipRoleOption>(query, 0, actorUserId,
        async (db, _, actor, term, token) =>
        {
            var normalized = term.ToUpperInvariant();
            var exactId = Guid.TryParse(term, out var parsedId) ? parsedId : Guid.Empty;
            var roles = await db.Roles.AsNoTracking()
                .Where(role => role.Name != null && role.NormalizedName != null
                    && (role.Id == exactId || role.NormalizedName.StartsWith(normalized)))
                .OrderBy(role => role.NormalizedName).ThenBy(role => role.Id)
                .Select(role => new MembershipRoleOption(role.Id, role.Name!)).ToListAsync(token);
            var visible = await ReadVisibleRoleIdsAsync(db, roles.Select(role => role.RoleId).ToArray(), actor, token);
            return roles.Where(role => visible.Contains(role.RoleId)).Take(20).ToList();
        }, cancellationToken);

    private async Task<MembershipLookupResult<T>> SearchAsync<T>(string? query, int minimumLength, Guid actorUserId,
        Func<BusinessCoreDbContext, Guid, ActorAccess, string, CancellationToken, Task<IReadOnlyList<T>>> find,
        CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var term = query?.Trim() ?? "";
        if (term.Length < minimumLength || term.Length > 100 || term.Any(char.IsControl))
            return new MembershipLookupResult<T>.Failed(MembershipFailure.InvalidInput);
        if (!Guid.TryParse(deploymentBusinessId, out var businessId) || businessId == Guid.Empty)
            return new MembershipLookupResult<T>.Failed(MembershipFailure.BusinessNotConfigured);
        if (actorUserId == Guid.Empty) return new MembershipLookupResult<T>.Failed(MembershipFailure.Forbidden);

        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BusinessCoreDbContext>();
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, token);
            if (await AppointmentAccess.LockBusinessAsync(db, businessId, token) != true)
                return new MembershipLookupResult<T>.Failed(MembershipFailure.BusinessUnavailable);
            var now = scope.ServiceProvider.GetRequiredService<TimeProvider>().GetUtcNow();
            var active = AppointmentAccess.ActiveMembers(db, businessId, now);
            var actor = await ReadActorAsync(db, active, businessId, actorUserId, now, token);
            if (actor == null) return new MembershipLookupResult<T>.Failed(MembershipFailure.Forbidden);
            var items = await find(db, businessId, actor, term, token);
            await tx.CommitAsync(token);
            return new MembershipLookupResult<T>.Found(items);
        }
        catch (Exception ex) when (ex is DbException or DbUpdateException)
        {
            scope.ServiceProvider.GetRequiredService<ILogger<MembershipManagementService>>()
                .LogError("Membership lookup failed ({ErrorType}, SQLSTATE {SqlState}).",
                    ex.GetType().Name, (ex.GetBaseException() as DbException)?.SqlState);
            return new MembershipLookupResult<T>.Failed(MembershipFailure.StorageFailure);
        }
    }

    private static async Task<HashSet<Guid>> ReadVisibleRoleIdsAsync(BusinessCoreDbContext db, Guid[] roleIds,
        ActorAccess actor, CancellationToken token)
    {
        var claims = await db.RoleClaims.Where(claim => roleIds.Contains(claim.RoleId) && claim.ClaimType == "permission")
            .Select(claim => new { claim.RoleId, Permission = claim.ClaimValue! }).ToListAsync(token);
        return roleIds.Where(roleId => roleId == MembershipPermissions.OwnerRoleId
            ? actor.IsOwner
            : actor.MayManage && claims.Where(claim => claim.RoleId == roleId)
                .All(claim => MembershipPermissions.CanDelegate(actor.Grants, claim.Permission))).ToHashSet();
    }

    private sealed record ActorAccess(bool IsOwner, bool MayManage, HashSet<string> Grants);

    private static async Task<ActorAccess?> ReadActorAsync(BusinessCoreDbContext db,
        IQueryable<AppointmentAccess.ActiveMember> active, Guid businessId, Guid actorId,
        DateTimeOffset now, CancellationToken token)
    {
        var actor = await active.SingleOrDefaultAsync(m => m.UserId == actorId, token);
        if (actor == null) return null;
        var grants = (await AppointmentAccess.ReadPermissionsAsync(db, businessId, actorId, now, token))
            .ToHashSet(StringComparer.Ordinal);
        var isOwner = actor.RoleId == MembershipPermissions.OwnerRoleId;
        var mayManage = grants.Contains(MembershipPermissions.Manage);
        return isOwner || mayManage ? new ActorAccess(isOwner, mayManage, grants) : null;
    }

    private async Task<MembershipResult> RunAsync(Guid userId, Guid actorId, MembershipChange? change, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (!Guid.TryParse(deploymentBusinessId, out var businessId) || businessId == Guid.Empty)
            return Failed(MembershipFailure.BusinessNotConfigured);
        if (actorId == Guid.Empty) return Failed(MembershipFailure.Forbidden);
        if (userId == Guid.Empty) return Failed(MembershipFailure.InvalidInput);

        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BusinessCoreDbContext>();
        var clock = scope.ServiceProvider.GetRequiredService<TimeProvider>();
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, token);
            if (await AppointmentAccess.LockBusinessAsync(db, businessId, token) != true)
                return Failed(MembershipFailure.BusinessUnavailable);
            var now = clock.GetUtcNow();
            now = now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMicrosecond));
            var active = AppointmentAccess.ActiveMembers(db, businessId, now);
            var actor = await ReadActorAsync(db, active, businessId, actorId, now, token);
            if (actor == null) return Failed(MembershipFailure.Forbidden);
            var ownerRole = MembershipPermissions.OwnerRoleId;
            var isOwner = actor.IsOwner;
            var grants = actor.Grants;
            var mayManage = actor.MayManage;

            var member = await db.BusinessMemberships.FindAsync([businessId, userId], token);
            Guid? requestedRole = change switch
            {
                MembershipChange.Grant grant => grant.RoleId,
                MembershipChange.ChangeRole edit => edit.RoleId,
                _ => null
            };
            if (requestedRole == Guid.Empty) return Failed(MembershipFailure.InvalidInput);
            var ownerOperation = member?.RoleId == ownerRole || requestedRole == ownerRole;
            if (ownerOperation ? !isOwner : !mayManage) return Failed(MembershipFailure.Forbidden);
            if (member == null && change is not MembershipChange.Grant) return Failed(MembershipFailure.MembershipNotFound);
            if (member == null && !await db.Users.AnyAsync(u => u.Id == userId, token)) return Failed(MembershipFailure.UserNotFound);
            if (requestedRole.HasValue && !await db.Roles.AnyAsync(r => r.Id == requestedRole.Value, token))
                return Failed(MembershipFailure.RoleNotFound);

            // Check both the current and proposed non-owner roles, including claims that could become
            // usable later (for example after an email confirmation). A revoked role retains its grants.
            var roleIds = new[] { member?.RoleId, requestedRole }.OfType<Guid>().Where(id => id != ownerRole).Distinct().ToArray();
            var permissions = await db.RoleClaims.Where(c => roleIds.Contains(c.RoleId) && c.ClaimType == "permission")
                .Select(c => new { c.RoleId, Permission = c.ClaimValue! }).ToListAsync(token);
            if (permissions.Any(p => !MembershipPermissions.CanDelegate(grants, p.Permission))) return Failed(MembershipFailure.Forbidden);
            if (change == null) return Success(member!);

            if (member?.RoleId == ownerRole && member.RevokedAt == null &&
                (change is MembershipChange.Revoke || change is MembershipChange.ChangeRole && requestedRole != ownerRole))
            {
                if (!await active.AnyAsync(m => m.UserId != userId && m.RoleId == ownerRole && m.EmailConfirmed, token))
                    return Failed(MembershipFailure.LastActiveOwner);
            }

            AuditAction action;
            switch (change)
            {
                case MembershipChange.Grant grant:
                    if (member != null) return Failed(MembershipFailure.AlreadyExists);
                    member = db.Add(new BusinessMembership(businessId, userId, grant.RoleId, now)).Entity;
                    action = AuditAction.Created;
                    break;
                case MembershipChange.ChangeRole edit:
                    if (member!.RoleId == edit.RoleId) return Failed(MembershipFailure.RoleUnchanged);
                    if (userId == actorId && !isOwner)
                    {
                        var next = permissions.Where(p => p.RoleId == edit.RoleId).Select(p => p.Permission).ToHashSet(StringComparer.Ordinal);
                        if (grants.All(p => MembershipPermissions.CanDelegate(next, p))) return Failed(MembershipFailure.Forbidden);
                    }
                    member.ChangeRole(edit.RoleId);
                    action = AuditAction.Updated;
                    break;
                case MembershipChange.Revoke:
                    if (member!.RevokedAt.HasValue) return Failed(MembershipFailure.AlreadyRevoked);
                    if (member.JoinedAt > now.UtcDateTime) return Failed(MembershipFailure.InvalidInput);
                    member.Revoke(now);
                    action = AuditAction.Revoked;
                    break;
                case MembershipChange.Reactivate:
                    if (member!.RevokedAt == null) return Failed(MembershipFailure.AlreadyActive);
                    member.Reactivate();
                    action = AuditAction.Reactivated;
                    break;
                default:
                    return Failed(MembershipFailure.InvalidInput);
            }

            db.Add(new AuditLog(businessId, action, nameof(BusinessMembership),
                new Dictionary<string, Guid> { ["business_id"] = businessId, ["user_id"] = userId }, actorId, now));
            await db.SaveChangesAsync(token);
            await tx.CommitAsync(token);
            return Success(member);
        }
        catch (Exception ex) when (ex is DbException or DbUpdateException)
        {
            scope.ServiceProvider.GetRequiredService<ILogger<MembershipManagementService>>()
                .LogError("Membership persistence failed ({ErrorType}, SQLSTATE {SqlState}).",
                    ex.GetType().Name, (ex.GetBaseException() as DbException)?.SqlState);
            return Failed(MembershipFailure.StorageFailure);
        }
    }

    private static MembershipResult.Success Success(BusinessMembership m) =>
        new(new MembershipDetails(m.BusinessId, m.UserId, m.RoleId, m.JoinedAt, m.RevokedAt));

    private static MembershipResult.Failed Failed(MembershipFailure reason) => new(reason);
}
