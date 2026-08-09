namespace VSBians.API.Configuration;

/// <summary>
/// Strongly-typed binding for the JWT section in appsettings.json.
/// Bind via: services.Configure&lt;JwtSettings&gt;(configuration.GetSection("JWT"))
/// </summary>
public class JwtSettings
{
    public string Secret { get; set; } = string.Empty;
    public string Issuer { get; set; } = "VSBians";
    public string Audience { get; set; } = "VSBians";
    public int AccessTokenExpiryMinutes { get; set; } = 60;
    public int RefreshTokenExpiryDays { get; set; } = 7;
}
