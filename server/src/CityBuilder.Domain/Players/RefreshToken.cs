namespace CityBuilder.Domain.Players;

/// <summary>
/// A stored refresh token (<c>core-instructions/06-data-model.md</c>, <c>refresh_tokens</c>): belongs to a player and a rotation
/// <see cref="FamilyId"/>. Each refresh rotates to a new token and revokes the old one; reusing a revoked token revokes the whole family
/// (<c>07-security-model.md</c>).
/// </summary>
public sealed class RefreshToken
{
    /// <summary>Creates a refresh token row representation.</summary>
    /// <param name="id">The token's id; not <see cref="Guid.Empty"/>.</param>
    /// <param name="playerId">The owning player's id; not <see cref="Guid.Empty"/>.</param>
    /// <param name="familyId">The rotation family's id; not <see cref="Guid.Empty"/>.</param>
    /// <param name="tokenHash">The SHA-256 hash of the raw refresh token (32 bytes).</param>
    /// <param name="createdAt">When the token was issued (UTC).</param>
    /// <param name="expiresAt">When the token expires (UTC); after <paramref name="createdAt"/>.</param>
    /// <param name="revokedAt">When the token was rotated or revoked (UTC), or <see langword="null"/> while active.</param>
    /// <param name="replacedById">The successor token's id when rotated, or <see langword="null"/>.</param>
    /// <exception cref="ArgumentException">An id is empty, the hash is not 32 bytes, or <paramref name="expiresAt"/> is not after <paramref name="createdAt"/>.</exception>
    public RefreshToken(
        Guid id,
        Guid playerId,
        Guid familyId,
        byte[] tokenHash,
        DateTimeOffset createdAt,
        DateTimeOffset expiresAt,
        DateTimeOffset? revokedAt = null,
        Guid? replacedById = null)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("A refresh token id must not be empty.", nameof(id));
        }

        if (playerId == Guid.Empty)
        {
            throw new ArgumentException("A player id must not be empty.", nameof(playerId));
        }

        if (familyId == Guid.Empty)
        {
            throw new ArgumentException("A token family id must not be empty.", nameof(familyId));
        }

        ArgumentNullException.ThrowIfNull(tokenHash);
        if (tokenHash.Length != 32)
        {
            throw new ArgumentException("A refresh token hash must be 32 bytes (SHA-256).", nameof(tokenHash));
        }

        if (expiresAt <= createdAt)
        {
            throw new ArgumentException("A refresh token must expire after it is created.", nameof(expiresAt));
        }

        Id = id;
        PlayerId = playerId;
        FamilyId = familyId;
        TokenHash = [.. tokenHash];
        CreatedAt = createdAt;
        ExpiresAt = expiresAt;
        RevokedAt = revokedAt;
        ReplacedById = replacedById;
    }

    /// <summary>The token's id.</summary>
    public Guid Id { get; }

    /// <summary>The owning player's id.</summary>
    public Guid PlayerId { get; }

    /// <summary>The rotation family's id; reuse of any revoked token in this family revokes the whole family.</summary>
    public Guid FamilyId { get; }

    /// <summary>The 32-byte SHA-256 hash of the raw refresh token.</summary>
    public byte[] TokenHash { get; }

    /// <summary>When the token was issued (UTC).</summary>
    public DateTimeOffset CreatedAt { get; }

    /// <summary>When the token expires (UTC).</summary>
    public DateTimeOffset ExpiresAt { get; }

    /// <summary>When the token was rotated or revoked (UTC), or <see langword="null"/> while active.</summary>
    public DateTimeOffset? RevokedAt { get; }

    /// <summary>The successor token's id when rotated, or <see langword="null"/>.</summary>
    public Guid? ReplacedById { get; }

    /// <summary>Whether the token has already been rotated or revoked.</summary>
    public bool IsRevoked => RevokedAt is not null;

    /// <summary>Whether the token is expired at <paramref name="now"/>.</summary>
    /// <param name="now">The server's current time (UTC).</param>
    /// <returns><see langword="true"/> when <paramref name="now"/> is at or past <see cref="ExpiresAt"/>.</returns>
    public bool IsExpiredAt(DateTimeOffset now) => now >= ExpiresAt;
}
