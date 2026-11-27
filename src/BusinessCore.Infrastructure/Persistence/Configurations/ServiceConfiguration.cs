using BusinessCore.Domain.Businesses;
using BusinessCore.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BusinessCore.Infrastructure.Persistence.Configurations;

internal sealed class ServiceConfiguration : IEntityTypeConfiguration<Service>
{
    public void Configure(EntityTypeBuilder<Service> builder)
    {
        builder.ToTable("service", table =>
        {
            table.HasCheckConstraint("ck_service_name_nonblank", "name ~ '[^[:space:]]'");
            table.HasCheckConstraint("ck_service_archived_at_finite", "isfinite(archived_at)");
            table.HasCheckConstraint("ck_service_duration", "duration_minutes BETWEEN 1 AND 1440");
            table.HasCheckConstraint("ck_service_price", "price >= 0 AND price < 'Infinity'::numeric");
        });
        builder.HasKey(x => new { x.BusinessId, x.Id }).HasName("pk_service");
        builder.Property(x => x.BusinessId).HasColumnName("business_id");
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.Name).HasColumnName("name").HasMaxLength(160).IsRequired();
        builder.Property(x => x.DurationMinutes).HasColumnName("duration_minutes");
        builder.Property(x => x.Price).HasColumnName("price").HasPrecision(19, 4);
        builder.Property(x => x.ArchivedAt).HasColumnName("archived_at").HasColumnType("timestamp with time zone");
        builder.HasOne<Business>().WithMany().HasForeignKey(x => x.BusinessId).OnDelete(DeleteBehavior.Restrict);
        // The active-name expression index is maintained by migration SQL (lower(btrim(name))).
    }
}
