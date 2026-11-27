namespace BusinessCore.Infrastructure.Identity;

internal static class MembershipPermissions
{
    internal static readonly Guid OwnerRoleId = Guid.Parse("d9130ad6-3483-4a5c-a0a1-07ec20c73bf1");
    internal const string Manage = "business.memberships.manage";

    // A business-wide booking grant can delegate the same action on a narrower set of appointments.
    internal static bool CanDelegate(IReadOnlySet<string> actorGrants, string permission) =>
        actorGrants.Contains(permission) || permission switch
        {
            BookingPermissions.Self => actorGrants.Contains(BookingPermissions.Schedule),
            BookingPermissions.CancelSelf or BookingPermissions.ManageAssigned => actorGrants.Contains(BookingPermissions.Manage),
            _ => false
        };
}
