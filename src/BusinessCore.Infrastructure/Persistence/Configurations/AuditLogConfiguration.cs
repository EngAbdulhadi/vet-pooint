using BusinessCore.Domain.Audit;
using BusinessCore.Domain.Businesses;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BusinessCore.Infrastructure.Persistence.Configurations;

internal sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("audit_log", table =>
        {
            table.HasCheckConstraint("ck_audit_log_time", "isfinite(occurred_at)");
            table.HasCheckConstraint("ck_audit_log_names", "action ~ '[^[:space:]]' AND target_type ~ '[^[:space:]]'");
            table.HasCheckConstraint("ck_audit_log_key", "jsonb_typeof(target_key) = 'object' AND target_key <> '{}'::jsonb");
        });
        builder.HasKey(x => new { x.BusinessId, x.Id }).HasName("pk_audit_log");
        builder.Property(x => x.BusinessId).HasColumnName("business_id");
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.ActorUserId).HasColumnName("actor_user_id");
        builder.Property(x => x.OccurredAt).HasColumnName("occurred_at");
        builder.Property(x => x.Action).HasColumnName("action").HasMaxLength(80);
        builder.Property(x => x.TargetType).HasColumnName("target_type").HasMaxLength(40);
        builder.Property(x => x.TargetKey).HasColumnName("target_key").HasColumnType("jsonb");
        builder.HasOne<Business>().WithMany().HasForeignKey(x => x.BusinessId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<BusinessMembership>().WithMany().HasForeignKey(x => new { x.BusinessId, x.ActorUserId })
            .IsRequired(false).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.BusinessId, x.OccurredAt, x.Id }).HasDatabaseName("ix_audit_log_timeline");
        builder.HasIndex(x => new { x.BusinessId, x.ActorUserId, x.OccurredAt }).HasFilter("actor_user_id IS NOT NULL").HasDatabaseName("ix_audit_log_actor");
    }
}
