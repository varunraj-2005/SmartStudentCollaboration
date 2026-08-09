using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VSBians.API.Entities;

namespace VSBians.API.Data.Configurations;

public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("notifications");

        builder.HasKey(n => n.Id);
        builder.Property(n => n.Id).HasColumnName("id");

        builder.Property(n => n.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(n => n.AnnouncementId).HasColumnName("announcement_id");

        builder.Property(n => n.Title)
            .HasColumnName("title")
            .HasMaxLength(300)
            .IsRequired();

        builder.Property(n => n.Message)
            .HasColumnName("message")
            .IsRequired();

        builder.Property(n => n.CreatedAt).HasColumnName("created_at");
        builder.Property(n => n.ReadAt).HasColumnName("read_at");
        builder.Property(n => n.IsRead).HasColumnName("is_read").HasDefaultValue(false);
        builder.Property(n => n.Priority).HasColumnName("priority").IsRequired();
        builder.Property(n => n.DeliveryType).HasColumnName("delivery_type").IsRequired();

        // Fast lookup: all notifications for a user
        builder.HasIndex(n => n.UserId)
            .HasDatabaseName("idx_notifications_user_id");

        // Fast lookup: unread notifications for a user
        builder.HasIndex(n => new { n.UserId, n.IsRead })
            .HasDatabaseName("idx_notifications_user_id_is_read");
    }
}

public class StudentTaskConfiguration : IEntityTypeConfiguration<StudentTask>
{
    public void Configure(EntityTypeBuilder<StudentTask> builder)
    {
        builder.ToTable("student_tasks");

        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).HasColumnName("id");

        builder.Property(t => t.StudentId).HasColumnName("student_id").IsRequired();

        builder.Property(t => t.Title)
            .HasColumnName("title")
            .HasMaxLength(300)
            .IsRequired();

        builder.Property(t => t.Description).HasColumnName("description").HasMaxLength(1000);
        builder.Property(t => t.SourceType).HasColumnName("source_type").IsRequired();
        builder.Property(t => t.SourceId).HasColumnName("source_id");
        builder.Property(t => t.DueDate).HasColumnName("due_date");
        builder.Property(t => t.Priority).HasColumnName("priority").IsRequired();
        builder.Property(t => t.Status).HasColumnName("status").IsRequired();
        builder.Property(t => t.CreatedAt).HasColumnName("created_at");
        builder.Property(t => t.CompletedAt).HasColumnName("completed_at");

        builder.HasIndex(t => new { t.StudentId, t.Status })
            .HasDatabaseName("idx_student_tasks_student_status");
    }
}
