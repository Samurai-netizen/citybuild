using System.Globalization;
using CityBuilder.Api.Auth;
using CityBuilder.Api.Contracts;
using CityBuilder.Api.Errors;
using CityBuilder.Api.Http;
using CityBuilder.Application.Players;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;

namespace CityBuilder.Api.Endpoints;

/// <summary>The authentication endpoints under <c>/api/v1/auth</c> (core-instructions/05-api-contract.md).</summary>
public static class AuthEndpoints
{
    /// <summary>
    /// Maps <c>POST /auth/dev-login</c> on the <c>/api/v1</c> group, open to requests without a token. The caller maps it only in Development
    /// with <c>Auth:DevLoginEnabled</c> on; anywhere else the path answers 404.
    /// </summary>
    /// <param name="api">The <c>/api/v1</c> route group.</param>
    /// <returns>The endpoint's builder.</returns>
    public static RouteHandlerBuilder MapDevLogin(this RouteGroupBuilder api) =>
        api.MapPost("/auth/dev-login", DevLoginAsync).AllowAnonymous().RequireRateLimit(RateLimitClass.DevLogin);

    /// <summary>
    /// Maps <c>POST /auth/guest</c>, <c>POST /auth/refresh</c>, and <c>POST /auth/recover</c> on the <c>/api/v1</c> group in every
    /// environment, open to requests without a bearer token and rate-limited (M1-12).
    /// </summary>
    /// <param name="api">The <c>/api/v1</c> route group.</param>
    public static void MapGuestAuth(this RouteGroupBuilder api)
    {
        api.MapPost("/auth/guest", GuestAuthAsync).AllowAnonymous().RequireRateLimit(RateLimitClass.GuestAuth);
        api.MapPost("/auth/refresh", RefreshAsync).AllowAnonymous().RequireRateLimit(RateLimitClass.Refresh);
        api.MapPost("/auth/recover", RecoverAsync).AllowAnonymous().RequireRateLimit(RateLimitClass.Recover);
    }

    /// <summary>
    /// Maps the authenticated account endpoints on <c>/api/v1</c>: <c>POST /account/recovery-code</c> and <c>POST /account/delete</c>
    /// (M1-12 Part B).
    /// </summary>
    /// <param name="api">The <c>/api/v1</c> route group.</param>
    public static void MapAccountEndpoints(this RouteGroupBuilder api)
    {
        api.MapPost("/account/recovery-code", IssueRecoveryCodeAsync).RequireRateLimit(RateLimitClass.Account);
        api.MapPost("/account/delete", DeleteAccountAsync).RequireRateLimit(RateLimitClass.Account);
    }

    /// <summary>
    /// Logs the display name in (<see cref="DevLogin"/>: on the first login the player and the starter city are created) and answers with
    /// an access token for the player. A missing body or a name that isn't allowed is <c>INVALID_ARGUMENT</c> (400). Both are logged
    /// (<see cref="AuthLog"/>) with the player or the code, never the name or the token.
    /// </summary>
    /// <param name="request">The body, or <see langword="null"/> when there is none.</param>
    /// <param name="devLogin">The use case.</param>
    /// <param name="tokens">Issues the token.</param>
    /// <param name="loggers">Gives the logger of this class, where the login is logged.</param>
    /// <param name="cancellationToken">The request's cancellation.</param>
    /// <returns>200 with the token, or 400 with ProblemDetails.</returns>
    private static async Task<Results<Ok<DevLoginResponse>, ProblemHttpResult>> DevLoginAsync(
        DevLoginRequest? request, DevLogin devLogin, AccessTokens tokens, ILoggerFactory loggers, CancellationToken cancellationToken)
    {
        ILogger logger = loggers.CreateLogger(typeof(AuthEndpoints).FullName!);
        if (request is null || !DevLogin.IsValidDisplayName(request.DisplayName))
        {
            AuthLog.DevLoginRefused(logger, ErrorCatalogue.InvalidArgument.Code);
            return ApiProblem.Of(ErrorCatalogue.InvalidArgument.WithDetail(
                $"displayName must be 1 to {DevLogin.MaxDisplayNameLength} ASCII letters, digits, '_', '-' or '.'."));
        }

        DevLoginResult result = await devLogin.ExecuteAsync(request.DisplayName, cancellationToken);
        AccessToken token = tokens.Issue(result.PlayerId);
        AuthLog.DevLoginSucceeded(logger, result.PlayerId, result.IsNewPlayer);
        return TypedResults.Ok(new DevLoginResponse(token.Token, token.ExpiresAt));
    }

