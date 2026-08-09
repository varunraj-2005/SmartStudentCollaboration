using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using VSBians.API.Configuration;
using VSBians.API.Entities;

namespace VSBians.API.Authentication;

/// <summary>
/// Generates signed JWT access tokens and cryptographically random refresh tokens.
/// Token payload: userId, email, role.
/// </summary>
public class JwtTokenGenerator
{
    private readonly JwtSettings _jwtSettings;

    public JwtTokenGenerator(IOptions<JwtSettings> jwtSettings)
    {
        _jwtSettings = jwtSettings.Value;
    }

    /// <summary>
    /// Creates a signed JWT containing the user's identity claims.
    /// </summary>
    public string GenerateAccessToken(User user)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.Secret));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub,   user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(JwtRegisteredClaimNames.Name,  user.Name),
            new Claim(ClaimTypes.Role,               user.Role.ToString()),
            new Claim("userId",                      user.Id.ToString()),
            new Claim("role",                        user.Role.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti,   Guid.NewGuid().ToString())
        };

        var token = new JwtSecurityToken(
            issuer:             _jwtSettings.Issuer,
            audience:           _jwtSettings.Audience,
            claims:             claims,
            notBefore:          DateTime.UtcNow,
            expires:            DateTime.UtcNow.AddMinutes(_jwtSettings.AccessTokenExpiryMinutes),
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    /// <summary>
    /// Creates a cryptographically random refresh token.
    /// </summary>
    public string GenerateRefreshToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(64);
        return Convert.ToBase64String(bytes);
    }

    /// <summary>
    /// Returns the expiry DateTime for a new refresh token.
    /// </summary>
    public DateTime GetRefreshTokenExpiry()
        => DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpiryDays);

    /// <summary>
    /// Returns the expiry DateTime for a new access token.
    /// </summary>
    public DateTime GetAccessTokenExpiry()
        => DateTime.UtcNow.AddMinutes(_jwtSettings.AccessTokenExpiryMinutes);
}
