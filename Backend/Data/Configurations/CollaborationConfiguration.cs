using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VSBians.API.Entities;

namespace VSBians.API.Data.Configurations;

public class CollaborationRequestConfiguration : IEntityTypeConfiguration<CollaborationRequest>
{
    public void Configure(EntityTypeBuilder<CollaborationRequest> builder)
    {
        builder.ToTable("collaboration_requests");

        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).HasColumnName("id");

        builder.Property(c => c.ProjectTitle)
            .HasColumnName("project_title")
            .HasMaxLength(300)
            .IsRequired();

        builder.Property(c => c.Description).HasColumnName("description").IsRequired();
        builder.Property(c => c.RequiredSkills).HasColumnName("required_skills").HasMaxLength(1000);
        builder.Property(c => c.NumberOfMembers).HasColumnName("number_of_members").HasDefaultValue(2);
        builder.Property(c => c.Deadline).HasColumnName("deadline");
        builder.Property(c => c.CreatedBy).HasColumnName("created_by").IsRequired();
        builder.Property(c => c.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        builder.Property(c => c.CreatedAt).HasColumnName("created_at");
        builder.Property(c => c.UpdatedAt).HasColumnName("updated_at");

        builder.HasOne(c => c.Creator)
            .WithMany()
            .HasForeignKey(c => c.CreatedBy)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(c => c.Members)
            .WithOne(m => m.Request)
            .HasForeignKey(m => m.RequestId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class ProjectMemberConfiguration : IEntityTypeConfiguration<ProjectMember>
{
    public void Configure(EntityTypeBuilder<ProjectMember> builder)
    {
        builder.ToTable("project_members");

        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).HasColumnName("id");

        builder.Property(m => m.RequestId).HasColumnName("request_id").IsRequired();
        builder.Property(m => m.StudentId).HasColumnName("student_id").IsRequired();
        builder.Property(m => m.JoinedAt).HasColumnName("joined_at");
        builder.Property(m => m.Role).HasColumnName("role").HasMaxLength(100);

        // A student can only join a collaboration request once
        builder.HasIndex(m => new { m.RequestId, m.StudentId })
            .IsUnique()
            .HasDatabaseName("idx_project_members_unique");

        builder.HasOne(m => m.Student)
            .WithMany()
            .HasForeignKey(m => m.StudentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