    /// <summary>
    /// Registers or signs in a guest player bound to <c>installSecret</c> and issues an access token plus a sliding refresh token.
    /// </summary>
    /// <param name="request">The body, or <see langword="null"/> when there is none.</param>
    /// <param name="httpContext">The HTTP context, used for <c>Retry-After</c> on per-device rate limits.</param>
    /// <param name="guestAuth">The guest authentication use case.</param>
    /// <param name="tokens">Issues the signed JWT access token.</param>
    /// <param name="authOptions">Provides <see cref="AuthOptions.RefreshTokenLifetimeDays"/>.</param>
    /// <param name="deviceLimiter">Enforces the per-device rate limit.</param>
    /// <param name="loggers">Provides loggers for auth and rate-limit events.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>200 with access and refresh tokens, 400 on invalid input, or 429 when rate-limited.</returns>
    private static async Task<Results<Ok<GuestAuthResponse>, ProblemHttpResult>> GuestAuthAsync(
        GuestAuthRequest? request,
        HttpContext httpContext,
        GuestAuth guestAuth,
        AccessTokens tokens,
        IOptions<AuthOptions> authOptions,
        DeviceRateLimiter deviceLimiter,
        ILoggerFactory loggers,
        CancellationToken cancellationToken)
    {
        ILogger logger = loggers.CreateLogger(typeof(AuthEndpoints).FullName!);
        if (request is null || !GuestAuth.IsValidInstallSecret(request.InstallSecret))
        {
            AuthLog.GuestAuthRefused(logger, ErrorCatalogue.InvalidArgument.Code);
            return ApiProblem.Of(ErrorCatalogue.InvalidArgument.WithDetail(
                $"installSecret must be {GuestAuth.MinInstallSecretLength} to {GuestAuth.MaxInstallSecretLength} URL-safe ASCII characters."));
        }

        if (!deviceLimiter.TryAcquireGuest(request.InstallSecret, out int retryAfterSeconds))
        {
            return DeviceRateLimited(httpContext, loggers, RateLimitClass.GuestAuth, retryAfterSeconds);
        }

        TimeSpan refreshLifetime = TimeSpan.FromDays(authOptions.Value.RefreshTokenLifetimeDays);
        GuestAuthResult? result = await guestAuth.ExecuteAsync(request.InstallSecret, refreshLifetime, cancellationToken);
        if (result is null)
        {
            AuthLog.GuestAuthRefused(logger, ErrorCatalogue.AuthenticationRequired.Code);
            httpContext.Response.Headers.WWWAuthenticate = "Bearer";
            return ApiProblem.Of(ErrorCatalogue.AuthenticationRequired);
        }

        AccessToken access = tokens.Issue(result.PlayerId);
        AuthLog.GuestAuthSucceeded(logger, result.PlayerId, result.IsNewPlayer);
        return TypedResults.Ok(new GuestAuthResponse(access.Token, access.ExpiresAt, result.RefreshToken, result.RefreshExpiresAt));
    }

