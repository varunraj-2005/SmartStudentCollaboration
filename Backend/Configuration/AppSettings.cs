namespace VSBians.API.Configuration;

/// <summary>
/// General application settings.
/// </summary>
public class AppSettings
{
    /// <summary>
    /// Base URL of this API. Used to generate preview links and in email templates.
    /// Example: https://api.vsbians.edu
    /// </summary>
    public string BaseUrl { get; set; } = "https://localhost:7001";

    /// <summary>
    /// Enables or disables the development data seeder.
    /// Set to false in production.
    /// </summary>
    public bool EnableDataSeeding { get; set; } = true;

    /// <summary>
    /// Controls whether detailed exception info appears in error responses.
    /// Must be false in production.
    /// </summary>
    public bool ShowDetailedErrors { get; set; } = false;
}
