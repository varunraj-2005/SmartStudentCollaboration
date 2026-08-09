using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VSBians.API.Entities;

namespace VSBians.API.Data.Configurations;

public class CareerProfileConfiguration : IEntityTypeConfiguration<CareerProfile>
{
    public void Configure(EntityTypeBuilder<CareerProfile> builder)
    {
        builder.ToTable("career_profiles");

        builder.HasKey(cp => cp.Id);
        builder.Property(cp => cp.Id).HasColumnName("id");

        builder.Property(cp => cp.StudentId).HasColumnName("student_id").IsRequired();

        builder.Property(cp => cp.PreferredJobRoles)
            .HasColumnName("preferred_job_roles")
            .HasMaxLength(1000);

        builder.Property(cp => cp.PreferredTechnologies)
            .HasColumnName("preferred_technologies")
            .HasMaxLength(1000);

        builder.Property(cp => cp.PlacementInterested)
            .HasColumnName("placement_interested")
            .HasDefaultValue(false);

        builder.Property(cp => cp.HigherStudiesInterested)
            .HasColumnName("higher_studies_interested")
            .HasDefaultValue(false);

        builder.Property(cp => cp.EntrepreneurshipInterested)
            .HasColumnName("entrepreneurship_interested")
            .HasDefaultValue(false);

        builder.Property(cp => cp.PreferredIndustries)
            .HasColumnName("preferred_industries")
            .HasMaxLength(1000);

        builder.Property(cp => cp.UpdatedAt).HasColumnName("updated_at");
    }
}
