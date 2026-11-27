using BusinessCore.Domain.Businesses;
using BusinessCore.Domain.Catalog;
using BusinessCore.Domain.Staff;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BusinessCore.Infrastructure.Persistence.Configurations;

internal sealed class StaffServiceConfiguration : IEntityTypeConfiguration<StaffService>
{
    public void Configure(EntityTypeBuilder<StaffService> builder)
    {
        builder.ToTable("staff_service", table =>
        {
            table.HasCheckConstraint("ck_staff_service_disabled_at_finite", "isfinite(disabled_at)");
        });
        builder.HasKey(x => new { x.BusinessId, x.StaffId, x.ServiceId }).HasName("pk_staff_service");
        builder.Property(x => x.BusinessId).HasColumnName("business_id");
        builder.Property(x => x.StaffId).HasColumnName("staff_id");
        builder.Property(x => x.ServiceId).HasColumnName("service_id");
        builder.Property(x => x.DisabledAt).HasColumnName("disabled_at").HasColumnType("timestamp with time zone");
        builder.HasOne<Business>().WithMany().HasForeignKey(x => x.BusinessId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<StaffMember>().WithMany().HasForeignKey(x => new { x.BusinessId, x.StaffId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Service>().WithMany().HasForeignKey(x => new { x.BusinessId, x.ServiceId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.BusinessId, x.ServiceId, x.StaffId }).HasDatabaseName("ix_staff_service_reverse");
    }
}
