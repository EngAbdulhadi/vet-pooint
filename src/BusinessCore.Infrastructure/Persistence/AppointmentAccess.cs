using BusinessCore.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;

namespace BusinessCore.Infrastructure.Persistence;

internal static class AppointmentAccess
{
    // The separate first statement must finish before reading membership or appointment state.
    internal static async Task<bool?> LockBusinessAsync(BusinessCoreDbContext db, Guid businessId, CancellationToken token)
    {
        return await db.Database.SqlQuery<bool?>($"""
            SELECT public.lock_active_business({businessId}) AS "Value"
            """).SingleAsync(token);
    }

    internal sealed class ActiveMember
    {
        public Guid UserId { get; init; }
        public Guid RoleId { get; init; }
        public bool EmailConfirmed { get; init; }
    }

    internal static IQueryable<ActiveMember> ActiveMembers(BusinessCoreDbContext db, Guid businessId, DateTimeOffset now) =>
        from membership in db.BusinessMemberships
         join user in db.Users on membership.UserId equals user.Id
         where membership.BusinessId == businessId
             && membership.RevokedAt == null && membership.JoinedAt <= now.UtcDateTime
             && user.EmailConfirmed && !user.TwoFactorEnabled
             && (!user.LockoutEnabled || user.LockoutEnd == null || user.LockoutEnd <= now)
         select new ActiveMember { UserId = membership.UserId, RoleId = membership.RoleId, EmailConfirmed = user.EmailConfirmed };

    internal static Task<List<string>> ReadPermissionsAsync(BusinessCoreDbContext db, Guid businessId, Guid actorId,
        DateTimeOffset now, CancellationToken token) =>
        (from membership in ActiveMembers(db, businessId, now)
         join claim in db.RoleClaims on membership.RoleId equals claim.RoleId
         where membership.UserId == actorId && claim.ClaimType == "permission"
             && (membership.RoleId == BookingPermissions.CustomerRoleId
                 ? membership.EmailConfirmed && (claim.ClaimValue == BookingPermissions.Self || claim.ClaimValue == BookingPermissions.CancelSelf)
                 : claim.ClaimValue != BookingPermissions.Self && claim.ClaimValue != BookingPermissions.CancelSelf)
         select claim.ClaimValue!).ToListAsync(token);
}
