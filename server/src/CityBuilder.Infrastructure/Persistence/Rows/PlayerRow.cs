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

    /// <summary><c>created_at</c>: when the player was created (UTC).</summary>
    public DateTimeOffset CreatedAt { get; set; }
}
