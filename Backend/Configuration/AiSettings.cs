namespace VSBians.API.Configuration;

/// <summary>
/// Strongly-typed binding for the AI section in appsettings.json.
/// ApiKey must come from environment variables — never hardcode it.
/// </summary>
public class AiSettings
{
    /// <summary>Supported values: OpenAI, Gemini</summary>
    public string Provider { get; set; } = "OpenAI";

    /// <summary>Read from environment variable AI__ApiKey</summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>e.g. gpt-4o-mini, gemini-1.5-flash</summary>
    public string ModelName { get; set; } = "gpt-4o-mini";

    /// <summary>Max tokens allowed per AI response.</summary>
    public int MaxTokens { get; set; } = 1000;
}
