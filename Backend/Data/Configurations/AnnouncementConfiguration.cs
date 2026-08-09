using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VSBians.API.Entities;

namespace VSBians.API.Data.Configurations;

public class AnnouncementConfiguration : IEntityTypeConfiguration<Announcement>
{
    public void Configure(EntityTypeBuilder<Announcement> builder)
    {
        builder.ToTable("announcements");

        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).HasColumnName("id");

        builder.Property(a => a.Title)
            .HasColumnName("title")
            .HasMaxLength(300)
            .IsRequired();

        builder.Property(a => a.Message)
            .HasColumnName("message")
            .IsRequired();

        builder.Property(a => a.Category).HasColumnName("category").IsRequired();
        builder.Property(a => a.CreatedBy).HasColumnName("created_by").IsRequired();
        builder.Property(a => a.ExpiryDate).HasColumnName("expiry_date");
        builder.Property(a => a.Priority).HasColumnName("priority").IsRequired();
        builder.Property(a => a.ActionRequired).HasColumnName("action_required").HasDefaultValue(false);
        builder.Property(a => a.Deadline).HasColumnName("deadline");
        builder.Property(a => a.MatchingMode).HasColumnName("matching_mode").IsRequired();
        builder.Property(a => a.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        builder.Property(a => a.CreatedAt).HasColumnName("created_at");
        builder.Property(a => a.UpdatedAt).HasColumnName("updated_at");

        // Index for timeline queries
        builder.HasIndex(a => a.CreatedAt)
            .HasDatabaseName("idx_announcements_created_at");

        builder.HasIndex(a => new { a.IsActive, a.CreatedAt })
            .HasDatabaseName("idx_announcements_active_created");

        builder.HasOne(a => a.Creator)
            .WithMany()
            .HasForeignKey(a => a.CreatedBy)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(a => a.AnnouncementTags)
            .WithOne(at => at.Announcement)
            .HasForeignKey(at => at.AnnouncementId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(a => a.Notifications)
            .WithOne(n => n.Announcement)
            .HasForeignKey(n => n.AnnouncementId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public class AnnouncementTagConfiguration : IEntityTypeConfiguration<AnnouncementTag>
{
    public void Configure(EntityTypeBuilder<AnnouncementTag> builder)
    {
        builder.ToTable("announcement_tags");

        // Composite primary key — no duplicate tag targeting per announcement
        builder.HasKey(at => new { at.AnnouncementId, at.TagId });

        builder.Property(at => at.AnnouncementId).HasColumnName("announcement_id");
        builder.Property(at => at.TagId).HasColumnName("tag_id");

        builder.HasOne(at => at.Tag)
            .WithMany(t => t.AnnouncementTags)
            .HasForeignKey(at => at.TagId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