    /// <summary>
    /// Rotates a refresh token and issues a fresh access token. Unknown, expired, or reused tokens return the same 401
    /// <c>AUTHENTICATION_REQUIRED</c> Problem Details without revealing the reason; reuse revokes the entire rotation family.
    /// </summary>
    /// <param name="request">The body, or <see langword="null"/> when there is none.</param>
    /// <param name="httpContext">The HTTP context, used for <c>Retry-After</c> on per-device rate limits.</param>
    /// <param name="refreshSession">The refresh rotation use case.</param>
    /// <param name="tokens">Issues the signed JWT access token.</param>
    /// <param name="authOptions">Provides <see cref="AuthOptions.RefreshTokenLifetimeDays"/>.</param>
    /// <param name="deviceLimiter">Enforces the per-device rate limit.</param>
    /// <param name="loggers">Provides loggers for auth and rate-limit events.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>200 with rotated tokens, 400 on malformed body, 401 on invalid/expired/reused token, or 429 when rate-limited.</returns>
    private static async Task<Results<Ok<GuestAuthResponse>, ProblemHttpResult>> RefreshAsync(
        RefreshTokenRequest? request,
        HttpContext httpContext,
        RefreshSession refreshSession,
        AccessTokens tokens,
        IOptions<AuthOptions> authOptions,
        DeviceRateLimiter deviceLimiter,
        ILoggerFactory loggers,
        CancellationToken cancellationToken)
    {
        ILogger logger = loggers.CreateLogger(typeof(AuthEndpoints).FullName!);
        if (request is null || !RefreshSession.IsValidRefreshToken(request.RefreshToken))
        {
            AuthLog.RefreshRefused(logger, ErrorCatalogue.InvalidArgument.Code);
            return ApiProblem.Of(ErrorCatalogue.InvalidArgument.WithDetail(
                $"refreshToken must be {RefreshSession.MinRefreshTokenLength} to {RefreshSession.MaxRefreshTokenLength} URL-safe ASCII characters."));
        }

        if (!deviceLimiter.TryAcquireRefresh(request.RefreshToken, out int retryAfterSeconds))
        {
            return DeviceRateLimited(httpContext, loggers, RateLimitClass.Refresh, retryAfterSeconds);
        }

        TimeSpan refreshLifetime = TimeSpan.FromDays(authOptions.Value.RefreshTokenLifetimeDays);
        RefreshSessionResult result = await refreshSession.ExecuteAsync(request.RefreshToken, refreshLifetime, cancellationToken);
        if (!result.IsSuccess)
        {
            if (result.FailureReason == RefreshFailureReason.Reused && result.PlayerId is { } playerId && result.FamilyId is { } familyId)
            {
                AuthLog.RefreshTokenReuseDetected(logger, playerId, familyId);
            }
            else
            {
                AuthLog.RefreshRefused(logger, result.FailureReason?.ToString() ?? "Unknown");
            }

            httpContext.Response.Headers.WWWAuthenticate = "Bearer";
            return ApiProblem.Of(ErrorCatalogue.AuthenticationRequired);
        }

        AccessToken access = tokens.Issue(result.PlayerId!.Value);
        AuthLog.RefreshSucceeded(logger, result.PlayerId.Value);
        return TypedResults.Ok(new GuestAuthResponse(access.Token, access.ExpiresAt, result.RefreshToken!, result.RefreshExpiresAt!.Value));
    }

    /// <summary>
    /// Transfers a player's town to <c>newInstallSecret</c> using a single-use recovery code, revoking all prior sessions. Wrong or
    /// reused codes answer 401 <c>AUTHENTICATION_REQUIRED</c> and are rate-limited per remote address.
    /// </summary>
    /// <param name="request">The body, or <see langword="null"/>.</param>
    /// <param name="httpContext">The HTTP context.</param>
    /// <param name="recoverAccount">The recovery use case.</param>
    /// <param name="tokens">Issues the signed JWT access token.</param>
    /// <param name="authOptions">Provides <see cref="AuthOptions.RefreshTokenLifetimeDays"/>.</param>
    /// <param name="loggers">Provides loggers.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>200 with fresh tokens, 400 on invalid shape, or 401 on wrong/reused code.</returns>
    private static async Task<Results<Ok<GuestAuthResponse>, ProblemHttpResult>> RecoverAsync(
        RecoverAccountRequest? request,
        HttpContext httpContext,
        RecoverAccount recoverAccount,
        AccessTokens tokens,
        IOptions<AuthOptions> authOptions,
        ILoggerFactory loggers,
        CancellationToken cancellationToken)
    {
        ILogger logger = loggers.CreateLogger(typeof(AuthEndpoints).FullName!);
        if (request is null
            || string.IsNullOrWhiteSpace(request.RecoveryCode)
            || !GuestAuth.IsValidInstallSecret(request.NewInstallSecret))
        {
            AuthLog.AccountRecoveryRefused(logger, ErrorCatalogue.InvalidArgument.Code);
            return ApiProblem.Of(ErrorCatalogue.InvalidArgument.WithDetail(
                "recoveryCode and a valid newInstallSecret are required."));
        }

        TimeSpan refreshLifetime = TimeSpan.FromDays(authOptions.Value.RefreshTokenLifetimeDays);
        RecoverAccountResult result = await recoverAccount.ExecuteAsync(
            request.RecoveryCode, request.NewInstallSecret, refreshLifetime, cancellationToken);
        if (!result.IsSuccess)
        {
            AuthLog.AccountRecoveryRefused(logger, result.FailureReason?.ToString() ?? "Unknown");
            httpContext.Response.Headers.WWWAuthenticate = "Bearer";
            return ApiProblem.Of(ErrorCatalogue.AuthenticationRequired);
        }

        AccessToken access = tokens.Issue(result.PlayerId!.Value);
        AuthLog.AccountRecovered(logger, result.PlayerId.Value);
        return TypedResults.Ok(new GuestAuthResponse(access.Token, access.ExpiresAt, result.RefreshToken!, result.RefreshExpiresAt!.Value));
    }

