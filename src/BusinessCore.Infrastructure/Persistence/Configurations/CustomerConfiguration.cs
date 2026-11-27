using BusinessCore.Domain.Businesses;
using BusinessCore.Domain.Customers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BusinessCore.Infrastructure.Persistence.Configurations;

internal sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("customer", table =>
        {
            table.HasCheckConstraint("ck_customer_name_nonblank", "display_name ~ '[^[:space:]]'");
            table.HasCheckConstraint("ck_customer_archived_at_finite", "isfinite(archived_at)");
        });
        builder.HasKey(x => new { x.BusinessId, x.Id }).HasName("pk_customer");
        builder.Property(x => x.BusinessId).HasColumnName("business_id");
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.DisplayName).HasColumnName("display_name").HasMaxLength(160).IsRequired();
        builder.Property(x => x.Email).HasColumnName("email").HasMaxLength(256);
        builder.Property(x => x.Phone).HasColumnName("phone").HasMaxLength(40);
        builder.Property(x => x.UserId).HasColumnName("user_id");
        builder.Property(x => x.ArchivedAt).HasColumnName("archived_at").HasColumnType("timestamp with time zone");
        builder.HasOne<Business>().WithMany().HasForeignKey(x => x.BusinessId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<BusinessMembership>().WithOne().HasForeignKey<Customer>(x => new { x.BusinessId, x.UserId })
            .IsRequired(false).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.BusinessId, x.UserId }).IsUnique().HasFilter("user_id IS NOT NULL")
            .HasDatabaseName("ux_customer_linked_user");
        builder.HasIndex(x => new { x.BusinessId, x.DisplayName }).HasDatabaseName("ix_customer_directory");
    }
}
