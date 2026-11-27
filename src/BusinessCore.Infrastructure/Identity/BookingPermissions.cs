namespace BusinessCore.Infrastructure.Identity;

internal static class BookingPermissions
{
    internal static readonly Guid CustomerRoleId = Guid.Parse("8cdb65e3-19f2-436b-ab51-f1c9bd928c9a");
    internal const string Schedule = "appointments.create";
    internal const string Self = "appointments.create.self";
    internal const string Manage = "appointments.manage";
    internal const string ManageAssigned = "appointments.manage.assigned";
    internal const string CancelSelf = "appointments.cancel.self";
    internal const string ManageCalendar = "calendar.manage";
}
