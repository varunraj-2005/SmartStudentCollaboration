using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VSBians.API.Entities;

namespace VSBians.API.Data.Configurations;

public class PlacementOpportunityConfiguration : IEntityTypeConfiguration<PlacementOpportunity>
{
    public void Configure(EntityTypeBuilder<PlacementOpportunity> builder)
    {
        builder.ToTable("placement_opportunities");

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).HasColumnName("id");

        builder.Property(p => p.CompanyName)
            .HasColumnName("company_name")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(p => p.JobRole)
            .HasColumnName("job_role")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(p => p.Description).HasColumnName("description").IsRequired();
        builder.Property(p => p.EligibilityCriteria).HasColumnName("eligibility_criteria").HasMaxLength(1000);
        builder.Property(p => p.ApplicationDeadline).HasColumnName("application_deadline");
        builder.Property(p => p.TestDate).HasColumnName("test_date");
        builder.Property(p => p.InterviewDate).HasColumnName("interview_date");
        builder.Property(p => p.Location).HasColumnName("location").HasMaxLength(200);
        builder.Property(p => p.Package).HasColumnName("package").HasMaxLength(100);
        builder.Property(p => p.CreatedBy).HasColumnName("created_by").IsRequired();
        builder.Property(p => p.MatchingMode).HasColumnName("matching_mode").IsRequired();
        builder.Property(p => p.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        builder.Property(p => p.CreatedAt).HasColumnName("created_at");
        builder.Property(p => p.UpdatedAt).HasColumnName("updated_at");

        builder.HasOne(p => p.Creator)
            .WithMany()
            .HasForeignKey(p => p.CreatedBy)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(p => p.PlacementTags)
            .WithOne(pt => pt.Placement)
            .HasForeignKey(pt => pt.PlacementId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(p => p.PlacementSkills)
            .WithOne(ps => ps.Placement)
            .HasForeignKey(ps => ps.PlacementId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class PlacementTagConfiguration : IEntityTypeConfiguration<PlacementTag>
{
    public void Configure(EntityTypeBuilder<PlacementTag> builder)
    {
        builder.ToTable("placement_tags");

        builder.HasKey(pt => new { pt.PlacementId, pt.TagId });

        builder.Property(pt => pt.PlacementId).HasColumnName("placement_id");
        builder.Property(pt => pt.TagId).HasColumnName("tag_id");

        builder.HasOne(pt => pt.Tag)
            .WithMany(t => t.PlacementTags)
            .HasForeignKey(pt => pt.TagId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class PlacementSkillConfiguration : IEntityTypeConfiguration<PlacementSkill>
{
    public void Configure(EntityTypeBuilder<PlacementSkill> builder)
    {
        builder.ToTable("placement_skills");

        builder.HasKey(ps => new { ps.PlacementId, ps.SkillId });

        builder.Property(ps => ps.PlacementId).HasColumnName("placement_id");
        builder.Property(ps => ps.SkillId).HasColumnName("skill_id");

        builder.HasOne(ps => ps.Skill)
            .WithMany(s => s.PlacementSkills)
            .HasForeignKey(ps => ps.SkillId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
