using CityBuilder.Domain.Players;

namespace CityBuilder.Application.Players;

/// <summary>
/// The port to stored refresh tokens (<c>core-instructions/06-data-model.md</c>, <c>refresh_tokens</c>): lookup with a row lock for
/// rotation and reuse detection, adding new tokens, and revoking a single token, a rotation family, or all of a player's tokens.
/// </summary>
public interface IRefreshTokenRepository
{
    /// <summary>Finds the refresh token with the given SHA-256 hash, locking the row for update inside the current transaction.</summary>
    /// <param name="tokenHash">The 32-byte SHA-256 hash of the raw refresh token.</param>
    /// <param name="cancellationToken">Cancels the lookup.</param>
    /// <returns>The token, or <see langword="null"/> when no token has that hash.</returns>
    Task<RefreshToken?> FindByTokenHashForUpdateAsync(byte[] tokenHash, CancellationToken cancellationToken);

    /// <summary>Stages a new refresh token for the next <see cref="Persistence.IUnitOfWork.SaveChangesAsync"/>.</summary>
    /// <param name="token">The new token.</param>
    void Add(RefreshToken token);

    /// <summary>Marks one token as revoked (for example when rotated to <paramref name="replacedById"/>).</summary>
    /// <param name="tokenId">The token to revoke.</param>
    /// <param name="revokedAt">The server time of revocation (UTC).</param>
    /// <param name="replacedById">The successor token's id when rotated, or <see langword="null"/>.</param>
    /// <param name="cancellationToken">Cancels the update.</param>
    /// <returns>A task that completes when the update is staged or applied.</returns>
    Task MarkRevokedAsync(Guid tokenId, DateTimeOffset revokedAt, Guid? replacedById, CancellationToken cancellationToken);

    /// <summary>Revokes every active token in the rotation family (stolen-token reuse detection).</summary>
    /// <param name="familyId">The family to revoke.</param>
    /// <param name="revokedAt">The server time of revocation (UTC).</param>
    /// <param name="cancellationToken">Cancels the update.</param>
    /// <returns>A task that completes when the revocation is applied.</returns>
    Task RevokeFamilyAsync(Guid familyId, DateTimeOffset revokedAt, CancellationToken cancellationToken);

    /// <summary>Revokes every active refresh token belonging to <paramref name="playerId"/> (recovery or account deletion).</summary>
    /// <param name="playerId">The player whose sessions end.</param>
    /// <param name="revokedAt">The server time of revocation (UTC).</param>
    /// <param name="cancellationToken">Cancels the update.</param>
    /// <returns>A task that completes when the revocation is applied.</returns>
    Task RevokeAllForPlayerAsync(Guid playerId, DateTimeOffset revokedAt, CancellationToken cancellationToken);
}