    /// <summary>Generates a single-use recovery code for the authenticated player (shown once, stored hashed).</summary>
    /// <param name="currentPlayer">The authenticated player from the JWT.</param>
    /// <param name="httpContext">The HTTP context.</param>
    /// <param name="issueRecoveryCode">The recovery-code use case.</param>
    /// <param name="loggers">Provides loggers.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>200 with the recovery code, or 401 if the player is missing or pending deletion.</returns>
    private static async Task<Results<Ok<RecoveryCodeResponse>, ProblemHttpResult>> IssueRecoveryCodeAsync(
        ICurrentPlayer currentPlayer,
        HttpContext httpContext,
        IssueRecoveryCode issueRecoveryCode,
        ILoggerFactory loggers,
        CancellationToken cancellationToken)
    {
        ILogger logger = loggers.CreateLogger(typeof(AuthEndpoints).FullName!);
        string? code = await issueRecoveryCode.ExecuteAsync(currentPlayer.PlayerId, cancellationToken);
        if (code is null)
        {
            httpContext.Response.Headers.WWWAuthenticate = "Bearer";
            return ApiProblem.Of(ErrorCatalogue.AuthenticationRequired);
        }

        AuthLog.RecoveryCodeIssued(logger, currentPlayer.PlayerId);
        return TypedResults.Ok(new RecoveryCodeResponse(code));
    }

    /// <summary>Marks the authenticated player's account for deletion with a grace period and immediately revokes all refresh tokens.</summary>
    /// <param name="request">The confirmation body.</param>
    /// <param name="currentPlayer">The authenticated player from the JWT.</param>
    /// <param name="httpContext">The HTTP context.</param>
    /// <param name="deleteAccount">The deletion use case.</param>
    /// <param name="accountOptions">Provides <see cref="AccountOptions.DeletionGraceDays"/>.</param>
    /// <param name="loggers">Provides loggers.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>200 with deletion timestamps, 400 when <c>confirm</c> is not <see langword="true"/>, or 401 if missing/deleted.</returns>
    private static async Task<Results<Ok<DeleteAccountResponse>, ProblemHttpResult>> DeleteAccountAsync(
        DeleteAccountRequest? request,
        ICurrentPlayer currentPlayer,
        HttpContext httpContext,
        DeleteAccount deleteAccount,
        IOptions<AccountOptions> accountOptions,
        ILoggerFactory loggers,
        CancellationToken cancellationToken)
    {
        if (request?.Confirm != true)
        {
            return ApiProblem.Of(ErrorCatalogue.InvalidArgument.WithDetail("confirm must be true to delete the account."));
        }

        TimeSpan grace = TimeSpan.FromDays(accountOptions.Value.DeletionGraceDays);
        DeleteAccountResult? result = await deleteAccount.ExecuteAsync(currentPlayer.PlayerId, grace, cancellationToken);
        if (result is null)
        {
            httpContext.Response.Headers.WWWAuthenticate = "Bearer";
            return ApiProblem.Of(ErrorCatalogue.AuthenticationRequired);
        }

        ILogger logger = loggers.CreateLogger(typeof(AuthEndpoints).FullName!);
        AuthLog.AccountDeletionRequested(logger, currentPlayer.PlayerId, result.PurgeAfterUtc);
        return TypedResults.Ok(new DeleteAccountResponse(result.RequestedAtUtc, result.PurgeAfterUtc));
    }

    /// <summary>Writes the <c>Retry-After</c> header, logs the rate-limit event without any secret or address, and returns 429.</summary>
    /// <param name="httpContext">The HTTP context.</param>
    /// <param name="loggers">The logger factory.</param>
    /// <param name="limitClass">The endpoint's rate-limit class.</param>
    /// <param name="retryAfterSeconds">Whole seconds until the window resets.</param>
    /// <returns>The 429 <c>RATE_LIMITED</c> Problem Details result.</returns>
    private static ProblemHttpResult DeviceRateLimited(
        HttpContext httpContext, ILoggerFactory loggers, RateLimitClass limitClass, int retryAfterSeconds)
    {
        ErrorLog.RateLimited(
            loggers.CreateLogger(typeof(RateLimits).FullName!),
            limitClass.ToString(),
            httpContext.Request.Method,
            httpContext.Request.Path.Value ?? string.Empty,
            playerId: null,
            retryAfterSeconds);
        httpContext.Response.Headers.RetryAfter = retryAfterSeconds.ToString(CultureInfo.InvariantCulture);
        return ApiProblem.Of(ErrorCatalogue.RateLimited);
    }
}
