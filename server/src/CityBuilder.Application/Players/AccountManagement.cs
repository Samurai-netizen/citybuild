using CityBuilder.Application.Persistence;
using CityBuilder.Domain.Players;

namespace CityBuilder.Application.Players;

/// <summary>
/// Issues a single-use recovery code for an authenticated player (<c>POST /api/v1/account/recovery-code</c>; M1-12 Part B).
/// The raw code is returned once and stored only as a lookup digest + salted SHA-256 hash; calling again replaces any previous code.
/// </summary>
/// <param name="players">The stored players.</param>
/// <param name="unitOfWork">Manages the transaction.</param>
public sealed class IssueRecoveryCode(IPlayerRepository players, IUnitOfWork unitOfWork)
{
    /// <summary>The stored players.</summary>
    private readonly IPlayerRepository _players = players ?? throw new ArgumentNullException(nameof(players));
    /// <summary>Manages transactions.</summary>
    private readonly IUnitOfWork _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));

    /// <summary>Generates and stores a new recovery code for <paramref name="playerId"/>.</summary>
    /// <param name="playerId">The authenticated player's id.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>The formatted recovery code, or <see langword="null"/> when the player is missing or pending deletion.</returns>
    public async Task<string?> ExecuteAsync(Guid playerId, CancellationToken cancellationToken)
    {
        Player? player = await _players.FindByIdAsync(playerId, cancellationToken);
        if (player is null || player.IsDeletionPendingOrDeleted)
        {
            return null;
        }

        string formatted = RecoveryCodeGenerator.Generate();
        if (!RecoveryCodeGenerator.TryNormalize(formatted, out string? normalized))
        {
            throw new InvalidOperationException("Generated recovery code failed normalization.");
        }

        byte[] lookup = RecoveryCodeGenerator.ComputeLookup(normalized);
        byte[] salt = RecoveryCodeGenerator.GenerateSalt();
        byte[] hash = RecoveryCodeGenerator.HashWithSalt(normalized, salt);

        await using IUnitOfWorkTransaction transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);
        await _players.SetRecoveryCodeAsync(playerId, lookup, hash, salt, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return formatted;
    }
}

/// <summary>Why <see cref="RecoverAccount.ExecuteAsync"/> failed (for logging only; HTTP answers 401).</summary>
public enum RecoverFailureReason
{
    /// <summary>No active player matched the recovery code.</summary>
    InvalidCode,

    /// <summary>The new install secret is already bound to another player.</summary>
    InstallSecretInUse,
}

/// <summary>Result of <see cref="RecoverAccount.ExecuteAsync"/>.</summary>
/// <param name="IsSuccess">Whether the account was transferred.</param>
/// <param name="PlayerId">The recovered player's id on success.</param>
/// <param name="RefreshToken">The new raw refresh token on success.</param>
/// <param name="RefreshExpiresAt">When the new refresh token expires on success (UTC).</param>
/// <param name="FailureReason">Why recovery failed, or <see langword="null"/> on success.</param>
public sealed record RecoverAccountResult(
    bool IsSuccess,
    Guid? PlayerId,
    string? RefreshToken,
    DateTimeOffset? RefreshExpiresAt,
    RecoverFailureReason? FailureReason)
{
    /// <summary>Creates a successful recovery result.</summary>
    /// <param name="playerId">The recovered player's id.</param>
    /// <param name="refreshToken">The new raw refresh token.</param>
    /// <param name="refreshExpiresAt">When the refresh token expires (UTC).</param>
    /// <returns>A successful result.</returns>
    public static RecoverAccountResult Succeeded(Guid playerId, string refreshToken, DateTimeOffset refreshExpiresAt) =>
        new(true, playerId, refreshToken, refreshExpiresAt, null);

    /// <summary>Creates a failed recovery result.</summary>
    /// <param name="reason">Why recovery failed.</param>
    /// <returns>A failed result.</returns>
    public static RecoverAccountResult Failed(RecoverFailureReason reason) =>
        new(false, null, null, null, reason);
}

