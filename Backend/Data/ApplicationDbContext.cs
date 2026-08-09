using Microsoft.EntityFrameworkCore;
using VSBians.API.Entities;
using VSBians.API.Data.Configurations;

namespace VSBians.API.Data;

/// <summary>
/// Central EF Core DbContext for the VSBians platform.
/// All entity configurations are split into separate IEntityTypeConfiguration classes
/// to keep this file clean as the schema grows.
/// </summary>
public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options) { }

    // ─── Core ─────────────────────────────────────────────────────────────────
    public DbSet<User> Users => Set<User>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    // ─── Profiles ─────────────────────────────────────────────────────────────
    public DbSet<StudentProfile> StudentProfiles => Set<StudentProfile>();
    public DbSet<TeacherProfile> TeacherProfiles => Set<TeacherProfile>();
    public DbSet<CareerProfile> CareerProfiles => Set<CareerProfile>();

    // ─── Skills ───────────────────────────────────────────────────────────────
    public DbSet<Skill> Skills => Set<Skill>();
    public DbSet<StudentSkill> StudentSkills => Set<StudentSkill>();

    // ─── Tags ─────────────────────────────────────────────────────────────────
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<StudentTag> StudentTags => Set<StudentTag>();
    public DbSet<TagAudit> TagAudits => Set<TagAudit>();

    // ─── Announcements ────────────────────────────────────────────────────────
    public DbSet<Announcement> Announcements => Set<Announcement>();
    public DbSet<AnnouncementTag> AnnouncementTags => Set<AnnouncementTag>();

    // ─── Events ───────────────────────────────────────────────────────────────
    public DbSet<Event> Events => Set<Event>();
    public DbSet<EventTag> EventTags => Set<EventTag>();
    public DbSet<EventRegistration> EventRegistrations => Set<EventRegistration>();

    // ─── Assignments ──────────────────────────────────────────────────────────
    public DbSet<Assignment> Assignments => Set<Assignment>();
    public DbSet<AssignmentTag> AssignmentTags => Set<AssignmentTag>();
    public DbSet<AssignmentSubmission> AssignmentSubmissions => Set<AssignmentSubmission>();

    // ─── Notifications & Tasks ────────────────────────────────────────────────
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<StudentTask> StudentTasks => Set<StudentTask>();

    // ─── Placement ────────────────────────────────────────────────────────────
    public DbSet<PlacementOpportunity> PlacementOpportunities => Set<PlacementOpportunity>();
    public DbSet<PlacementTag> PlacementTags => Set<PlacementTag>();
    public DbSet<PlacementSkill> PlacementSkills => Set<PlacementSkill>();

    // ─── Collaboration ────────────────────────────────────────────────────────
    public DbSet<CollaborationRequest> CollaborationRequests => Set<CollaborationRequest>();
    public DbSet<ProjectMember> ProjectMembers => Set<ProjectMember>();

    // ─────────────────────────────────────────────────────────────────────────
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Apply all IEntityTypeConfiguration classes from this assembly
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }

    /// <summary>
    /// Automatically set UpdatedAt before saving changes.
    /// </summary>
    public override int SaveChanges()
    {
        StampUpdatedAt();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        StampUpdatedAt();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void StampUpdatedAt()
    {
        var entries = ChangeTracker.Entries()
            .Where(e => e.State == EntityState.Modified);

        foreach (var entry in entries)
        {
            // Update BaseEntity.UpdatedAt automatically
            if (entry.Entity is Entities.Base.BaseEntity baseEntity)
            {
                baseEntity.UpdatedAt = DateTime.UtcNow;
            }

            // Update CareerProfile.UpdatedAt (does not inherit BaseEntity)
            if (entry.Entity is CareerProfile careerProfile)
            {
                careerProfile.UpdatedAt = DateTime.UtcNow;
            }
        }
    }
}
