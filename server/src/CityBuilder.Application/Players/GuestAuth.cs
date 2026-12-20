using System.Diagnostics.CodeAnalysis;
using CityBuilder.Application.Cities;
using CityBuilder.Application.Content;
using CityBuilder.Application.Metrics;
using CityBuilder.Application.Persistence;

namespace CityBuilder.Application.Players;

/// <summary>The result of <see cref="GuestAuth.ExecuteAsync"/>.</summary>
/// <param name="PlayerId">The authenticated player's id.</param>
/// <param name="IsNewPlayer">Whether this request created the player and their starter city.</param>
/// <param name="RefreshToken">The raw refresh token (shown once in the response, stored hashed).</param>
/// <param name="RefreshExpiresAt">When the refresh token expires (UTC).</param>
public sealed record GuestAuthResult(Guid PlayerId, bool IsNewPlayer, string RefreshToken, DateTimeOffset RefreshExpiresAt);

/// <summary>
/// Guest account registration and login (<c>core-instructions/05-api-contract.md</c>, <c>POST /api/v1/auth/guest</c>; M1-12): maps a
/// client-generated install secret (stored as a SHA-256 hash only) to one player and starter city, and issues a refresh token in a new
/// rotation family. Scoped.
/// </summary>
public sealed class GuestAuth(
    IPlayerRepository players,
    INewCityRepository newCities,
    IRefreshTokenRepository refreshTokens,
    IUnitOfWork unitOfWork,
    IContentProvider content,
    TimeProvider timeProvider,
    IPlayerEventRepository playerEvents)
{
    /// <summary>The shortest allowed install secret (32 URL-safe ASCII chars).</summary>
    public const int MinInstallSecretLength = 32;

    /// <summary>The longest allowed install secret (128 URL-safe ASCII chars).</summary>
    public const int MaxInstallSecretLength = 128;

    /// <summary>Whether an install secret has the required length and URL-safe ASCII alphabet (<c>[A-Za-z0-9_-]</c>).</summary>
    /// <param name="installSecret">The secret, or <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when the secret is allowed.</returns>
    public static bool IsValidInstallSecret([NotNullWhen(true)] string? installSecret) =>
        throw new NotImplementedException();

    /// <summary>Authenticates or creates the guest player for <paramref name="installSecret"/> and issues a refresh token.</summary>
    /// <param name="installSecret">The client-generated install secret.</param>
    /// <param name="refreshLifetime">How long the issued refresh token lives.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>The player id, whether the player is new, and the refresh token with its expiry.</returns>
    public Task<GuestAuthResult> ExecuteAsync(string installSecret, TimeSpan refreshLifetime, CancellationToken cancellationToken)
    {
        _ = (players, newCities, refreshTokens, unitOfWork, content, timeProvider, playerEvents, installSecret, refreshLifetime, cancellationToken);
        throw new NotImplementedException();
    }
}
