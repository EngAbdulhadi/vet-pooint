using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BusinessCore.Infrastructure.Persistence;

public sealed class AppointmentOverlapException : Exception
{
    internal AppointmentOverlapException(DbUpdateException cause)
        : base("The staff member already has an appointment during that interval.", cause) { }

    internal static bool Matches(DbUpdateException error) =>
        error.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.ExclusionViolation,
            ConstraintName: "ex_appointment_staff_overlap"
        };
}
