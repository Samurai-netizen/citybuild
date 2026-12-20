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

    /// <summary>Creates a player with all persisted account fields (dev name, install secret hash, recovery code, deletion timestamps).</summary>
    /// <param name="id">The player's id; not <see cref="Guid.Empty"/>.</param>
    /// <param name="devName">The dev login name, or <see langword="null"/> for a guest or deleted account.</param>
    /// <param name="installSecretHash">The 32-byte SHA-256 hash of the install secret, or <see langword="null"/>.</param>
    /// <param name="recoveryCodeLookup">The 32-byte lookup digest of an active recovery code, or <see langword="null"/>.</param>
    /// <param name="recoveryCodeHash">The 32-byte salted hash of an active recovery code, or <see langword="null"/>.</param>
    /// <param name="recoveryCodeSalt">The 16-byte salt of an active recovery code, or <see langword="null"/>.</param>
    /// <param name="deletionRequestedAt">When account deletion was requested (UTC), or <see langword="null"/>.</param>
    /// <param name="deletedAt">When the account was permanently purged (UTC), or <see langword="null"/>.</param>
    /// <exception cref="ArgumentException">The id is empty, an active player has neither credential, or a hash length is wrong.</exception>
    public Player(
        Guid id,
        string? devName,
        byte[]? installSecretHash,
        byte[]? recoveryCodeLookup = null,
        byte[]? recoveryCodeHash = null,
        byte[]? recoveryCodeSalt = null,
        DateTimeOffset? deletionRequestedAt = null,
        DateTimeOffset? deletedAt = null)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("A player id must not be empty.", nameof(id));
        }

        if (deletedAt is null && string.IsNullOrWhiteSpace(devName) && installSecretHash is null)
        {
            throw new ArgumentException("An active player must have a dev name or an install secret hash.", nameof(installSecretHash));
        }

        if (installSecretHash is not null && installSecretHash.Length != SecretHashBytes)
        {
            throw new ArgumentException($"An install secret hash must be {SecretHashBytes} bytes (SHA-256).", nameof(installSecretHash));
        }

        Id = id;
        DevName = devName;
        InstallSecretHash = installSecretHash is null ? null : [.. installSecretHash];
        RecoveryCodeLookup = recoveryCodeLookup is null ? null : [.. recoveryCodeLookup];
        RecoveryCodeHash = recoveryCodeHash is null ? null : [.. recoveryCodeHash];
        RecoveryCodeSalt = recoveryCodeSalt is null ? null : [.. recoveryCodeSalt];
        DeletionRequestedAt = deletionRequestedAt;
        DeletedAt = deletedAt;
    }

    /// <summary>Creates a guest player bound to a hashed install secret.</summary>
    /// <param name="id">The player's id; not <see cref="Guid.Empty"/>.</param>
    /// <param name="installSecretHash">The 32-byte SHA-256 hash of the install secret.</param>
    /// <returns>The guest player.</returns>
    public static Player CreateGuest(Guid id, byte[] installSecretHash) => new(id, null, installSecretHash);

    /// <summary>The player's id; the city and the command receipts belong to it.</summary>
    public Guid Id { get; }

    /// <summary>The name the dev login uses, unique per player when present; <see langword="null"/> for guest or deleted accounts.</summary>
    public string? DevName { get; }

    /// <summary>The 32-byte SHA-256 hash of the guest install secret, or <see langword="null"/> for dev-only or deleted accounts.</summary>
    public byte[]? InstallSecretHash { get; }

    /// <summary>The 32-byte indexed lookup digest of an active recovery code, or <see langword="null"/>.</summary>
    public byte[]? RecoveryCodeLookup { get; }

    /// <summary>The 32-byte salted SHA-256 hash of an active recovery code, or <see langword="null"/>.</summary>
    public byte[]? RecoveryCodeHash { get; }

    /// <summary>The 16-byte salt of an active recovery code, or <see langword="null"/>.</summary>
    public byte[]? RecoveryCodeSalt { get; }

    /// <summary>When account deletion was requested (UTC), or <see langword="null"/> while active.</summary>
    public DateTimeOffset? DeletionRequestedAt { get; }

    /// <summary>When the account was permanently purged (UTC), or <see langword="null"/> while not yet purged.</summary>
    public DateTimeOffset? DeletedAt { get; }

    /// <summary>Whether deletion has been requested or completed (the account may no longer authenticate or play).</summary>
    public bool IsDeletionPendingOrDeleted => DeletionRequestedAt is not null || DeletedAt is not null;
}
