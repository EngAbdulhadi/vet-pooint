using BusinessCore.Domain.Businesses;
using BusinessCore.Domain.Staff;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BusinessCore.Infrastructure.Persistence.Configurations;

internal sealed class StaffMemberConfiguration : IEntityTypeConfiguration<StaffMember>
{
    public void Configure(EntityTypeBuilder<StaffMember> builder)
    {
        builder.ToTable("staff_member", table =>
        {
            table.HasCheckConstraint("ck_staff_member_name_nonblank", "display_name ~ '[^[:space:]]'");
            table.HasCheckConstraint("ck_staff_member_archived_at_finite", "isfinite(archived_at)");
        });
        builder.HasKey(x => new { x.BusinessId, x.Id }).HasName("pk_staff_member");
        builder.Property(x => x.BusinessId).HasColumnName("business_id");
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.DisplayName).HasColumnName("display_name").HasMaxLength(160).IsRequired();
        builder.Property(x => x.UserId).HasColumnName("user_id");
        builder.Property(x => x.ArchivedAt).HasColumnName("archived_at").HasColumnType("timestamp with time zone");
        builder.HasOne<Business>().WithMany().HasForeignKey(x => x.BusinessId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<BusinessMembership>().WithOne().HasForeignKey<StaffMember>(x => new { x.BusinessId, x.UserId })
            .IsRequired(false).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.BusinessId, x.UserId }).IsUnique().HasFilter("user_id IS NOT NULL")
            .HasDatabaseName("ux_staff_member_linked_user");
        builder.HasIndex(x => new { x.BusinessId, x.DisplayName }).HasDatabaseName("ix_staff_member_directory");
    }
}
