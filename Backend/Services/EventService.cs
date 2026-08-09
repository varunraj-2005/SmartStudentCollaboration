using Microsoft.EntityFrameworkCore;
using VSBians.API.Data;
using VSBians.API.DTOs.Common;
using VSBians.API.DTOs.Event;
using VSBians.API.Entities;
using VSBians.API.Enums;
using VSBians.API.Interfaces;

namespace VSBians.API.Services;

public class EventService : IEventService
{
    private readonly ApplicationDbContext _db;
    private readonly ITargetingService _targeting;

    public EventService(ApplicationDbContext db, ITargetingService targeting)
    {
        _db        = db;
        _targeting = targeting;
    }

    public async Task<EventDto> CreateAsync(CreateEventRequest request, Guid createdByUserId)
    {
        if (request.EndDateTime <= request.StartDateTime)
            throw new ArgumentException("End date must be after start date.");

        var ev = new Event
        {
            Id                   = Guid.NewGuid(),
            Title                = request.Title.Trim(),
            Description          = request.Description.Trim(),
            EventType            = request.EventType,
            Location             = request.Location?.Trim(),
            StartDateTime        = request.StartDateTime,
            EndDateTime          = request.EndDateTime,
            RegistrationDeadline = request.RegistrationDeadline,
            CreatedBy            = createdByUserId,
            MatchingMode         = request.MatchingMode,
            TargetDepartmentId   = request.TargetDepartmentId,
            TargetYear           = request.TargetYear,
            TargetSection        = request.TargetSection,
            IsActive             = true
        };
        await _db.Events.AddAsync(ev);

        foreach (var tagId in request.TargetTagIds.Distinct())
            await _db.EventTags.AddAsync(new EventTag { EventId = ev.Id, TagId = tagId });

        await _db.SaveChangesAsync();

        // Notify matching students
        if (request.TargetTagIds.Any())
        {
            await _targeting.CreateNotificationsForMatchingStudentsAsync(
                request.TargetTagIds,
                request.MatchingMode,
                null,
                $"Event: {ev.Title}",
                $"A new event '{ev.Title}' has been scheduled on {ev.StartDateTime:dd MMM yyyy}. Location: {ev.Location ?? "TBD"}",
                Priority.Medium);
        }

        return await GetByIdAsync(ev.Id);
    }

    public async Task<EventDto> GetByIdAsync(Guid id, Guid? studentUserId = null)
    {
        var ev = await _db.Events
            .AsNoTracking()
            .Include(e => e.Creator)
            .Include(e => e.EventTags).ThenInclude(et => et.Tag)
            .Include(e => e.Registrations)
            .FirstOrDefaultAsync(e => e.Id == id)
            ?? throw new KeyNotFoundException("Event not found.");

        var dto = Map(ev);

        // Indicate if the requesting student is registered
        if (studentUserId.HasValue)
        {
            var studentId = await _db.StudentProfiles
                .Where(s => s.UserId == studentUserId.Value)
                .Select(s => s.Id)
                .FirstOrDefaultAsync();

            dto.IsRegistered = ev.Registrations
                .Any(r => r.StudentId == studentId && !r.IsCancelled);
        }
        return dto;
    }

    public async Task<PagedResponse<EventDto>> GetAllAsync(
        int page, int pageSize, Guid? studentId = null)
    {
        var q = _db.Events
            .AsNoTracking()
            .Include(e => e.Creator)
            .Include(e => e.EventTags).ThenInclude(et => et.Tag)
            .Include(e => e.Registrations)
            .Where(e => e.IsActive)
            .OrderBy(e => e.StartDateTime);

        var total = await q.CountAsync();
        var skip  = (Math.Max(1, page) - 1) * pageSize;
        var items = await q.Skip(skip).Take(pageSize).ToListAsync();

        HashSet<Guid> registered = new();
        if (studentId.HasValue)
        {
            registered = (await _db.EventRegistrations
                .Where(r => r.StudentId == studentId.Value && !r.IsCancelled)
                .Select(r => r.EventId)
                .ToListAsync()).ToHashSet();
        }

        var dtos = items.Select(e => { var d = Map(e); d.IsRegistered = registered.Contains(e.Id); return d; });
        return PagedResponse<EventDto>.Create(dtos, total, page, pageSize);
    }

    public async Task<EventDto> UpdateAsync(
        Guid id, UpdateEventRequest request, Guid requestingUserId)
    {
        var ev = await _db.Events.FindAsync(id)
            ?? throw new KeyNotFoundException("Event not found.");

        if (ev.CreatedBy != requestingUserId)
        {
            var user = await _db.Users.FindAsync(requestingUserId);
            if (user?.Role != UserRole.Admin) throw new UnauthorizedAccessException("Access denied.");
        }

        if (request.Title                is not null) ev.Title                = request.Title.Trim();
        if (request.Description          is not null) ev.Description          = request.Description.Trim();
        if (request.Location             is not null) ev.Location             = request.Location.Trim();
        if (request.StartDateTime        is not null) ev.StartDateTime        = request.StartDateTime.Value;
        if (request.EndDateTime          is not null) ev.EndDateTime          = request.EndDateTime.Value;
        if (request.RegistrationDeadline is not null) ev.RegistrationDeadline = request.RegistrationDeadline;
        if (request.IsActive             is not null) ev.IsActive             = request.IsActive.Value;

        await _db.SaveChangesAsync();
        return await GetByIdAsync(id);
    }