/// <summary>
/// Transfers a player's town to a new install secret using a recovery code (<c>POST /api/v1/auth/recover</c>; M1-12 Part B),
/// consumes the code, revokes all prior refresh tokens, and issues a fresh refresh token.
/// </summary>
/// <param name="players">The stored players.</param>
/// <param name="refreshTokens">The stored refresh tokens.</param>
/// <param name="unitOfWork">Manages the transaction.</param>
/// <param name="timeProvider">The server clock.</param>
public sealed class RecoverAccount(
    IPlayerRepository players,
    IRefreshTokenRepository refreshTokens,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    /// <summary>The stored players.</summary>
    private readonly IPlayerRepository _players = players ?? throw new ArgumentNullException(nameof(players));
    /// <summary>The stored refresh tokens.</summary>
    private readonly IRefreshTokenRepository _refreshTokens = refreshTokens ?? throw new ArgumentNullException(nameof(refreshTokens));
    /// <summary>Manages transactions.</summary>
    private readonly IUnitOfWork _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    /// <summary>The server clock.</summary>
    private readonly TimeProvider _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));

    /// <summary>Verifies <paramref name="recoveryCode"/>, binds <paramref name="newInstallSecret"/>, revokes old sessions, and issues a new refresh token.</summary>
    /// <param name="recoveryCode">The recovery code entered by the player.</param>
    /// <param name="newInstallSecret">The new install's secret.</param>
    /// <param name="refreshLifetime">The refresh token lifetime.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>The recovery result.</returns>
    /// <exception cref="ArgumentException">The install secret or lifetime is invalid.</exception>
    public async Task<RecoverAccountResult> ExecuteAsync(
        string recoveryCode, string newInstallSecret, TimeSpan refreshLifetime, CancellationToken cancellationToken)
    {
        if (!GuestAuth.IsValidInstallSecret(newInstallSecret))
        {
            throw new ArgumentException("Invalid newInstallSecret.", nameof(newInstallSecret));
        }

        if (refreshLifetime <= TimeSpan.Zero)
        {
            throw new ArgumentException("Refresh lifetime must be positive.", nameof(refreshLifetime));
        }

        if (!RecoveryCodeGenerator.TryNormalize(recoveryCode, out string? normalized))
        {
            return RecoverAccountResult.Failed(RecoverFailureReason.InvalidCode);
        }

        byte[] lookup = RecoveryCodeGenerator.ComputeLookup(normalized);
        Player? player = await _players.FindByRecoveryCodeLookupAsync(lookup, cancellationToken);
        if (player is null
            || player.IsDeletionPendingOrDeleted
            || player.RecoveryCodeHash is null
            || player.RecoveryCodeSalt is null
            || !RecoveryCodeGenerator.Verify(normalized, player.RecoveryCodeSalt, player.RecoveryCodeHash))
        {
            return RecoverAccountResult.Failed(RecoverFailureReason.InvalidCode);
        }

        byte[] newSecretHash = SecretHasher.HashUtf8(newInstallSecret);
        Player? collision = await _players.FindByInstallSecretHashAsync(newSecretHash, cancellationToken);
        if (collision is not null && collision.Id != player.Id)
        {
            return RecoverAccountResult.Failed(RecoverFailureReason.InstallSecretInUse);
        }

        DateTimeOffset now = DateTimeOffset.FromUnixTimeSeconds(_timeProvider.GetUtcNow().ToUnixTimeSeconds());
        string rawRefresh = SecretHasher.GenerateToken();
        var nextToken = new RefreshToken(
            id: Guid.CreateVersion7(now),
            playerId: player.Id,
            familyId: Guid.CreateVersion7(now),
            tokenHash: SecretHasher.HashUtf8(rawRefresh),
            createdAt: now,
            expiresAt: now.Add(refreshLifetime));

        try
        {
            await using IUnitOfWorkTransaction transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);
            await _players.TransferInstallSecretAndClearRecoveryAsync(player.Id, newSecretHash, cancellationToken);
            await _refreshTokens.RevokeAllForPlayerAsync(player.Id, now, cancellationToken);
            _refreshTokens.Add(nextToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DuplicateKeyException)
        {
            return RecoverAccountResult.Failed(RecoverFailureReason.InstallSecretInUse);
        }

        return RecoverAccountResult.Succeeded(player.Id, rawRefresh, nextToken.ExpiresAt);
    }
}

