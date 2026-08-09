using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VSBians.API.Entities;

namespace VSBians.API.Data.Configurations;

public class StudentProfileConfiguration : IEntityTypeConfiguration<StudentProfile>
{
    public void Configure(EntityTypeBuilder<StudentProfile> builder)
    {
        builder.ToTable("student_profiles");

        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).HasColumnName("id");

        builder.Property(s => s.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(s => s.DepartmentId).HasColumnName("department_id").IsRequired();

        builder.Property(s => s.RollNumber)
            .HasColumnName("roll_number")
            .HasMaxLength(50)
            .IsRequired();

        builder.HasIndex(s => s.RollNumber)
            .IsUnique()
            .HasDatabaseName("idx_student_profiles_roll_number");

        builder.Property(s => s.Year)
            .HasColumnName("year")
            .IsRequired();

        builder.Property(s => s.Section)
            .HasColumnName("section")
            .HasMaxLength(10);

        builder.Property(s => s.Phone)
            .HasColumnName("phone")
            .HasMaxLength(20);

        builder.Property(s => s.Bio)
            .HasColumnName("bio")
            .HasMaxLength(1000);

        builder.Property(s => s.CareerGoal)
            .HasColumnName("career_goal")
            .HasMaxLength(500);

        builder.Property(s => s.PlacementInterest)
            .HasColumnName("placement_interest")
            .HasDefaultValue(false);

        builder.Property(s => s.HigherStudiesInterest)
            .HasColumnName("higher_studies_interest")
            .HasDefaultValue(false);

        builder.Property(s => s.CreatedAt).HasColumnName("created_at");
        builder.Property(s => s.UpdatedAt).HasColumnName("updated_at");

        // Department relationship
        builder.HasOne(s => s.Department)
            .WithMany(d => d.StudentProfiles)
            .HasForeignKey(s => s.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);

        // CareerProfile 1:1
        builder.HasOne(s => s.CareerProfile)
            .WithOne(cp => cp.Student)
            .HasForeignKey<CareerProfile>(cp => cp.StudentId)
            .OnDelete(DeleteBehavior.Cascade);

        // Skills
        builder.HasMany(s => s.StudentSkills)
            .WithOne(ss => ss.Student)
            .HasForeignKey(ss => ss.StudentId)
            .OnDelete(DeleteBehavior.Cascade);

        // Tags
        builder.HasMany(s => s.StudentTags)
            .WithOne(st => st.Student)
            .HasForeignKey(st => st.StudentId)
            .OnDelete(DeleteBehavior.Cascade);

        // Submissions
        builder.HasMany(s => s.Submissions)
            .WithOne(sub => sub.Student)
            .HasForeignKey(sub => sub.StudentId)
            .OnDelete(DeleteBehavior.Cascade);

        // Event registrations
        builder.HasMany(s => s.EventRegistrations)
            .WithOne(er => er.Student)
            .HasForeignKey(er => er.StudentId)
            .OnDelete(DeleteBehavior.Cascade);

        // Tasks
        builder.HasMany(s => s.Tasks)
            .WithOne(t => t.Student)
            .HasForeignKey(t => t.StudentId)
            .OnDelete(DeleteBehavior.Cascade);

        // Tag audit trail
        builder.HasMany(s => s.TagAudits)
            .WithOne(ta => ta.Student)
            .HasForeignKey(ta => ta.StudentId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
