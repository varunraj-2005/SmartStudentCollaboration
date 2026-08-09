namespace VSBians.API.Helpers;

/// <summary>
/// Wraps BCrypt operations. Passwords are never stored in plain text.
/// </summary>
public static class PasswordHelper
{
    private const int WorkFactor = 12;

    /// <summary>Creates a BCrypt hash from a plain-text password.</summary>
    public static string Hash(string plainTextPassword)
        => BCrypt.Net.BCrypt.HashPassword(plainTextPassword, WorkFactor);

    /// <summary>
    /// Verifies a plain-text password against a stored BCrypt hash.
    /// Returns false if either argument is null/empty.
    /// </summary>
    public static bool Verify(string plainTextPassword, string hash)
    {
        if (string.IsNullOrWhiteSpace(plainTextPassword) || string.IsNullOrWhiteSpace(hash))
            return false;

        return BCrypt.Net.BCrypt.Verify(plainTextPassword, hash);
    }
}
