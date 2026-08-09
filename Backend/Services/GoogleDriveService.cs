using System.Text.RegularExpressions;
using VSBians.API.Enums;
using VSBians.API.Interfaces;

namespace VSBians.API.Services;

/// <summary>
/// Parses and validates Google Drive / Docs / Sheets / Slides URLs.
/// Does NOT make any network calls or bypass Google permissions.
/// The original URL is always the authoritative source.
/// </summary>
public class GoogleDriveService : IGoogleDriveService
{
    private static readonly HashSet<string> AllowedHosts = new(StringComparer.OrdinalIgnoreCase)
    {
        "drive.google.com",
        "docs.google.com",
        "sheets.google.com",
        "slides.google.com"
    };

    // Regex patterns to extract the resource ID from each URL type
    private static readonly (Regex pattern, ResourceType type)[] Patterns =
    {
        (new Regex(@"drive\.google\.com/file/d/([a-zA-Z0-9_\-]+)",      RegexOptions.Compiled), ResourceType.File),
        (new Regex(@"drive\.google\.com/drive/folders/([a-zA-Z0-9_\-]+)", RegexOptions.Compiled), ResourceType.Folder),
        (new Regex(@"docs\.google\.com/document/d/([a-zA-Z0-9_\-]+)",   RegexOptions.Compiled), ResourceType.Document),
        (new Regex(@"docs\.google\.com/spreadsheets/d/([a-zA-Z0-9_\-]+)", RegexOptions.Compiled), ResourceType.Spreadsheet),
        (new Regex(@"docs\.google\.com/presentation/d/([a-zA-Z0-9_\-]+)", RegexOptions.Compiled), ResourceType.Presentation),
        (new Regex(@"sheets\.google\.com/spreadsheets/d/([a-zA-Z0-9_\-]+)", RegexOptions.Compiled), ResourceType.Spreadsheet),
        (new Regex(@"slides\.google\.com/presentation/d/([a-zA-Z0-9_\-]+)", RegexOptions.Compiled), ResourceType.Presentation),
    };

    public bool ValidateUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url)) return false;

        // Safe URI parsing — no string hacking
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) return false;
        if (uri.Scheme != "https" && uri.Scheme != "http")      return false;

        // Host must be an allowed Google service
        var host = uri.Host.ToLowerInvariant();
        // Strip "www." prefix if present
        if (host.StartsWith("www.")) host = host[4..];
        return AllowedHosts.Contains(host);
    }

    public string? ExtractResourceId(string url)
    {
        foreach (var (pattern, _) in Patterns)
        {
            var match = pattern.Match(url);
            if (match.Success) return match.Groups[1].Value;
        }
        return null;
    }

    public ResourceType GetResourceType(string url)
    {
        foreach (var (pattern, type) in Patterns)
        {
            if (pattern.IsMatch(url)) return type;
        }
        return ResourceType.Unknown;
    }

    public string BuildViewUrl(string resourceId, ResourceType type) => type switch
    {
        ResourceType.File         => $"https://drive.google.com/file/d/{resourceId}/view",
        ResourceType.Folder       => $"https://drive.google.com/drive/folders/{resourceId}",
        ResourceType.Document     => $"https://docs.google.com/document/d/{resourceId}/view",
        ResourceType.Spreadsheet  => $"https://docs.google.com/spreadsheets/d/{resourceId}/view",
        ResourceType.Presentation => $"https://docs.google.com/presentation/d/{resourceId}/view",
        _                         => $"https://drive.google.com/open?id={resourceId}"
    };

    public string BuildPreviewUrl(string resourceId, ResourceType type) => type switch
    {
        ResourceType.File         => $"https://drive.google.com/file/d/{resourceId}/preview",
        ResourceType.Document     => $"https://docs.google.com/document/d/{resourceId}/preview",
        ResourceType.Spreadsheet  => $"https://docs.google.com/spreadsheets/d/{resourceId}/preview",
        ResourceType.Presentation => $"https://docs.google.com/presentation/d/{resourceId}/preview",
        _                         => BuildViewUrl(resourceId, type)
    };
}
