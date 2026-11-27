using BusinessCore.Domain.Businesses;
using BusinessCore.Domain.Scheduling;
using BusinessCore.Domain.Staff;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BusinessCore.Infrastructure.Persistence.Configurations;

internal sealed class ScheduleExceptionConfiguration : IEntityTypeConfiguration<ScheduleException>
{
    public void Configure(EntityTypeBuilder<ScheduleException> builder)
    {
        builder.ToTable("schedule_exception", table =>
        {
            table.HasCheckConstraint("ck_schedule_exception_period", "isfinite(starts_at) AND isfinite(ends_at) AND ends_at > starts_at");
            table.HasCheckConstraint("ck_schedule_exception_scope",
                "(staff_id IS NULL AND kind IN ('Holiday', 'Closure')) OR (staff_id IS NOT NULL AND kind = 'Absence')");
        });
        builder.HasKey(x => new { x.BusinessId, x.Id }).HasName("pk_schedule_exception");
        builder.Property(x => x.BusinessId).HasColumnName("business_id");
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.StaffId).HasColumnName("staff_id");
        builder.Property(x => x.Kind).HasColumnName("kind").HasConversion<string>().HasColumnType("text");
        builder.Property(x => x.StartsAt).HasColumnName("starts_at").HasColumnType("timestamp with time zone");
        builder.Property(x => x.EndsAt).HasColumnName("ends_at").HasColumnType("timestamp with time zone");
        builder.HasOne<Business>().WithMany().HasForeignKey(x => x.BusinessId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<StaffMember>().WithMany().HasForeignKey(x => new { x.BusinessId, x.StaffId })
            .IsRequired(false).OnDelete(DeleteBehavior.Restrict);
    }
}
