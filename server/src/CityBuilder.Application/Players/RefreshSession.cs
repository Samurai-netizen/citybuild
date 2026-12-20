using System.Diagnostics.CodeAnalysis;
using CityBuilder.Application.Persistence;

namespace CityBuilder.Application.Players;

/// <summary>Why <see cref="RefreshSession.ExecuteAsync"/> refused a refresh token (for logging only; the HTTP answer is always 401).</summary>
public enum RefreshFailureReason
{
    /// <summary>No stored token matched the hash.</summary>
    NotFound,

    /// <summary>The token was expired at the server clock.</summary>
    Expired,

    /// <summary>The token was already rotated or revoked; the entire rotation family has been revoked.</summary>
    Reused,
}

/// <summary>The result of <see cref="RefreshSession.ExecuteAsync"/>.</summary>
/// <param name="IsSuccess">Whether a new refresh token was issued.</param>
/// <param name="PlayerId">The owning player's id when known.</param>
/// <param name="FamilyId">The rotation family's id when known.</param>
/// <param name="RefreshToken">The new raw refresh token on success.</param>
/// <param name="RefreshExpiresAt">When the new refresh token expires on success (UTC).</param>
/// <param name="FailureReason">Why the refresh failed, or <see langword="null"/> on success.</param>
public sealed record RefreshSessionResult(
    bool IsSuccess,
    Guid? PlayerId,
    Guid? FamilyId,
    string? RefreshToken,
    DateTimeOffset? RefreshExpiresAt,
    RefreshFailureReason? FailureReason)
{
    /// <summary>Creates a successful rotation result.</summary>
    /// <param name="playerId">The owning player's id.</param>
    /// <param name="familyId">The rotation family's id.</param>
    /// <param name="refreshToken">The new raw refresh token.</param>
    /// <param name="refreshExpiresAt">When the new refresh token expires (UTC).</param>
    /// <returns>A successful result.</returns>
    public static RefreshSessionResult Succeeded(Guid playerId, Guid familyId, string refreshToken, DateTimeOffset refreshExpiresAt) =>
        new(true, playerId, familyId, refreshToken, refreshExpiresAt, null);

    /// <summary>Creates a failed refresh result.</summary>
    /// <param name="reason">Why the refresh failed.</param>
    /// <param name="playerId">The owning player's id if known.</param>
    /// <param name="familyId">The rotation family's id if known.</param>
    /// <returns>A failed result.</returns>
    public static RefreshSessionResult Failed(RefreshFailureReason reason, Guid? playerId = null, Guid? familyId = null) =>
        new(false, playerId, familyId, null, null, reason);
}

/// <summary>
/// Rotates a refresh token (<c>core-instructions/05-api-contract.md</c>, <c>POST /api/v1/auth/refresh</c>; M1-12): validates the token
/// against the server clock, rotates it within its family, and revokes the whole family when a revoked/rotated token is reused
/// (<c>07-security-model.md</c>). Scoped.
/// </summary>
public sealed class RefreshSession(IRefreshTokenRepository refreshTokens, IUnitOfWork unitOfWork, TimeProvider timeProvider)
{
    /// <summary>The shortest allowed refresh token text.</summary>
    public const int MinRefreshTokenLength = 32;

    /// <summary>The longest allowed refresh token text.</summary>
    public const int MaxRefreshTokenLength = 128;

    /// <summary>Whether a refresh token has the required length and URL-safe ASCII alphabet (<c>[A-Za-z0-9_-]</c>).</summary>
    /// <param name="refreshToken">The token, or <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when the token shape is allowed.</returns>
    public static bool IsValidRefreshToken([NotNullWhen(true)] string? refreshToken) =>
        throw new NotImplementedException();

    /// <summary>Rotates <paramref name="refreshToken"/> or revokes its family on reuse.</summary>
    /// <param name="refreshToken">The raw refresh token presented by the client.</param>
    /// <param name="refreshLifetime">The sliding lifetime for the successor token.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>The rotation result or failure reason.</returns>
    public Task<RefreshSessionResult> ExecuteAsync(string refreshToken, TimeSpan refreshLifetime, CancellationToken cancellationToken)
    {
        _ = (refreshTokens, unitOfWork, timeProvider, refreshToken, refreshLifetime, cancellationToken);
        throw new NotImplementedException();
    }
}
