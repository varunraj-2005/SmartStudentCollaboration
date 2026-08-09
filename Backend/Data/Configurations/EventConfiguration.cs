using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VSBians.API.Entities;

namespace VSBians.API.Data.Configurations;

public class EventConfiguration : IEntityTypeConfiguration<Event>
{
    public void Configure(EntityTypeBuilder<Event> builder)
    {
        builder.ToTable("events");

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("id");

        builder.Property(e => e.Title)
            .HasColumnName("title")
            .HasMaxLength(300)
            .IsRequired();

        builder.Property(e => e.Description)
            .HasColumnName("description")
            .IsRequired();

        builder.Property(e => e.EventType).HasColumnName("event_type").IsRequired();
        builder.Property(e => e.Location).HasColumnName("location").HasMaxLength(300);
        builder.Property(e => e.StartDateTime).HasColumnName("start_date_time").IsRequired();
        builder.Property(e => e.EndDateTime).HasColumnName("end_date_time").IsRequired();
        builder.Property(e => e.RegistrationDeadline).HasColumnName("registration_deadline");
        builder.Property(e => e.CreatedBy).HasColumnName("created_by").IsRequired();
        builder.Property(e => e.TargetDepartmentId).HasColumnName("target_department_id");
        builder.Property(e => e.TargetYear).HasColumnName("target_year");
        builder.Property(e => e.TargetSection).HasColumnName("target_section").HasMaxLength(10);
        builder.Property(e => e.MatchingMode).HasColumnName("matching_mode").IsRequired();
        builder.Property(e => e.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        builder.Property(e => e.CreatedAt).HasColumnName("created_at");
        builder.Property(e => e.UpdatedAt).HasColumnName("updated_at");

        builder.HasIndex(e => e.StartDateTime)
            .HasDatabaseName("idx_events_start_date_time");

        builder.HasOne(e => e.Creator)
            .WithMany()
            .HasForeignKey(e => e.CreatedBy)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.TargetDepartment)
            .WithMany()
            .HasForeignKey(e => e.TargetDepartmentId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasMany(e => e.EventTags)
            .WithOne(et => et.Event)
            .HasForeignKey(et => et.EventId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(e => e.Registrations)
            .WithOne(er => er.Event)
            .HasForeignKey(er => er.EventId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class EventTagConfiguration : IEntityTypeConfiguration<EventTag>
{
    public void Configure(EntityTypeBuilder<EventTag> builder)
    {
        builder.ToTable("event_tags");

        builder.HasKey(et => new { et.EventId, et.TagId });

        builder.Property(et => et.EventId).HasColumnName("event_id");
        builder.Property(et => et.TagId).HasColumnName("tag_id");

        builder.HasOne(et => et.Tag)
            .WithMany(t => t.EventTags)
            .HasForeignKey(et => et.TagId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class EventRegistrationConfiguration : IEntityTypeConfiguration<EventRegistration>
{
    public void Configure(EntityTypeBuilder<EventRegistration> builder)
    {
        builder.ToTable("event_registrations");

        builder.HasKey(er => er.Id);
        builder.Property(er => er.Id).HasColumnName("id");

        builder.Property(er => er.EventId).HasColumnName("event_id").IsRequired();
        builder.Property(er => er.StudentId).HasColumnName("student_id").IsRequired();
        builder.Property(er => er.RegisteredAt).HasColumnName("registered_at");
        builder.Property(er => er.IsCancelled).HasColumnName("is_cancelled").HasDefaultValue(false);
        builder.Property(er => er.CancelledAt).HasColumnName("cancelled_at");

        // Prevent duplicate registrations for the same event
        builder.HasIndex(er => new { er.EventId, er.StudentId })
            .IsUnique()
            .HasDatabaseName("idx_event_registrations_unique");
    }
}
