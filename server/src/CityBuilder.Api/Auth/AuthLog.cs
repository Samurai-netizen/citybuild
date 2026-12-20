namespace CityBuilder.Api.Auth;

/// <summary>
/// The log messages about authentication (source-generated, decision 029 in core-instructions/12-decisions.md; ids 4000–4999). They name the
/// player and the kind of a refusal, never a token, a signing key or a display name (core-instructions/07-security-model.md, logging policy).
/// </summary>
internal static partial class AuthLog
{
    /// <summary>Logs a dev login that issued a token (event id 4000). The source generator writes the method's body.</summary>
    /// <param name="logger">The logger of the endpoint.</param>
    /// <param name="playerId">The logged-in player.</param>
    /// <param name="isNewPlayer">Whether this login created the player and their starter city.</param>
    [LoggerMessage(EventId = 4000, Level = LogLevel.Information, Message = "Dev login of player {PlayerId} (new player: {IsNewPlayer})")]
    public static partial void DevLoginSucceeded(ILogger logger, Guid playerId, bool isNewPlayer);

    /// <summary>
    /// Logs a dev login refused for its body: no body, or a display name that isn't allowed (event id 4001). The name itself is not logged.
    /// The source generator writes the method's body.
    /// </summary>
    /// <param name="logger">The logger of the endpoint.</param>
    /// <param name="code">The error code of the answer.</param>
    [LoggerMessage(EventId = 4001, Level = LogLevel.Information, Message = "Dev login refused with {Code}")]
    public static partial void DevLoginRefused(ILogger logger, string code);

    /// <summary>
    /// Logs a request whose access token the bearer handler accepted (event id 4002; Debug, because every game request has one). The source
    /// generator writes the method's body.
    /// </summary>
    /// <param name="logger">The logger of the bearer events.</param>
    /// <param name="playerId">The token's player.</param>
    [LoggerMessage(EventId = 4002, Level = LogLevel.Debug, Message = "Access token accepted for player {PlayerId}")]
    public static partial void TokenAccepted(ILogger logger, Guid playerId);

    /// <summary>
    /// Logs a request refused with 401 because it had no working token (event id 4003). The reason is <c>NoToken</c> or the type name of the
    /// token's validation failure (such as <c>SecurityTokenInvalidLifetimeException</c> for an expired one); the answer never says it
    /// (<c>05</c>), and neither the token nor the failure's message is logged. The source generator writes the method's body.
    /// </summary>
    /// <param name="logger">The logger of the bearer events.</param>
    /// <param name="method">The request's HTTP method.</param>
    /// <param name="path">The request's path; no query string.</param>
    /// <param name="reason">Why no player was authenticated.</param>
    [LoggerMessage(EventId = 4003, Level = LogLevel.Warning, Message = "Request {Method} {Path} refused without a working access token: {Reason}")]
    public static partial void TokenRefused(ILogger logger, string method, string path, string reason);

    /// <summary>Logs a guest registration or login that issued tokens (event id 4004). Never logs the install secret or tokens.</summary>
    /// <param name="logger">The logger of the endpoint.</param>
    /// <param name="playerId">The authenticated player.</param>
    /// <param name="isNewPlayer">Whether this request created the player and starter city.</param>
    [LoggerMessage(EventId = 4004, Level = LogLevel.Information, Message = "Guest auth of player {PlayerId} (new player: {IsNewPlayer})")]
    public static partial void GuestAuthSucceeded(ILogger logger, Guid playerId, bool isNewPlayer);

    /// <summary>Logs a guest auth request refused for its body (event id 4005). Never logs the install secret.</summary>
    /// <param name="logger">The logger of the endpoint.</param>
    /// <param name="code">The error code of the answer.</param>
    [LoggerMessage(EventId = 4005, Level = LogLevel.Information, Message = "Guest auth refused with {Code}")]
    public static partial void GuestAuthRefused(ILogger logger, string code);

    /// <summary>Logs a successful refresh token rotation (event id 4006). Never logs tokens.</summary>
    /// <param name="logger">The logger of the endpoint.</param>
    /// <param name="playerId">The player whose session rotated.</param>
    [LoggerMessage(EventId = 4006, Level = LogLevel.Information, Message = "Refresh token rotated for player {PlayerId}")]
    public static partial void RefreshSucceeded(ILogger logger, Guid playerId);

    /// <summary>Logs a failed refresh attempt (event id 4007). Never logs the token.</summary>
    /// <param name="logger">The logger of the endpoint.</param>
    /// <param name="reason">Why the refresh was refused.</param>
    [LoggerMessage(EventId = 4007, Level = LogLevel.Warning, Message = "Refresh refused: {Reason}")]
    public static partial void RefreshRefused(ILogger logger, string reason);

    /// <summary>Logs stolen refresh token reuse that revoked an entire rotation family (event id 4008). Never logs tokens.</summary>
    /// <param name="logger">The logger of the endpoint.</param>
    /// <param name="playerId">The player whose family was revoked.</param>
    /// <param name="familyId">The revoked rotation family id.</param>
    [LoggerMessage(EventId = 4008, Level = LogLevel.Warning, Message = "Refresh token reuse detected for player {PlayerId}; revoked family {FamilyId}")]
    public static partial void RefreshTokenReuseDetected(ILogger logger, Guid playerId, Guid familyId);

    /// <summary>Logs recovery code issuance for a player (event id 4009). Never logs the code.</summary>
    /// <param name="logger">The logger of the endpoint.</param>
    /// <param name="playerId">The player whose recovery code was issued.</param>
    [LoggerMessage(EventId = 4009, Level = LogLevel.Information, Message = "Recovery code issued for player {PlayerId}")]
    public static partial void RecoveryCodeIssued(ILogger logger, Guid playerId);

    /// <summary>Logs successful town recovery to a new install (event id 4010). Never logs codes or secrets.</summary>
    /// <param name="logger">The logger of the endpoint.</param>
    /// <param name="playerId">The recovered player.</param>
    [LoggerMessage(EventId = 4010, Level = LogLevel.Information, Message = "Account recovered for player {PlayerId}; prior sessions revoked")]
    public static partial void AccountRecovered(ILogger logger, Guid playerId);

    /// <summary>Logs a failed recovery attempt (event id 4011). Never logs the code or address.</summary>
    /// <param name="logger">The logger of the endpoint.</param>
    /// <param name="reason">Why recovery failed.</param>
    [LoggerMessage(EventId = 4011, Level = LogLevel.Warning, Message = "Account recovery refused: {Reason}")]
    public static partial void AccountRecoveryRefused(ILogger logger, string reason);

    /// <summary>Logs an account deletion request (event id 4012).</summary>
    /// <param name="logger">The logger of the endpoint.</param>
    /// <param name="playerId">The player who requested deletion.</param>
    /// <param name="purgeAfterUtc">When the grace period ends (UTC).</param>
    [LoggerMessage(EventId = 4012, Level = LogLevel.Information, Message = "Account deletion requested for player {PlayerId}; purge after {PurgeAfterUtc}")]
    public static partial void AccountDeletionRequested(ILogger logger, Guid playerId, DateTimeOffset purgeAfterUtc);
}
