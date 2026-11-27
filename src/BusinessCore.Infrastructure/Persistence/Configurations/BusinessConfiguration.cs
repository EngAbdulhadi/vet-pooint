using BusinessCore.Domain.Businesses;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BusinessCore.Infrastructure.Persistence.Configurations;

internal sealed class BusinessConfiguration : IEntityTypeConfiguration<Business>
{
    public void Configure(EntityTypeBuilder<Business> builder)
    {
        builder.ToTable("business", table =>
        {
            table.HasCheckConstraint("ck_business_name_nonblank", "name ~ '[^[:space:]]'");
            table.HasCheckConstraint("ck_business_created_at_finite", "isfinite(created_at)");
            table.HasCheckConstraint("ck_business_archived_at_finite", "archived_at IS NULL OR isfinite(archived_at)");
        });
        builder.HasKey(b => b.Id).HasName("pk_business");
        builder.Property(b => b.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(b => b.Name).HasColumnName("name").HasMaxLength(160).IsRequired();
        builder.Property(b => b.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp with time zone");
        builder.Property(b => b.ArchivedAt).HasColumnName("archived_at").HasColumnType("timestamp with time zone");
        builder.HasOne(b => b.Settings).WithOne().HasForeignKey<BusinessSettings>(s => s.BusinessId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_business_settings_business");
        builder.Navigation(b => b.Settings).IsRequired();
    }
}
