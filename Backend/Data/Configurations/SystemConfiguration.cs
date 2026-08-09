using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VSBians.API.Entities;

namespace VSBians.API.Data.Configurations;

public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("refresh_tokens");

        builder.HasKey(rt => rt.Id);
        builder.Property(rt => rt.Id).HasColumnName("id");

        builder.Property(rt => rt.UserId).HasColumnName("user_id").IsRequired();

        builder.Property(rt => rt.Token)
            .HasColumnName("token")
            .HasMaxLength(500)
            .IsRequired();

        // Token values must be unique — prevents token collision
        builder.HasIndex(rt => rt.Token)
            .IsUnique()
            .HasDatabaseName("idx_refresh_tokens_token");

        builder.Property(rt => rt.ExpiresAt).HasColumnName("expires_at").IsRequired();
        builder.Property(rt => rt.CreatedAt).HasColumnName("created_at");
        builder.Property(rt => rt.IsRevoked).HasColumnName("is_revoked").HasDefaultValue(false);
        builder.Property(rt => rt.RevokedAt).HasColumnName("revoked_at");
        builder.Property(rt => rt.CreatedByIp).HasColumnName("created_by_ip").HasMaxLength(50);
    }
}

public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("audit_logs");

        builder.HasKey(al => al.Id);
        builder.Property(al => al.Id).HasColumnName("id");

        builder.Property(al => al.UserId).HasColumnName("user_id");
        builder.Property(al => al.Action).HasColumnName("action").IsRequired();
        builder.Property(al => al.EntityType).HasColumnName("entity_type").HasMaxLength(100);
        builder.Property(al => al.EntityId).HasColumnName("entity_id");
        builder.Property(al => al.Details).HasColumnName("details");
        builder.Property(al => al.IpAddress).HasColumnName("ip_address").HasMaxLength(50);
        builder.Property(al => al.Timestamp).HasColumnName("timestamp").IsRequired();

        // Fast lookup: all audit entries for a specific user
        builder.HasIndex(al => al.UserId)
            .HasDatabaseName("idx_audit_logs_user_id");

        // Fast lookup: audit entries by timestamp (for admin timeline view)
        builder.HasIndex(al => al.Timestamp)
            .HasDatabaseName("idx_audit_logs_timestamp");

        // Fast lookup: audit entries for a specific entity
        builder.HasIndex(al => new { al.EntityType, al.EntityId })
            .HasDatabaseName("idx_audit_logs_entity");
    }
}
