namespace CityBuilder.Domain.Players;

/// <summary>
/// A player account (<c>core-instructions/06-data-model.md</c>, <c>players</c>): either a development-login player (with
/// <see cref="DevName"/>) or a guest account (with <see cref="InstallSecretHash"/>, M1-12). Immutable.
/// </summary>
public sealed class Player
{
    /// <summary>The required length in bytes of a SHA-256 install secret hash.</summary>
    public const int SecretHashBytes = 32;

    /// <summary>Creates a development-login player, for example when the dev login sees a new name or a repository loads one.</summary>
    /// <param name="id">The player's id, set by the application; not <see cref="Guid.Empty"/>.</param>
    /// <param name="devName">The name the dev login uses, unique per player; not blank.</param>
    /// <exception cref="ArgumentException">The id is empty or the name is blank.</exception>
    public Player(Guid id, string devName)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("A player id must not be empty.", nameof(id));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(devName);

        Id = id;
        DevName = devName;
    }

    /// <summary>Creates a player with an optional dev name and optional install secret hash (used by guest auth and persistence).</summary>
    /// <param name="id">The player's id; not <see cref="Guid.Empty"/>.</param>
    /// <param name="devName">The dev login name, or <see langword="null"/> for a guest account.</param>
    /// <param name="installSecretHash">The 32-byte SHA-256 hash of the install secret, or <see langword="null"/> for a dev-only account.</param>
    /// <exception cref="ArgumentException">The id is empty, both credentials are missing, or the hash is not 32 bytes.</exception>
    public Player(Guid id, string? devName, byte[]? installSecretHash)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("A player id must not be empty.", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(devName) && installSecretHash is null)
        {
            throw new ArgumentException("A player must have a dev name or an install secret hash.", nameof(installSecretHash));
        }

        if (installSecretHash is not null && installSecretHash.Length != SecretHashBytes)
        {
            throw new ArgumentException($"An install secret hash must be {SecretHashBytes} bytes (SHA-256).", nameof(installSecretHash));
        }

        Id = id;
        DevName = devName;
        InstallSecretHash = installSecretHash is null ? null : [.. installSecretHash];
    }

    /// <summary>Creates a guest player bound to a hashed install secret.</summary>
    /// <param name="id">The player's id; not <see cref="Guid.Empty"/>.</param>
    /// <param name="installSecretHash">The 32-byte SHA-256 hash of the install secret.</param>
    /// <returns>The guest player.</returns>
    public static Player CreateGuest(Guid id, byte[] installSecretHash) => new(id, null, installSecretHash);

    /// <summary>The player's id; the city and the command receipts belong to it.</summary>
    public Guid Id { get; }

    /// <summary>The name the dev login uses, unique per player when present; <see langword="null"/> for guest accounts.</summary>
    public string? DevName { get; }

    /// <summary>The 32-byte SHA-256 hash of the guest install secret, or <see langword="null"/> for dev-only accounts.</summary>
    public byte[]? InstallSecretHash { get; }
}
