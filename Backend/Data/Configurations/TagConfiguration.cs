using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VSBians.API.Entities;

namespace VSBians.API.Data.Configurations;

public class TagConfiguration : IEntityTypeConfiguration<Tag>
{
    public void Configure(EntityTypeBuilder<Tag> builder)
    {
        builder.ToTable("tags");

        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).HasColumnName("id");

        builder.Property(t => t.Name)
            .HasColumnName("name")
            .HasMaxLength(100)
            .IsRequired();

        // Tag names must be unique
        builder.HasIndex(t => t.Name)
            .IsUnique()
            .HasDatabaseName("idx_tags_name");

        builder.Property(t => t.Description)
            .HasColumnName("description")
            .HasMaxLength(500);

        builder.Property(t => t.CreatedBy).HasColumnName("created_by").IsRequired();
        builder.Property(t => t.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        builder.Property(t => t.CreatedAt).HasColumnName("created_at");
        builder.Property(t => t.UpdatedAt).HasColumnName("updated_at");

        // Creator relationship — restrict delete to preserve tag history
        builder.HasOne(t => t.Creator)
            .WithMany()
            .HasForeignKey(t => t.CreatedBy)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class StudentTagConfiguration : IEntityTypeConfiguration<StudentTag>
{
    public void Configure(EntityTypeBuilder<StudentTag> builder)
    {
        builder.ToTable("student_tags");

        builder.HasKey(st => st.Id);
        builder.Property(st => st.Id).HasColumnName("id");

        builder.Property(st => st.StudentId).HasColumnName("student_id").IsRequired();
        builder.Property(st => st.TagId).HasColumnName("tag_id").IsRequired();

        // Core uniqueness constraint: a student cannot have the same tag twice
        builder.HasIndex(st => new { st.StudentId, st.TagId })
            .IsUnique()
            .HasDatabaseName("idx_student_tags_unique");

        // Individual indexes for common query patterns
        builder.HasIndex(st => st.StudentId)
            .HasDatabaseName("idx_student_tags_student_id");

        builder.HasIndex(st => st.TagId)
            .HasDatabaseName("idx_student_tags_tag_id");

        builder.Property(st => st.AssignedAt).HasColumnName("assigned_at");
        builder.Property(st => st.AssignedBy).HasColumnName("assigned_by");
        builder.Property(st => st.Source).HasColumnName("source").IsRequired();

        builder.HasOne(st => st.Tag)
            .WithMany(t => t.StudentTags)
            .HasForeignKey(st => st.TagId)
            .OnDelete(DeleteBehavior.Cascade);

        // Optional assigner — use NoAction to avoid multiple cascade paths in PostgreSQL
        builder.HasOne(st => st.AssignedByUser)
            .WithMany()
            .HasForeignKey(st => st.AssignedBy)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public class TagAuditConfiguration : IEntityTypeConfiguration<TagAudit>
{
    public void Configure(EntityTypeBuilder<TagAudit> builder)
    {
        builder.ToTable("tag_audits");

        builder.HasKey(ta => ta.Id);
        builder.Property(ta => ta.Id).HasColumnName("id");

        builder.Property(ta => ta.StudentId).HasColumnName("student_id").IsRequired();
        builder.Property(ta => ta.TagId).HasColumnName("tag_id").IsRequired();
        builder.Property(ta => ta.Action).HasColumnName("action").IsRequired();
        builder.Property(ta => ta.PerformedBy).HasColumnName("performed_by").IsRequired();
        builder.Property(ta => ta.PerformedAt).HasColumnName("performed_at");
        builder.Property(ta => ta.Source).HasColumnName("source").IsRequired();
        builder.Property(ta => ta.Notes).HasColumnName("notes").HasMaxLength(500);

        builder.HasOne(ta => ta.Tag)
            .WithMany(t => t.TagAudits)
            .HasForeignKey(ta => ta.TagId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(ta => ta.PerformedByUser)
            .WithMany()
            .HasForeignKey(ta => ta.PerformedBy)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
