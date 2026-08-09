namespace VSBians.API.Entities;

/// <summary>
/// Stores issued refresh tokens for secure JWT rotation.
/// Token value must be unique. Revoked tokens cannot be reused.
/// </summary>
public class RefreshToken
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    /// <summary>Cryptographically random token value. Must be unique.</summary>
    public string Token { get; set; } = string.Empty;

    public DateTime ExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public bool IsRevoked { get; set; } = false;
    public DateTime? RevokedAt { get; set; }

    /// <summary>IP address the token was issued from (for audit purposes).</summary>
    public string? CreatedByIp { get; set; }
}
