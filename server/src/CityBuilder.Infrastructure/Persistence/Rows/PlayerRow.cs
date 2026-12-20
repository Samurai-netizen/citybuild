namespace CityBuilder.Infrastructure.Persistence.Rows;

/// <summary>A row of <c>players</c> (core-instructions/06-data-model.md): a dev-login player or a guest account (M1-12).</summary>
public sealed class PlayerRow
{
    /// <summary><c>id</c>, the primary key; set by the application, not the database.</summary>
    public Guid Id { get; set; }

    /// <summary><c>dev_name</c>: the name the dev login uses, unique when present; <see langword="null"/> for guest accounts.</summary>
    public string? DevName { get; set; }

    /// <summary><c>install_secret_hash</c>: 32-byte SHA-256 hash of the guest install secret, unique when present.</summary>
    public byte[]? InstallSecretHash { get; set; }

    /// <summary><c>recovery_code_lookup</c>: 32-byte indexed lookup digest of an active recovery code, unique when present.</summary>
    public byte[]? RecoveryCodeLookup { get; set; }

    /// <summary><c>recovery_code_hash</c>: 32-byte salted SHA-256 hash of an active recovery code.</summary>
    public byte[]? RecoveryCodeHash { get; set; }

    /// <summary><c>recovery_code_salt</c>: 16-byte random salt for the active recovery code.</summary>
    public byte[]? RecoveryCodeSalt { get; set; }

    /// <summary><c>deletion_requested_at</c>: when account deletion was requested (UTC), or <see langword="null"/>.</summary>
    public DateTimeOffset? DeletionRequestedAt { get; set; }

    /// <summary><c>deleted_at</c>: when the account was permanently purged (UTC), or <see langword="null"/>.</summary>
    public DateTimeOffset? DeletedAt { get; set; }

    /// <summary><c>created_at</c>: when the player was created (UTC).</summary>
    public DateTimeOffset CreatedAt { get; set; }
}