    public async Task DeleteAsync(Guid id)
    {
        var ev = await _db.Events.FindAsync(id) ?? throw new KeyNotFoundException("Event not found.");
        ev.IsActive = false;
        await _db.SaveChangesAsync();
    }

    // ─── Registration ─────────────────────────────────────────────────────────

    public async Task<EventRegistrationDto> RegisterStudentAsync(Guid eventId, Guid studentId)
    {
        var ev = await _db.Events.FindAsync(eventId)
            ?? throw new KeyNotFoundException("Event not found.");

        if (!ev.IsActive)
            throw new InvalidOperationException("Event is no longer active.");

        if (ev.RegistrationDeadline.HasValue && DateTime.UtcNow > ev.RegistrationDeadline.Value)
            throw new InvalidOperationException("Registration deadline has passed.");

        // Check for existing active registration
        var existing = await _db.EventRegistrations
            .FirstOrDefaultAsync(r => r.EventId == eventId && r.StudentId == studentId);

        if (existing is not null)
        {
            if (!existing.IsCancelled)
                throw new ArgumentException("Already registered for this event.");
            // Re-register if previously cancelled
            existing.IsCancelled = false;
            existing.RegisteredAt = DateTime.UtcNow;
            existing.CancelledAt  = null;
            await _db.SaveChangesAsync();
            return await MapRegistrationAsync(existing);
        }

        var reg = new EventRegistration
        {
            Id         = Guid.NewGuid(),
            EventId    = eventId,
            StudentId  = studentId,
            RegisteredAt = DateTime.UtcNow
        };
        await _db.EventRegistrations.AddAsync(reg);
        await _db.SaveChangesAsync();
        return await MapRegistrationAsync(reg);
    }

    public async Task CancelRegistrationAsync(Guid eventId, Guid studentId)
    {
        var reg = await _db.EventRegistrations
            .FirstOrDefaultAsync(r => r.EventId == eventId && r.StudentId == studentId && !r.IsCancelled)
            ?? throw new KeyNotFoundException("Registration not found.");

        reg.IsCancelled = true;
        reg.CancelledAt  = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    public async Task<List<EventRegistrationDto>> GetRegistrationsAsync(Guid eventId)
    {
        var regs = await _db.EventRegistrations
            .AsNoTracking()
            .Include(r => r.Student).ThenInclude(s => s.User)
            .Include(r => r.Event)
            .Where(r => r.EventId == eventId && !r.IsCancelled)
            .OrderBy(r => r.RegisteredAt)
            .ToListAsync();

        var tasks = regs.Select(MapRegistrationAsync);
        return (await Task.WhenAll(tasks)).ToList();
    }

    // ─── Helpers ──────────────────────────────────────────────────────────────

    private static EventDto Map(Event e) => new()
    {
        Id                   = e.Id,
        Title                = e.Title,
        Description          = e.Description,
        EventType            = e.EventType.ToString(),
        Location             = e.Location,
        StartDateTime        = e.StartDateTime,
        EndDateTime          = e.EndDateTime,
        RegistrationDeadline = e.RegistrationDeadline,
        CreatedBy            = e.CreatedBy,
        CreatedByName        = e.Creator?.Name ?? string.Empty,
        MatchingMode         = e.MatchingMode.ToString(),
        IsActive             = e.IsActive,
        TargetTagNames       = e.EventTags?.Select(et => et.Tag?.Name ?? "").ToList() ?? new(),
        RegistrationCount    = e.Registrations?.Count(r => !r.IsCancelled) ?? 0,
        CreatedAt            = e.CreatedAt
    };

    private async Task<EventRegistrationDto> MapRegistrationAsync(EventRegistration r)
    {
        // Eagerly load if not already loaded
        var student = r.Student ?? await _db.StudentProfiles
            .Include(s => s.User)
            .FirstOrDefaultAsync(s => s.Id == r.StudentId);
        var ev = r.Event ?? await _db.Events.FindAsync(r.EventId);

        return new EventRegistrationDto
        {
            Id           = r.Id,
            EventId      = r.EventId,
            EventTitle   = ev?.Title ?? string.Empty,
            StudentId    = r.StudentId,
            StudentName  = student?.User.Name ?? string.Empty,
            RollNumber   = student?.RollNumber ?? string.Empty,
            RegisteredAt = r.RegisteredAt,
            IsCancelled  = r.IsCancelled
        };
    }
}
