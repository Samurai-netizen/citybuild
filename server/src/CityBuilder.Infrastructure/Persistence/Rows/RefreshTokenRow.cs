namespace CityBuilder.Infrastructure.Persistence.Rows;

/// <summary>A row of <c>refresh_tokens</c> (core-instructions/06-data-model.md, M1-12): a hashed refresh token belonging to a player and rotation family.</summary>
public sealed class RefreshTokenRow
{
    /// <summary><c>id</c>, the primary key; set by the application.</summary>
    public Guid Id { get; set; }

    /// <summary><c>player_id</c>: FK to <c>players</c> (cascade).</summary>
    public Guid PlayerId { get; set; }

    /// <summary><c>family_id</c>: rotation family identifier; reuse of any revoked token revokes the family.</summary>
    public Guid FamilyId { get; set; }

    /// <summary><c>token_hash</c>: 32-byte SHA-256 hash of the raw refresh token, unique.</summary>
    public byte[] TokenHash { get; set; } = [];

    /// <summary><c>created_at</c>: when the token was issued (UTC).</summary>
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary><c>expires_at</c>: when the token expires (UTC).</summary>
    public DateTimeOffset ExpiresAt { get; set; }

    /// <summary><c>revoked_at</c>: when the token was rotated or revoked (UTC), or <see langword="null"/> while active.</summary>
    public DateTimeOffset? RevokedAt { get; set; }

    /// <summary><c>replaced_by_id</c>: the successor token's id when rotated, or <see langword="null"/>.</summary>
    public Guid? ReplacedById { get; set; }
}
