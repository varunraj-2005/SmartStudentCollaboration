using VSBians.API.Enums;

namespace VSBians.API.Interfaces;

/// <summary>
/// Validates and parses Google Drive/Docs/Sheets/Slides URLs.
/// Isolated behind this interface so Google Drive API can be added later
/// without touching submission logic.
/// </summary>
public interface IGoogleDriveService
{
    bool ValidateUrl(string url);
    string? ExtractResourceId(string url);
    ResourceType GetResourceType(string url);
    string BuildViewUrl(string resourceId, ResourceType type);
    string BuildPreviewUrl(string resourceId, ResourceType type);
}
