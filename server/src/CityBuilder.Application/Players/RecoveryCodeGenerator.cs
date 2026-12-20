using System.Diagnostics.CodeAnalysis;

namespace CityBuilder.Application.Players;

/// <summary>
/// Generates, normalizes, and hashes Crockford Base32 recovery codes (<c>XXXX-XXXX-XXXX-XXXX</c>, ~80 bits entropy; M1-12 Part B).
/// </summary>
public static class RecoveryCodeGenerator
{
    /// <summary>Number of characters in a normalized recovery code (without hyphens).</summary>
    public const int NormalizedLength = 16;

    /// <summary>Number of random salt bytes stored per recovery code.</summary>
    public const int SaltBytes = 16;

    /// <summary>Generates a cryptographically random recovery code formatted as <c>XXXX-XXXX-XXXX-XXXX</c>.</summary>
    /// <returns>The formatted recovery code, to be shown once to the player.</returns>
    public static string Generate() => throw new NotImplementedException();

    /// <summary>Normalizes a user-entered recovery code (strips hyphens/spaces, uppercases, maps I/L to 1 and O to 0).</summary>
    /// <param name="input">The raw user input.</param>
    /// <param name="normalized">The 16-character canonical Crockford Base32 string on success.</param>
    /// <returns><see langword="true"/> when <paramref name="input"/> is a valid recovery code shape.</returns>
    public static bool TryNormalize(string? input, [NotNullWhen(true)] out string? normalized)
    {
        _ = input;
        normalized = null;
        throw new NotImplementedException();
    }

    /// <summary>Generates a 16-byte random salt for hashing a recovery code.</summary>
    /// <returns>The salt bytes.</returns>
    public static byte[] GenerateSalt() => throw new NotImplementedException();

    /// <summary>Computes the 32-byte indexed lookup digest of a normalized recovery code.</summary>
    /// <param name="normalized">The normalized 16-character code.</param>
    /// <returns>The 32-byte SHA-256 lookup digest.</returns>
    public static byte[] ComputeLookup(string normalized) => throw new NotImplementedException();

    /// <summary>Computes the 32-byte salted SHA-256 hash of a normalized recovery code.</summary>
    /// <param name="normalized">The normalized 16-character code.</param>
    /// <param name="salt">The 16-byte per-code salt.</param>
    /// <returns>The 32-byte salted hash.</returns>
    public static byte[] HashWithSalt(string normalized, byte[] salt) => throw new NotImplementedException();

    /// <summary>Verifies <paramref name="normalized"/> against stored <paramref name="expectedHash"/> and <paramref name="salt"/> in constant time.</summary>
    /// <param name="normalized">The normalized 16-character code.</param>
    /// <param name="salt">The stored 16-byte salt.</param>
    /// <param name="expectedHash">The stored 32-byte salted hash.</param>
    /// <returns><see langword="true"/> when the code matches.</returns>
    public static bool Verify(string normalized, byte[] salt, byte[] expectedHash) => throw new NotImplementedException();
}
