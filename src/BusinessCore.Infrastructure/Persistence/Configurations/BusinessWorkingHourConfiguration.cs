using BusinessCore.Domain.Businesses;
using BusinessCore.Domain.Scheduling;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BusinessCore.Infrastructure.Persistence.Configurations;

internal sealed class BusinessWorkingHourConfiguration : IEntityTypeConfiguration<BusinessWorkingHour>
{
    public void Configure(EntityTypeBuilder<BusinessWorkingHour> builder)
    {
        builder.ToTable("business_working_hour", table =>
        {
            table.HasCheckConstraint("ck_business_working_hour_weekday", "iso_weekday BETWEEN 1 AND 7");
            table.HasCheckConstraint("ck_business_working_hour_minutes", "0 <= start_minute AND start_minute < end_minute AND end_minute <= 1440");
        });
        builder.HasKey(x => new { x.BusinessId, x.Id }).HasName("pk_business_working_hour");
        builder.Property(x => x.BusinessId).HasColumnName("business_id");
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.IsoWeekday).HasColumnName("iso_weekday");
        builder.Property(x => x.StartMinute).HasColumnName("start_minute");
        builder.Property(x => x.EndMinute).HasColumnName("end_minute");
        builder.HasOne<Business>().WithMany().HasForeignKey(x => x.BusinessId).OnDelete(DeleteBehavior.Restrict);
    }
}
