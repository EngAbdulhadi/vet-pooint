using BusinessCore.Domain.Businesses;
using BusinessCore.Domain.Scheduling;
using BusinessCore.Domain.Staff;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BusinessCore.Infrastructure.Persistence.Configurations;

internal sealed class StaffWorkingHourConfiguration : IEntityTypeConfiguration<StaffWorkingHour>
{
    public void Configure(EntityTypeBuilder<StaffWorkingHour> builder)
    {
        builder.ToTable("staff_working_hour", table =>
        {
            table.HasCheckConstraint("ck_staff_working_hour_weekday", "iso_weekday BETWEEN 1 AND 7");
            table.HasCheckConstraint("ck_staff_working_hour_minutes", "0 <= start_minute AND start_minute < end_minute AND end_minute <= 1440");
        });
        builder.HasKey(x => new { x.BusinessId, x.Id }).HasName("pk_staff_working_hour");
        builder.Property(x => x.BusinessId).HasColumnName("business_id");
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.StaffId).HasColumnName("staff_id");
        builder.Property(x => x.IsoWeekday).HasColumnName("iso_weekday");
        builder.Property(x => x.StartMinute).HasColumnName("start_minute");
        builder.Property(x => x.EndMinute).HasColumnName("end_minute");
        builder.HasOne<Business>().WithMany().HasForeignKey(x => x.BusinessId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<StaffMember>().WithMany().HasForeignKey(x => new { x.BusinessId, x.StaffId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
