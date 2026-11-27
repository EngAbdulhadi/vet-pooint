using BusinessCore.Domain.Appointments;
using BusinessCore.Domain.Businesses;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BusinessCore.Infrastructure.Persistence.Configurations;

internal sealed class AppointmentStatusHistoryConfiguration : IEntityTypeConfiguration<AppointmentStatusHistory>
{
    public void Configure(EntityTypeBuilder<AppointmentStatusHistory> builder)
    {
        builder.ToTable("appointment_status_history", table =>
        {
            table.HasCheckConstraint("ck_appointment_history_time", "isfinite(changed_at)");
            table.HasCheckConstraint("ck_appointment_history_transition", """
                (sequence = 1 AND from_status IS NULL AND to_status = 'Pending') OR
                (sequence > 1 AND from_status IS NOT NULL AND (
                    (from_status = 'Pending' AND to_status IN ('Confirmed','Rejected','Cancelled')) OR
                    (from_status = 'Confirmed' AND to_status IN ('Cancelled','Completed'))))
                """);
        });
        builder.HasKey(x => new { x.BusinessId, x.AppointmentId, x.Sequence }).HasName("pk_appointment_status_history");
        builder.Property(x => x.BusinessId).HasColumnName("business_id");
        builder.Property(x => x.AppointmentId).HasColumnName("appointment_id");
        builder.Property(x => x.Sequence).HasColumnName("sequence");
        builder.Property(x => x.ChangedAt).HasColumnName("changed_at");
        builder.Property(x => x.ActorUserId).HasColumnName("actor_user_id");
        builder.Property(x => x.FromStatus).HasColumnName("from_status").HasConversion<string>();
        builder.Property(x => x.ToStatus).HasColumnName("to_status").HasConversion<string>();
        builder.HasOne<Business>().WithMany().HasForeignKey(x => x.BusinessId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<BusinessMembership>().WithMany().HasForeignKey(x => new { x.BusinessId, x.ActorUserId })
            .IsRequired(false).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Appointment>().WithMany().HasForeignKey(x => new { x.BusinessId, x.AppointmentId }).OnDelete(DeleteBehavior.Restrict);
    }
}
