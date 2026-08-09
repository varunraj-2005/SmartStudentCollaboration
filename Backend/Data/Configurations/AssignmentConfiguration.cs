using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VSBians.API.Entities;

namespace VSBians.API.Data.Configurations;

public class AssignmentConfiguration : IEntityTypeConfiguration<Assignment>
{
    public void Configure(EntityTypeBuilder<Assignment> builder)
    {
        builder.ToTable("assignments");

        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).HasColumnName("id");

        builder.Property(a => a.Title)
            .HasColumnName("title")
            .HasMaxLength(300)
            .IsRequired();

        builder.Property(a => a.Description).HasColumnName("description").IsRequired();
        builder.Property(a => a.Subject).HasColumnName("subject").HasMaxLength(200).IsRequired();
        builder.Property(a => a.CreatedBy).HasColumnName("created_by").IsRequired();
        builder.Property(a => a.DueDate).HasColumnName("due_date").IsRequired();
        builder.Property(a => a.MaximumMarks).HasColumnName("maximum_marks").HasDefaultValue(100);
        builder.Property(a => a.TargetDepartmentId).HasColumnName("target_department_id");
        builder.Property(a => a.TargetYear).HasColumnName("target_year");
        builder.Property(a => a.TargetSection).HasColumnName("target_section").HasMaxLength(10);
        builder.Property(a => a.MatchingMode).HasColumnName("matching_mode").IsRequired();
        builder.Property(a => a.AllowResubmission).HasColumnName("allow_resubmission").HasDefaultValue(false);
        builder.Property(a => a.Status).HasColumnName("status").IsRequired();
        builder.Property(a => a.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        builder.Property(a => a.CreatedAt).HasColumnName("created_at");
        builder.Property(a => a.UpdatedAt).HasColumnName("updated_at");

        builder.HasIndex(a => a.DueDate)
            .HasDatabaseName("idx_assignments_due_date");

        builder.HasIndex(a => new { a.IsActive, a.DueDate })
            .HasDatabaseName("idx_assignments_active_due");

        builder.HasOne(a => a.Creator)
            .WithMany()
            .HasForeignKey(a => a.CreatedBy)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.TargetDepartment)
            .WithMany()
            .HasForeignKey(a => a.TargetDepartmentId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasMany(a => a.AssignmentTags)
            .WithOne(at => at.Assignment)
            .HasForeignKey(at => at.AssignmentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(a => a.Submissions)
            .WithOne(s => s.Assignment)
            .HasForeignKey(s => s.AssignmentId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class AssignmentTagConfiguration : IEntityTypeConfiguration<AssignmentTag>
{
    public void Configure(EntityTypeBuilder<AssignmentTag> builder)
    {
        builder.ToTable("assignment_tags");

        builder.HasKey(at => new { at.AssignmentId, at.TagId });

        builder.Property(at => at.AssignmentId).HasColumnName("assignment_id");
        builder.Property(at => at.TagId).HasColumnName("tag_id");

        builder.HasOne(at => at.Tag)
            .WithMany(t => t.AssignmentTags)
            .HasForeignKey(at => at.TagId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class AssignmentSubmissionConfiguration : IEntityTypeConfiguration<AssignmentSubmission>
{
    public void Configure(EntityTypeBuilder<AssignmentSubmission> builder)
    {
        builder.ToTable("assignment_submissions");

        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).HasColumnName("id");

        builder.Property(s => s.AssignmentId).HasColumnName("assignment_id").IsRequired();
        builder.Property(s => s.StudentId).HasColumnName("student_id").IsRequired();

        builder.Property(s => s.GoogleDriveUrl)
            .HasColumnName("google_drive_url")
            .HasMaxLength(2048)
            .IsRequired();

        builder.Property(s => s.GoogleDriveId)
            .HasColumnName("google_drive_id")
            .HasMaxLength(200);

        builder.Property(s => s.ResourceType).HasColumnName("resource_type");
        builder.Property(s => s.SubmittedAt).HasColumnName("submitted_at");
        builder.Property(s => s.UpdatedAt).HasColumnName("updated_at");
        builder.Property(s => s.Status).HasColumnName("status").IsRequired();
        builder.Property(s => s.Marks).HasColumnName("marks").HasPrecision(5, 2);
        builder.Property(s => s.TeacherFeedback).HasColumnName("teacher_feedback").HasMaxLength(2000);
        builder.Property(s => s.GradedAt).HasColumnName("graded_at");
        builder.Property(s => s.GradedBy).HasColumnName("graded_by");

        // One submission per student per assignment (unless resubmission — handled in service logic)
        builder.HasIndex(s => new { s.AssignmentId, s.StudentId })
            .IsUnique()
            .HasDatabaseName("idx_submissions_assignment_student");

        builder.HasIndex(s => s.AssignmentId)
            .HasDatabaseName("idx_submissions_assignment_id");

        builder.HasIndex(s => s.StudentId)
            .HasDatabaseName("idx_submissions_student_id");

        builder.HasOne(s => s.GradedByUser)
            .WithMany()
            .HasForeignKey(s => s.GradedBy)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
