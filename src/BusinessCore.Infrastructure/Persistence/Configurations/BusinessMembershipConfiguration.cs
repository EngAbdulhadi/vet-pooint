using BusinessCore.Domain.Businesses;
using BusinessCore.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BusinessCore.Infrastructure.Persistence.Configurations;

internal sealed class BusinessMembershipConfiguration : IEntityTypeConfiguration<BusinessMembership>
{
    public void Configure(EntityTypeBuilder<BusinessMembership> builder)
    {
        builder.ToTable("business_membership", table =>
        {
            table.HasCheckConstraint("ck_membership_joined_at_finite", "isfinite(joined_at)");
            table.HasCheckConstraint("ck_membership_revocation", "revoked_at IS NULL OR (isfinite(revoked_at) AND revoked_at >= joined_at)");
        });
        builder.HasKey(m => new { m.BusinessId, m.UserId }).HasName("pk_business_membership");
        builder.Property(m => m.BusinessId).HasColumnName("business_id");
        builder.Property(m => m.UserId).HasColumnName("user_id");
        builder.Property(m => m.RoleId).HasColumnName("role_id");
        builder.Property(m => m.JoinedAt).HasColumnName("joined_at").HasColumnType("timestamp with time zone");
        builder.Property(m => m.RevokedAt).HasColumnName("revoked_at").HasColumnType("timestamp with time zone");
        builder.HasIndex(m => new { m.UserId, m.BusinessId }).HasDatabaseName("ix_membership_user_business");
        builder.HasIndex(m => m.RoleId).HasDatabaseName("ix_membership_role");
        builder.HasOne<Business>().WithMany().HasForeignKey(m => m.BusinessId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(m => m.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationRole>().WithMany().HasForeignKey(m => m.RoleId).OnDelete(DeleteBehavior.Restrict);
    }
}
