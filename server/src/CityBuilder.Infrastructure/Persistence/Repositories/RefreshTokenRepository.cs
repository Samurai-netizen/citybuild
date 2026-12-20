using CityBuilder.Application.Players;
using CityBuilder.Domain.Players;
using CityBuilder.Infrastructure.Persistence.Rows;
using Microsoft.EntityFrameworkCore;

namespace CityBuilder.Infrastructure.Persistence.Repositories;

/// <summary><see cref="IRefreshTokenRepository"/> over <see cref="CityBuilderDbContext"/> (M1-12). Scoped, like the context.</summary>
/// <param name="db">The request's context.</param>
/// <exception cref="ArgumentNullException"><paramref name="db"/> is null.</exception>
public sealed class RefreshTokenRepository(CityBuilderDbContext db) : IRefreshTokenRepository
{
    /// <summary>The request's context.</summary>
    private readonly CityBuilderDbContext _db = db ?? throw new ArgumentNullException(nameof(db));

    /// <inheritdoc />
    public async Task<RefreshToken?> FindByTokenHashForUpdateAsync(byte[] tokenHash, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(tokenHash);

        RefreshTokenRow? row = await _db.RefreshTokens
            .FromSqlInterpolated(
                $"SELECT id, player_id, family_id, token_hash, created_at, expires_at, revoked_at, replaced_by_id FROM refresh_tokens WHERE token_hash = {tokenHash} FOR UPDATE")
            .AsNoTracking()
            .SingleOrDefaultAsync(cancellationToken);

        return row is null
            ? null
            : new RefreshToken(row.Id, row.PlayerId, row.FamilyId, row.TokenHash, row.CreatedAt, row.ExpiresAt, row.RevokedAt, row.ReplacedById);
    }

    /// <inheritdoc />
    public void Add(RefreshToken token)
    {
        ArgumentNullException.ThrowIfNull(token);

        _db.RefreshTokens.Add(new RefreshTokenRow
        {
            Id = token.Id,
            PlayerId = token.PlayerId,
            FamilyId = token.FamilyId,
            TokenHash = [.. token.TokenHash],
            CreatedAt = token.CreatedAt,
            ExpiresAt = token.ExpiresAt,
            RevokedAt = token.RevokedAt,
            ReplacedById = token.ReplacedById,
        });
    }

    /// <inheritdoc />
    public Task MarkRevokedAsync(Guid tokenId, DateTimeOffset revokedAt, Guid? replacedById, CancellationToken cancellationToken) =>
        _db.RefreshTokens
            .Where(t => t.Id == tokenId && t.RevokedAt == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(t => t.RevokedAt, revokedAt)
                    .SetProperty(t => t.ReplacedById, replacedById),
                cancellationToken);

    /// <inheritdoc />
    public Task RevokeFamilyAsync(Guid familyId, DateTimeOffset revokedAt, CancellationToken cancellationToken) =>
        _db.RefreshTokens
            .Where(t => t.FamilyId == familyId && t.RevokedAt == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(t => t.RevokedAt, revokedAt),
                cancellationToken);

    /// <inheritdoc />
    public Task RevokeAllForPlayerAsync(Guid playerId, DateTimeOffset revokedAt, CancellationToken cancellationToken) =>
        _db.RefreshTokens
            .Where(t => t.PlayerId == playerId && t.RevokedAt == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(t => t.RevokedAt, revokedAt),
                cancellationToken);
}
