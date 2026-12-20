using System.Diagnostics.CodeAnalysis;
using CityBuilder.Application.Cities;
using CityBuilder.Application.Content;
using CityBuilder.Application.Metrics;
using CityBuilder.Application.Persistence;
using CityBuilder.Domain.Ledger;
using CityBuilder.Domain.Players;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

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
/// <param name="players">The stored players.</param>
/// <param name="newCities">Stores the new city on first registration.</param>
/// <param name="refreshTokens">Stores the issued refresh token.</param>
/// <param name="unitOfWork">The transaction and writes.</param>
/// <param name="content">The game content used to create a starter city.</param>
/// <param name="timeProvider">The server clock.</param>
/// <param name="playerEvents">Records initial player metrics events on first registration.</param>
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

    /// <summary>The stored players.</summary>
    private readonly IPlayerRepository _players = players ?? throw new ArgumentNullException(nameof(players));
    /// <summary>Stores a new player's starter city.</summary>
    private readonly INewCityRepository _newCities = newCities ?? throw new ArgumentNullException(nameof(newCities));
    /// <summary>Stores issued refresh tokens.</summary>
    private readonly IRefreshTokenRepository _refreshTokens = refreshTokens ?? throw new ArgumentNullException(nameof(refreshTokens));
    /// <summary>Manages transactions and persistence commits.</summary>
    private readonly IUnitOfWork _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    /// <summary>Game content for starter city creation.</summary>
    private readonly IContentProvider _content = content ?? throw new ArgumentNullException(nameof(content));
    /// <summary>The server clock.</summary>
    private readonly TimeProvider _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
    /// <summary>Records initial player events.</summary>
    private readonly IPlayerEventRepository _playerEvents = playerEvents ?? throw new ArgumentNullException(nameof(playerEvents));

    /// <summary>Whether an install secret has the required length and URL-safe ASCII alphabet (<c>[A-Za-z0-9_-]</c>).</summary>
    /// <param name="installSecret">The secret, or <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when the secret is allowed.</returns>
    public static bool IsValidInstallSecret([NotNullWhen(true)] string? installSecret) =>
        SecretHasher.IsUrlSafeSecret(installSecret, MinInstallSecretLength, MaxInstallSecretLength);

    /// <summary>Authenticates or creates the guest player for <paramref name="installSecret"/> and issues a refresh token.</summary>
    /// <param name="installSecret">The client-generated install secret.</param>
    /// <param name="refreshLifetime">How long the issued refresh token lives.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>The player id, whether the player is new, and the refresh token with its expiry; or <see langword="null"/> if the account is pending deletion.</returns>
    /// <exception cref="ArgumentException">The install secret is not valid or <paramref name="refreshLifetime"/> is not positive.</exception>
    public async Task<GuestAuthResult?> ExecuteAsync(string installSecret, TimeSpan refreshLifetime, CancellationToken cancellationToken)
    {
        if (!IsValidInstallSecret(installSecret))
        {
            throw new ArgumentException(
                $"An install secret must be {MinInstallSecretLength} to {MaxInstallSecretLength} URL-safe ASCII characters.",
                nameof(installSecret));
        }

        if (refreshLifetime <= TimeSpan.Zero)
        {
            throw new ArgumentException("Refresh lifetime must be positive.", nameof(refreshLifetime));
        }

        byte[] secretHash = SecretHasher.HashUtf8(installSecret);
        Player? existing = await _players.FindByInstallSecretHashAsync(secretHash, cancellationToken);
        if (existing is not null)
        {
            return existing.IsDeletionPendingOrDeleted
                ? null
                : await IssueTokenForExistingAsync(existing.Id, refreshLifetime, cancellationToken);
        }

        try
        {
            return await CreatePlayerAndIssueTokenAsync(secretHash, refreshLifetime, cancellationToken);
        }
        catch (DuplicateKeyException)
        {
            Player winner = await _players.FindByInstallSecretHashAsync(secretHash, cancellationToken)
                ?? throw new InvalidOperationException("Guest registration hit a duplicate key, but no player matched the install secret hash.");
            return winner.IsDeletionPendingOrDeleted
                ? null
                : await IssueTokenForExistingAsync(winner.Id, refreshLifetime, cancellationToken);
        }
    }

    /// <summary>Creates a new guest player, starter city, starting grant, initial events, and initial refresh token in one transaction.</summary>
    /// <param name="secretHash">The 32-byte SHA-256 hash of the install secret.</param>
    /// <param name="refreshLifetime">The refresh token lifetime.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>The auth result with <c>IsNewPlayer = true</c>.</returns>
    private async Task<GuestAuthResult> CreatePlayerAndIssueTokenAsync(
        byte[] secretHash, TimeSpan refreshLifetime, CancellationToken cancellationToken)
    {
        DateTimeOffset now = WholeSecond(_timeProvider.GetUtcNow());
        GameContent content = _content.Content;
        Player player = Player.CreateGuest(Guid.CreateVersion7(now), secretHash);
        Guid cityId = Guid.CreateVersion7(now);
        CityState state = CityFactory.CreateStarterCity(content, OrderSeed.Of(cityId), now.ToUnixTimeSeconds());
        var city = new CityAggregate(cityId, player.Id, state, [], now.ToUnixTimeSeconds(), stateVersion: 0, content.ContentVersion);
        LedgerEntry[] startingGrant = state.Purse > 0
            ? [new LedgerEntry(content.Currency, state.Purse, state.Purse, LedgerReason.StartingGrant)]
            : [];

        (string rawRefresh, RefreshToken refreshRow) = BuildNewRefreshToken(player.Id, now, refreshLifetime);

        await using IUnitOfWorkTransaction transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);
        _players.Add(player);
        _newCities.Add(city, startingGrant);
        _playerEvents.Add(SessionEvents.FirstLogin(city, now));
        _refreshTokens.Add(refreshRow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new GuestAuthResult(player.Id, IsNewPlayer: true, rawRefresh, refreshRow.ExpiresAt);
    }

    /// <summary>Issues a fresh refresh token in a new rotation family for an existing guest player.</summary>
    /// <param name="playerId">The existing player's id.</param>
    /// <param name="refreshLifetime">The refresh token lifetime.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>The auth result with <c>IsNewPlayer = false</c>.</returns>
    private async Task<GuestAuthResult> IssueTokenForExistingAsync(
        Guid playerId, TimeSpan refreshLifetime, CancellationToken cancellationToken)
    {
        DateTimeOffset now = WholeSecond(_timeProvider.GetUtcNow());
        (string rawRefresh, RefreshToken refreshRow) = BuildNewRefreshToken(playerId, now, refreshLifetime);

        await using IUnitOfWorkTransaction transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);
        _refreshTokens.Add(refreshRow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new GuestAuthResult(playerId, IsNewPlayer: false, rawRefresh, refreshRow.ExpiresAt);
    }

    /// <summary>Creates a new raw refresh token and its hashed domain row in a new rotation family.</summary>
    /// <param name="playerId">The owning player's id.</param>
    /// <param name="now">The current server time truncated to whole seconds.</param>
    /// <param name="refreshLifetime">How long the token lives.</param>
    /// <returns>The raw token and its stored row representation.</returns>
    private static (string RawToken, RefreshToken Row) BuildNewRefreshToken(Guid playerId, DateTimeOffset now, TimeSpan refreshLifetime)
    {
        string raw = SecretHasher.GenerateToken();
        var row = new RefreshToken(
            id: Guid.CreateVersion7(now),
            playerId: playerId,
            familyId: Guid.CreateVersion7(now),
            tokenHash: SecretHasher.HashUtf8(raw),
            createdAt: now,
            expiresAt: now.Add(refreshLifetime));
        return (raw, row);
    }

    /// <summary>Truncates a timestamp to whole UTC seconds to match JWT and simulation clock precision.</summary>
    /// <param name="value">The timestamp.</param>
    /// <returns>The whole-second UTC timestamp.</returns>
    private static DateTimeOffset WholeSecond(DateTimeOffset value) => DateTimeOffset.FromUnixTimeSeconds(value.ToUnixTimeSeconds());
}
