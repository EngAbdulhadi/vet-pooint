using BusinessCore.Domain.Businesses;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BusinessCore.Infrastructure.Persistence.Configurations;

internal sealed class BusinessSettingsConfiguration : IEntityTypeConfiguration<BusinessSettings>
{
    public void Configure(EntityTypeBuilder<BusinessSettings> builder)
    {
        builder.ToTable("business_settings", table =>
        {
            table.HasCheckConstraint("ck_business_settings_time_zone_nonblank", "time_zone ~ '[^[:space:]]'");
            table.HasCheckConstraint("ck_business_settings_currency_format", """currency COLLATE "C" ~ '^[A-Z]{3}$'""");
        });
        builder.HasKey(s => s.BusinessId).HasName("pk_business_settings");
        builder.Property(s => s.BusinessId).HasColumnName("business_id").ValueGeneratedNever();
        builder.Property(s => s.TimeZone).HasColumnName("time_zone").HasColumnType("text").IsRequired();
        builder.Property(s => s.Currency).HasColumnName("currency").HasMaxLength(3).IsRequired();
    }
}
