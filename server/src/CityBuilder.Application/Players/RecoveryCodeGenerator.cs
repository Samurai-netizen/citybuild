using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using System.Text;

namespace CityBuilder.Application.Players;

/// <summary>
/// Generates, normalizes, and hashes Crockford Base32 recovery codes (<c>XXXX-XXXX-XXXX-XXXX</c>, 80 bits entropy; M1-12 Part B).
/// </summary>
public static class RecoveryCodeGenerator
{
    /// <summary>Number of characters in a normalized recovery code (without hyphens).</summary>
    public const int NormalizedLength = 16;

    /// <summary>Number of random salt bytes stored per recovery code.</summary>
    public const int SaltBytes = 16;

    /// <summary>Crockford Base32 alphabet (32 unambiguous ASCII characters: no I, L, O, or U).</summary>
    private const string _alphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

    /// <summary>Generates a cryptographically random recovery code formatted as <c>XXXX-XXXX-XXXX-XXXX</c> (80 bits entropy).</summary>
    /// <returns>The formatted recovery code, to be shown once to the player.</returns>
    public static string Generate()
    {
        // 10 random bytes = 80 bits = 16 groups of 5 bits.
        Span<byte> random = stackalloc byte[10];
        RandomNumberGenerator.Fill(random);

        Span<char> chars = stackalloc char[19];
        int bitBuffer = 0;
        int bitsInBuffer = 0;
        int byteIndex = 0;
        int outIndex = 0;

        for (int i = 0; i < NormalizedLength; i++)
        {
            if (i is 4 or 8 or 12)
            {
                chars[outIndex++] = '-';
            }

            while (bitsInBuffer < 5)
            {
                bitBuffer = (bitBuffer << 8) | random[byteIndex++];
                bitsInBuffer += 8;
            }

            bitsInBuffer -= 5;
            int symbol = (bitBuffer >> bitsInBuffer) & 0x1F;
            chars[outIndex++] = _alphabet[symbol];
        }

        return new string(chars);
    }

    /// <summary>Normalizes a user-entered recovery code (strips hyphens/spaces, uppercases, maps I/L to 1 and O to 0).</summary>
    /// <param name="input">The raw user input.</param>
    /// <param name="normalized">The 16-character canonical Crockford Base32 string on success.</param>
    /// <returns><see langword="true"/> when <paramref name="input"/> is a valid recovery code shape.</returns>
    public static bool TryNormalize(string? input, [NotNullWhen(true)] out string? normalized)
    {
        normalized = null;
        if (string.IsNullOrWhiteSpace(input) || input.Length > 64)
        {
            return false;
        }

        Span<char> buffer = stackalloc char[NormalizedLength];
        int count = 0;
        foreach (char raw in input)
        {
            if (raw is '-' or ' ')
            {
                continue;
            }

            if (count >= NormalizedLength)
            {
                return false;
            }

            char c = char.ToUpperInvariant(raw) switch
            {
                'I' or 'L' => '1',
                'O' => '0',
                var other => other,
            };

            if (_alphabet.IndexOf(c, StringComparison.Ordinal) < 0)
            {
                return false;
            }

            buffer[count++] = c;
        }

        if (count != NormalizedLength)
        {
            return false;
        }

        normalized = new string(buffer);
        return true;
    }

    /// <summary>Generates a 16-byte random salt for hashing a recovery code.</summary>
    /// <returns>The salt bytes.</returns>
    public static byte[] GenerateSalt() => RandomNumberGenerator.GetBytes(SaltBytes);

    /// <summary>Computes the 32-byte indexed lookup digest of a normalized recovery code.</summary>
    /// <param name="normalized">The normalized 16-character code.</param>
    /// <returns>The 32-byte SHA-256 lookup digest.</returns>
    public static byte[] ComputeLookup(string normalized)
    {
        ArgumentException.ThrowIfNullOrEmpty(normalized);
        return SHA256.HashData(Encoding.UTF8.GetBytes("recovery-lookup:" + normalized));
    }

    /// <summary>Computes the 32-byte salted SHA-256 hash of a normalized recovery code.</summary>
    /// <param name="normalized">The normalized 16-character code.</param>
    /// <param name="salt">The 16-byte per-code salt.</param>
    /// <returns>The 32-byte salted hash.</returns>
    public static byte[] HashWithSalt(string normalized, byte[] salt)
    {
        ArgumentException.ThrowIfNullOrEmpty(normalized);
        ArgumentNullException.ThrowIfNull(salt);

        byte[] codeBytes = Encoding.UTF8.GetBytes(normalized);
        byte[] combined = new byte[salt.Length + codeBytes.Length];
        salt.CopyTo(combined, 0);
        codeBytes.CopyTo(combined, salt.Length);
        return SHA256.HashData(combined);
    }

    /// <summary>Verifies <paramref name="normalized"/> against stored <paramref name="expectedHash"/> and <paramref name="salt"/> in constant time.</summary>
    /// <param name="normalized">The normalized 16-character code.</param>
    /// <param name="salt">The stored 16-byte salt.</param>
    /// <param name="expectedHash">The stored 32-byte salted hash.</param>
    /// <returns><see langword="true"/> when the code matches.</returns>
    public static bool Verify(string normalized, byte[] salt, byte[] expectedHash)
    {
        byte[] actual = HashWithSalt(normalized, salt);
        return CryptographicOperations.FixedTimeEquals(actual, expectedHash);
    }
}