/// <summary>Result of <see cref="DeleteAccount.ExecuteAsync"/>.</summary>
/// <param name="RequestedAtUtc">When deletion was recorded (UTC).</param>
/// <param name="PurgeAfterUtc">When the grace period ends and permanent purge may run (UTC).</param>
public sealed record DeleteAccountResult(DateTimeOffset RequestedAtUtc, DateTimeOffset PurgeAfterUtc);

/// <summary>
/// Requests deletion of an authenticated player's account (<c>POST /api/v1/account/delete</c>; M1-12 Part B): stamps
/// <c>deletion_requested_at</c> and immediately revokes all refresh tokens; permanent purge runs after the grace period.
/// </summary>
/// <param name="players">The stored players.</param>
/// <param name="refreshTokens">The stored refresh tokens.</param>
/// <param name="unitOfWork">Manages the transaction.</param>
/// <param name="timeProvider">The server clock.</param>
public sealed class DeleteAccount(
    IPlayerRepository players,
    IRefreshTokenRepository refreshTokens,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    /// <summary>The stored players.</summary>
    private readonly IPlayerRepository _players = players ?? throw new ArgumentNullException(nameof(players));
    /// <summary>The stored refresh tokens.</summary>
    private readonly IRefreshTokenRepository _refreshTokens = refreshTokens ?? throw new ArgumentNullException(nameof(refreshTokens));
    /// <summary>Manages transactions.</summary>
    private readonly IUnitOfWork _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    /// <summary>The server clock.</summary>
    private readonly TimeProvider _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));

    /// <summary>Marks <paramref name="playerId"/> for deletion and revokes all of their sessions.</summary>
    /// <param name="playerId">The authenticated player's id.</param>
    /// <param name="gracePeriod">The privacy-policy grace period before permanent purge.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>The timestamps, or <see langword="null"/> if the player does not exist or is already deleted.</returns>
    public async Task<DeleteAccountResult?> ExecuteAsync(Guid playerId, TimeSpan gracePeriod, CancellationToken cancellationToken)
    {
        if (gracePeriod <= TimeSpan.Zero)
        {
            throw new ArgumentException("Grace period must be positive.", nameof(gracePeriod));
        }

        Player? player = await _players.FindByIdAsync(playerId, cancellationToken);
        if (player is null || player.DeletedAt is not null)
        {
            return null;
        }

        DateTimeOffset now = DateTimeOffset.FromUnixTimeSeconds(_timeProvider.GetUtcNow().ToUnixTimeSeconds());
        DateTimeOffset requestedAt = player.DeletionRequestedAt ?? now;

        await using IUnitOfWorkTransaction transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);
        if (player.DeletionRequestedAt is null)
        {
            await _players.RequestDeletionAsync(playerId, requestedAt, cancellationToken);
        }

        await _refreshTokens.RevokeAllForPlayerAsync(playerId, now, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new DeleteAccountResult(requestedAt, requestedAt.Add(gracePeriod));
    }
}

/// <summary>Purges accounts whose deletion grace period has elapsed while keeping <c>ledger_entries</c> auditable (M1-12 Part B).</summary>
/// <param name="players">The stored players.</param>
/// <param name="timeProvider">The server clock.</param>
public sealed class PurgeDeletedAccounts(IPlayerRepository players, TimeProvider timeProvider)
{
    /// <summary>The stored players.</summary>
    private readonly IPlayerRepository _players = players ?? throw new ArgumentNullException(nameof(players));
    /// <summary>The server clock.</summary>
    private readonly TimeProvider _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));

    /// <summary>Purges all accounts whose <c>deletion_requested_at</c> is at or before <c>now - gracePeriod</c>.</summary>
    /// <param name="gracePeriod">The configured deletion grace period.</param>
    /// <param name="cancellationToken">Cancels the purge.</param>
    /// <returns>The number of purged accounts.</returns>
    public Task<int> ExecuteAsync(TimeSpan gracePeriod, CancellationToken cancellationToken)
    {
        if (gracePeriod <= TimeSpan.Zero)
        {
            throw new ArgumentException("Grace period must be positive.", nameof(gracePeriod));
        }

        DateTimeOffset now = DateTimeOffset.FromUnixTimeSeconds(_timeProvider.GetUtcNow().ToUnixTimeSeconds());
        DateTimeOffset cutoff = now.Subtract(gracePeriod);
        return _players.PurgeExpiredDeletionsAsync(cutoff, now, cancellationToken);
    }
}
