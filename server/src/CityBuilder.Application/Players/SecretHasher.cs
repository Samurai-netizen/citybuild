using System.Security.Cryptography;
using System.Text;

namespace CityBuilder.Application.Players;

/// <summary>
/// Cryptographic helpers for guest install secrets and refresh tokens (M1-12, <c>core-instructions/07-security-model.md</c>):
/// generates 256-bit URL-safe random tokens and computes SHA-256 hashes so plaintext secrets are never stored.
/// </summary>
public static class SecretHasher
{
    /// <summary>The number of random bytes in a generated refresh token (256 bits of entropy).</summary>
    public const int GeneratedTokenBytes = 32;

    /// <summary>Computes the 32-byte SHA-256 hash of <paramref name="value"/> encoded as UTF-8.</summary>
    /// <param name="value">The raw secret text; must not be null or empty.</param>
    /// <returns>The 32-byte SHA-256 digest.</returns>
    public static byte[] HashUtf8(string value)
    {
        ArgumentException.ThrowIfNullOrEmpty(value);
        return SHA256.HashData(Encoding.UTF8.GetBytes(value));
    }

    /// <summary>Generates a cryptographically random 256-bit token encoded as unpadded Base64Url (43 ASCII chars).</summary>
    /// <returns>The raw token string.</returns>
    public static string GenerateToken()
    {
        Span<byte> bytes = stackalloc byte[GeneratedTokenBytes];
        RandomNumberGenerator.Fill(bytes);
        return Convert.ToBase64String(bytes)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
    }

    /// <summary>Whether <paramref name="value"/> consists exclusively of URL-safe ASCII characters (<c>[A-Za-z0-9_-]</c>) within the given length bounds.</summary>
    /// <param name="value">The candidate string.</param>
    /// <param name="minLength">Minimum allowed length (inclusive).</param>
    /// <param name="maxLength">Maximum allowed length (inclusive).</param>
    /// <returns><see langword="true"/> when valid.</returns>
    public static bool IsUrlSafeSecret(string? value, int minLength, int maxLength)
    {
        if (value is null || value.Length < minLength || value.Length > maxLength)
        {
            return false;
        }

        foreach (char c in value)
        {
            if (!char.IsAsciiLetterOrDigit(c) && c is not ('_' or '-'))
            {
                return false;
            }
        }

        return true;
    }
}
