using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VSBians.API.Entities;

namespace VSBians.API.Data.Configurations;

public class SkillConfiguration : IEntityTypeConfiguration<Skill>
{
    public void Configure(EntityTypeBuilder<Skill> builder)
    {
        builder.ToTable("skills");

        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).HasColumnName("id");

        builder.Property(s => s.Name)
            .HasColumnName("name")
            .HasMaxLength(100)
            .IsRequired();

        builder.HasIndex(s => s.Name)
            .IsUnique()
            .HasDatabaseName("idx_skills_name");

        builder.Property(s => s.Description)
            .HasColumnName("description")
            .HasMaxLength(500);

        builder.Property(s => s.CreatedAt).HasColumnName("created_at");
        builder.Property(s => s.UpdatedAt).HasColumnName("updated_at");
    }
}

public class StudentSkillConfiguration : IEntityTypeConfiguration<StudentSkill>
{
    public void Configure(EntityTypeBuilder<StudentSkill> builder)
    {
        builder.ToTable("student_skills");

        builder.HasKey(ss => ss.Id);
        builder.Property(ss => ss.Id).HasColumnName("id");

        builder.Property(ss => ss.StudentId).HasColumnName("student_id").IsRequired();
        builder.Property(ss => ss.SkillId).HasColumnName("skill_id").IsRequired();

        // Prevent duplicate skill assignments for the same student
        builder.HasIndex(ss => new { ss.StudentId, ss.SkillId })
            .IsUnique()
            .HasDatabaseName("idx_student_skills_unique");

        builder.Property(ss => ss.Proficiency).HasColumnName("proficiency").IsRequired();
        builder.Property(ss => ss.AddedAt).HasColumnName("added_at");

        builder.HasOne(ss => ss.Skill)
            .WithMany(s => s.StudentSkills)
            .HasForeignKey(ss => ss.SkillId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
