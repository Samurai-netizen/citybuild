using CityBuilder.Application.Persistence;

namespace CityBuilder.Application.Players;

/// <summary>
/// Issues a single-use recovery code for an authenticated player (<c>POST /api/v1/account/recovery-code</c>; M1-12 Part B).
/// The raw code is returned once and stored only as a lookup digest + salted SHA-256 hash; calling again replaces any previous code.
/// </summary>
public sealed class IssueRecoveryCode(IPlayerRepository players, IUnitOfWork unitOfWork)
{
    /// <summary>Generates and stores a new recovery code for <paramref name="playerId"/>.</summary>
    /// <param name="playerId">The authenticated player's id.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>The formatted recovery code, or <see langword="null"/> when the player is missing or pending deletion.</returns>
    public Task<string?> ExecuteAsync(Guid playerId, CancellationToken cancellationToken)
    {
        _ = (players, unitOfWork, playerId, cancellationToken);
        throw new NotImplementedException();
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
public sealed class RecoverAccount(
    IPlayerRepository players,
    IRefreshTokenRepository refreshTokens,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    /// <summary>Verifies <paramref name="recoveryCode"/>, binds <paramref name="newInstallSecret"/>, revokes old sessions, and issues a new refresh token.</summary>
    /// <param name="recoveryCode">The recovery code entered by the player.</param>
    /// <param name="newInstallSecret">The new install's secret.</param>
    /// <param name="refreshLifetime">The refresh token lifetime.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>The recovery result.</returns>
    public Task<RecoverAccountResult> ExecuteAsync(
        string recoveryCode, string newInstallSecret, TimeSpan refreshLifetime, CancellationToken cancellationToken)
    {
        _ = (players, refreshTokens, unitOfWork, timeProvider, recoveryCode, newInstallSecret, refreshLifetime, cancellationToken);
        throw new NotImplementedException();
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
public sealed class DeleteAccount(
    IPlayerRepository players,
    IRefreshTokenRepository refreshTokens,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    /// <summary>Marks <paramref name="playerId"/> for deletion and revokes all of their sessions.</summary>
    /// <param name="playerId">The authenticated player's id.</param>
    /// <param name="gracePeriod">The privacy-policy grace period before permanent purge.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>The timestamps, or <see langword="null"/> if the player does not exist or is already deleted.</returns>
    public Task<DeleteAccountResult?> ExecuteAsync(Guid playerId, TimeSpan gracePeriod, CancellationToken cancellationToken)
    {
        _ = (players, refreshTokens, unitOfWork, timeProvider, playerId, gracePeriod, cancellationToken);
        throw new NotImplementedException();
    }
}

/// <summary>Purges accounts whose deletion grace period has elapsed while keeping <c>ledger_entries</c> auditable (M1-12 Part B).</summary>
public sealed class PurgeDeletedAccounts(IPlayerRepository players, TimeProvider timeProvider)
{
    /// <summary>Purges all accounts whose <c>deletion_requested_at</c> is at or before <c>now - gracePeriod</c>.</summary>
    /// <param name="gracePeriod">The configured deletion grace period.</param>
    /// <param name="cancellationToken">Cancels the purge.</param>
    /// <returns>The number of purged accounts.</returns>
    public Task<int> ExecuteAsync(TimeSpan gracePeriod, CancellationToken cancellationToken)
    {
        _ = (players, timeProvider, gracePeriod, cancellationToken);
        throw new NotImplementedException();
    }
}
