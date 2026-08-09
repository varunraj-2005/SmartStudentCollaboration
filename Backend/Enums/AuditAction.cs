namespace VSBians.API.Enums;

public enum AuditAction
{
    // Auth
    Login = 1,
    Logout = 2,
    Register = 3,
    TokenRefresh = 4,

    // Tags
    TagAssigned = 10,
    TagRemoved = 11,
    ExcelImport = 12,

    // Announcements
    AnnouncementCreated = 20,
    AnnouncementUpdated = 21,
    AnnouncementDeleted = 22,

    // Events
    EventCreated = 30,
    EventUpdated = 31,
    EventDeleted = 32,
    EventRegistered = 33,
    EventCancelled = 34,

    // Assignments
    AssignmentCreated = 40,
    AssignmentUpdated = 41,
    AssignmentDeleted = 42,
    AssignmentSubmitted = 43,
    AssignmentResubmitted = 44,
    AssignmentGraded = 45,

    // Profile
    ProfileUpdated = 50,
    PasswordChanged = 51,

    // Admin
    UserCreated = 60,
    UserUpdated = 61,
    UserDeactivated = 62,
    UserActivated = 63,

    // Placement
    PlacementCreated = 70,

    // Collaboration
    CollaborationCreated = 80,
    CollaborationJoined = 81
}
