#nullable enable

using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using CityBuilder.Client.Core;

namespace CityBuilder.Client.Net
{
    /// <summary>
    /// The client's one way to talk to the server (<c>05</c>): one method per endpoint, each returning an <see cref="ApiResult{T}"/>.
    /// It sends the player's intent and reads the answer; it keeps no city, makes no request id and decides nothing about the game
    /// (<c>CommandSender</c> and <c>ClientCityStore</c> do, in later tasks). Views never call it directly (<c>.claude/rules/unity.md</c>).
    /// </summary>
    public sealed class ApiClient
    {
        /// <summary>The path prefix of version 1 of the API (<c>05</c> Versioning).</summary>
        private const string ApiPrefix = "/api/v1";

        /// <summary>The longest timeout accepted; a request that waits longer is a lost one, whatever the network.</summary>
        private const int MaxTimeoutSeconds = 300;

        /// <summary>The server's address without a trailing slash.</summary>
        private readonly string _baseUrl;

        /// <summary>Seconds one request may take.</summary>
        private readonly int _timeoutSeconds;

        /// <summary>The wire.</summary>
        private readonly IApiTransport _transport;

        /// <summary>Writes request bodies and reads answers.</summary>
        private readonly ApiJson _json = new ApiJson();

        /// <summary>Turns answers into results.</summary>
        private readonly ApiResponseParser _parser;

        /// <summary>Where the request lines go (M0-57).</summary>
        private readonly ClientLogger _log;

        /// <summary>The build version every request sends in <c>X-Client-Version</c> (M0-58); null when the build has none to send.</summary>
        private readonly string? _clientVersion;

        /// <summary>The bearer token of the logged-in player; kept in memory only.</summary>
        private string? _accessToken;

        /// <summary>Creates a client.</summary>
        /// <param name="baseUrl">The server's address without a path, for example <c>http://localhost:8080</c> (<see cref="ApiClientSettings"/>).</param>
        /// <param name="timeoutSeconds">Seconds one request may take, from 1 to 300.</param>
        /// <param name="transport">The wire; <see cref="UnityWebRequestTransport"/> in the game.</param>
        /// <param name="logger">Where the request lines go; null means <see cref="ClientLog.Default"/>. A test passes a recording one.</param>
        /// <param name="clientVersion">The build version to send in <c>X-Client-Version</c>; null means <see cref="AppInfo.Version"/>, and a blank one sends no header. A test passes a fixed one.</param>
        /// <param name="allowInsecureHttp">
        /// Whether an <c>http://</c> address is accepted (<c>07</c>: HTTP only in development builds, M0-60). <c>GameRoot</c> passes
        /// <c>Debug.isDebugBuild</c>, so the Editor and development players may talk to a local server and a release build sends its
        /// bearer token over https only. Off by default: a caller that wants plain HTTP says so.
        /// </param>
        /// <exception cref="ArgumentException"><paramref name="baseUrl"/> is not an absolute https address (or http, when allowed), or the timeout is out of range: a wrong asset, found at start.</exception>
        public ApiClient(
            string baseUrl,
            int timeoutSeconds,
            IApiTransport transport,
            ClientLogger? logger = null,
            string? clientVersion = null,
            bool allowInsecureHttp = false)
        {
            bool isUrl = Uri.TryCreate(baseUrl, UriKind.Absolute, out Uri? uri);
            if (!isUrl || uri == null || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                throw new ArgumentException("The base URL must be an absolute http or https address.", nameof(baseUrl));
            }

            if (uri.Scheme == Uri.UriSchemeHttp && !allowInsecureHttp)
            {
                throw new ArgumentException("The base URL must be an https address: plain http is allowed in development builds only.", nameof(baseUrl));
            }

            if (timeoutSeconds < 1 || timeoutSeconds > MaxTimeoutSeconds)
            {
                throw new ArgumentException("The timeout must be from 1 to " + MaxTimeoutSeconds + " seconds.", nameof(timeoutSeconds));
            }

            _baseUrl = baseUrl.TrimEnd('/');
            _timeoutSeconds = timeoutSeconds;
            _transport = transport;
            _log = logger ?? ClientLog.Default;
            string version = (clientVersion ?? AppInfo.Version ?? string.Empty).Trim();
            _clientVersion = version.Length == 0 ? null : version;
            _parser = new ApiResponseParser(_json);
        }

        /// <summary>Sets the token every later request except the login sends, or clears it with null.</summary>
        public void SetAccessToken(string? accessToken)
        {
            _accessToken = accessToken;
        }

        /// <summary><c>POST /auth/dev-login</c>: logs in as a development player (Development servers only) and creates it on first use.</summary>
        public Task<ApiResult<DevLoginResponseDto>> DevLoginAsync(string displayName, CancellationToken cancellationToken)
        {
            return SendAsync<DevLoginResponseDto>("POST", "/auth/dev-login", new DevLoginRequestDto(displayName), false, cancellationToken);
        }

        /// <summary><c>POST /auth/guest</c>: registers or signs in a guest account bound to <paramref name="installSecret"/> (M1-12).</summary>
        public Task<ApiResult<GuestAuthResponseDto>> GuestAuthAsync(string installSecret, CancellationToken cancellationToken)
        {
            return SendAsync<GuestAuthResponseDto>("POST", "/auth/guest", new GuestAuthRequestDto(installSecret), false, cancellationToken);
        }

        /// <summary><c>POST /auth/refresh</c>: rotates a refresh token and returns a fresh access token (M1-12).</summary>
        public Task<ApiResult<GuestAuthResponseDto>> RefreshAsync(string refreshToken, CancellationToken cancellationToken)
        {
            return SendAsync<GuestAuthResponseDto>("POST", "/auth/refresh", new RefreshTokenRequestDto(refreshToken), false, cancellationToken);
        }

        /// <summary><c>POST /auth/recover</c>: transfers a town to <paramref name="newInstallSecret"/> using a recovery code (M1-12).</summary>
        public Task<ApiResult<GuestAuthResponseDto>> RecoverAccountAsync(
            string recoveryCode, string newInstallSecret, CancellationToken cancellationToken)
        {
            return SendAsync<GuestAuthResponseDto>(
                "POST", "/auth/recover", new RecoverAccountRequestDto(recoveryCode, newInstallSecret), false, cancellationToken);
        }

        /// <summary><c>POST /account/recovery-code</c>: issues a single-use recovery code for the signed-in player (M1-12).</summary>
        public Task<ApiResult<RecoveryCodeResponseDto>> IssueRecoveryCodeAsync(CancellationToken cancellationToken)
        {
            return SendAsync<RecoveryCodeResponseDto>("POST", "/account/recovery-code", null, true, cancellationToken);
        }

        /// <summary><c>POST /account/delete</c>: requests deletion of the signed-in account with a grace period (M1-12).</summary>
        public Task<ApiResult<DeleteAccountResponseDto>> DeleteAccountAsync(bool confirm, CancellationToken cancellationToken)
        {
            return SendAsync<DeleteAccountResponseDto>("POST", "/account/delete", new DeleteAccountRequestDto(confirm), true, cancellationToken);
        }

        /// <summary><c>GET /content</c>: the game content, the same for every player.</summary>
        public Task<ApiResult<ContentResponseDto>> GetContentAsync(CancellationToken cancellationToken)
        {
            return SendAsync<ContentResponseDto>("GET", "/content", null, true, cancellationToken);
        }

        /// <summary><c>GET /city</c>: the player's city settled to now. Safe to repeat; it is not free of effects on the server (<c>05</c>).</summary>
        public Task<ApiResult<CitySnapshotDto>> GetCityAsync(CancellationToken cancellationToken)
        {
            return SendAsync<CitySnapshotDto>("GET", "/city", null, true, cancellationToken);
        }

        /// <summary><c>POST /commands/place-building</c>.</summary>
        public Task<ApiResult<CitySnapshotDto>> PlaceBuildingAsync(PlaceBuildingRequestDto request, CancellationToken cancellationToken)
        {
            return SendAsync<CitySnapshotDto>("POST", "/commands/place-building", request, true, cancellationToken);
        }

        /// <summary><c>POST /commands/upgrade-building</c>.</summary>
        public Task<ApiResult<CitySnapshotDto>> UpgradeBuildingAsync(UpgradeBuildingRequestDto request, CancellationToken cancellationToken)
        {
            return SendAsync<CitySnapshotDto>("POST", "/commands/upgrade-building", request, true, cancellationToken);
        }

        /// <summary>Sends the local stock contribution command for the selected building.</summary>
        public Task<ApiResult<CitySnapshotDto>> SupplyUpgradeFromLocalStockAsync(UpgradeBuildingRequestDto request, CancellationToken cancellationToken)
        {
            return SendAsync<CitySnapshotDto>("POST", "/commands/supply-upgrade-from-local-stock", request, true, cancellationToken);
        }

        /// <summary><c>POST /commands/assign-workers</c>.</summary>
        public Task<ApiResult<CitySnapshotDto>> AssignWorkersAsync(AssignWorkersRequestDto request, CancellationToken cancellationToken)
        {
            return SendAsync<CitySnapshotDto>("POST", "/commands/assign-workers", request, true, cancellationToken);
        }

        /// <summary><c>POST /commands/start-research</c>.</summary>
        public Task<ApiResult<CitySnapshotDto>> StartResearchAsync(StartResearchRequestDto request, CancellationToken cancellationToken)
        {
            return SendAsync<CitySnapshotDto>("POST", "/commands/start-research", request, true, cancellationToken);
        }

        /// <summary><c>POST /commands/start-trip</c> (CR-0008).</summary>
        public Task<ApiResult<CitySnapshotDto>> StartTripAsync(StartTripRequestDto request, CancellationToken cancellationToken)
        {
            return SendAsync<CitySnapshotDto>("POST", "/commands/start-trip", request, true, cancellationToken);
        }

        /// <summary>Save the ordered survey queue on the server.</summary>
        public Task<ApiResult<CitySnapshotDto>> SetSurveyAsync(SetSurveyRequestDto request, CancellationToken cancellationToken)
        {
            return SendAsync<CitySnapshotDto>("POST", "/commands/set-survey", request, true, cancellationToken);
        }

        /// <summary><c>POST /commands/place-roads</c> (CR-0008).</summary>
        public Task<ApiResult<CitySnapshotDto>> PlaceRoadsAsync(RoadTilesRequestDto request, CancellationToken cancellationToken)
        {
            return SendAsync<CitySnapshotDto>("POST", "/commands/place-roads", request, true, cancellationToken);
        }

        /// <summary><c>POST /commands/upgrade-roads</c> (CR-0008).</summary>
        public Task<ApiResult<CitySnapshotDto>> UpgradeRoadsAsync(RoadTilesRequestDto request, CancellationToken cancellationToken)
        {
            return SendAsync<CitySnapshotDto>("POST", "/commands/upgrade-roads", request, true, cancellationToken);
        }

        /// <summary><c>POST /commands/remove-roads</c> (CR-0008).</summary>
        public Task<ApiResult<CitySnapshotDto>> RemoveRoadsAsync(RoadTilesRequestDto request, CancellationToken cancellationToken)
        {
            return SendAsync<CitySnapshotDto>("POST", "/commands/remove-roads", request, true, cancellationToken);
        }

        /// <summary><c>POST /commands/set-route</c> (CR-0008).</summary>
        public Task<ApiResult<CitySnapshotDto>> SetRouteAsync(SetRouteRequestDto request, CancellationToken cancellationToken)
        {
            return SendAsync<CitySnapshotDto>("POST", "/commands/set-route", request, true, cancellationToken);
        }

        /// <summary><c>POST /commands/cancel-delivery</c> (CR-0008 amendment 1).</summary>
        public Task<ApiResult<CitySnapshotDto>> CancelDeliveryAsync(CancelDeliveryRequestDto request, CancellationToken cancellationToken)
        {
            return SendAsync<CitySnapshotDto>("POST", "/commands/cancel-delivery", request, true, cancellationToken);
        }

        /// <summary>Sends the Trading Post's ordinary sale mode using <c>POST /commands/set-stockpile</c>.</summary>
        public Task<ApiResult<CitySnapshotDto>> SetStockpileAsync(SetStockpileRequestDto request, CancellationToken cancellationToken) =>
            SendAsync<CitySnapshotDto>("POST", "/commands/set-stockpile", request, true, cancellationToken);

        /// <summary><c>POST /commands/set-paused</c> (CR-0008 amendment 2).</summary>
        public Task<ApiResult<CitySnapshotDto>> SetPausedAsync(SetPausedRequestDto request, CancellationToken cancellationToken)
        {
            return SendAsync<CitySnapshotDto>("POST", "/commands/set-paused", request, true, cancellationToken);
        }

        /// <summary><c>POST /commands/claim-goal-reward</c> (M1-04).</summary>
        public Task<ApiResult<CitySnapshotDto>> ClaimGoalRewardAsync(ClaimGoalRewardRequestDto request, CancellationToken cancellationToken)
        {
            return SendAsync<CitySnapshotDto>("POST", "/commands/claim-goal-reward", request, true, cancellationToken);
        }

        /// <summary><c>POST /commands/fulfil-order</c> (M1-05).</summary>
        public Task<ApiResult<CitySnapshotDto>> FulfilOrderAsync(FulfilOrderRequestDto request, CancellationToken cancellationToken)
        {
            return SendAsync<CitySnapshotDto>("POST", "/commands/fulfil-order", request, true, cancellationToken);
        }

        /// <summary><c>POST /commands/dismiss-order</c> (M1-05).</summary>
        public Task<ApiResult<CitySnapshotDto>> DismissOrderAsync(DismissOrderRequestDto request, CancellationToken cancellationToken)
        {
            return SendAsync<CitySnapshotDto>("POST", "/commands/dismiss-order", request, true, cancellationToken);
        }

        /// <summary><c>POST /commands/rename-city</c> (M1-06).</summary>
        public Task<ApiResult<CitySnapshotDto>> RenameCityAsync(RenameCityRequestDto request, CancellationToken cancellationToken)
        {
            return SendAsync<CitySnapshotDto>("POST", "/commands/rename-city", request, true, cancellationToken);
        }

        /// <summary><c>POST /commands/move-building</c> (M1-06).</summary>
        public Task<ApiResult<CitySnapshotDto>> MoveBuildingAsync(MoveBuildingRequestDto request, CancellationToken cancellationToken)
        {
            return SendAsync<CitySnapshotDto>("POST", "/commands/move-building", request, true, cancellationToken);
        }

        /// <summary><c>POST /commands/demolish-building</c> (M1-06).</summary>
        public Task<ApiResult<CitySnapshotDto>> DemolishBuildingAsync(DemolishBuildingRequestDto request, CancellationToken cancellationToken)
        {
            return SendAsync<CitySnapshotDto>("POST", "/commands/demolish-building", request, true, cancellationToken);
        }

        /// <summary><c>POST /commands/place-decoration</c> (M1-06).</summary>
        public Task<ApiResult<CitySnapshotDto>> PlaceDecorationAsync(PlaceDecorationRequestDto request, CancellationToken cancellationToken)
        {
            return SendAsync<CitySnapshotDto>("POST", "/commands/place-decoration", request, true, cancellationToken);
        }

        /// <summary><c>POST /commands/put-away-decoration</c> (M1-06).</summary>
        public Task<ApiResult<CitySnapshotDto>> PutAwayDecorationAsync(PutAwayDecorationRequestDto request, CancellationToken cancellationToken)
        {
            return SendAsync<CitySnapshotDto>("POST", "/commands/put-away-decoration", request, true, cancellationToken);
        }

        /// <summary><c>POST /commands/cancel-research</c> (M1-06).</summary>
        public Task<ApiResult<CitySnapshotDto>> CancelResearchAsync(CancelResearchRequestDto request, CancellationToken cancellationToken)
        {
            return SendAsync<CitySnapshotDto>("POST", "/commands/cancel-research", request, true, cancellationToken);
        }

        /// <summary>Confirms a restart of the authenticated player's town.</summary>
        public Task<ApiResult<CitySnapshotDto>> RestartCityAsync(RestartCityRequestDto request, CancellationToken cancellationToken)
        {
            return SendAsync<CitySnapshotDto>("POST", "/commands/restart-city", request, true, cancellationToken);
        }

        /// <summary><c>POST /commands/reenergize-couriers</c> (CR-0008).</summary>
        public Task<ApiResult<CitySnapshotDto>> ReenergizeCouriersAsync(ReenergizeCouriersRequestDto request, CancellationToken cancellationToken)
        {
            return SendAsync<CitySnapshotDto>("POST", "/commands/reenergize-couriers", request, true, cancellationToken);
        }

        /// <summary>
        /// Sends one request and reads the answer. The timeout is the client's own, so it works the same on every transport: when it
        /// fires the transport's token is cancelled and the call returns <c>CLIENT_TIMEOUT</c>; when the caller's token is cancelled
        /// the call throws instead.
        /// </summary>
        private async Task<ApiResult<T>> SendAsync<T>(string method, string path, object? body, bool sendToken, CancellationToken cancellationToken)
            where T : class
        {
            cancellationToken.ThrowIfCancellationRequested();

            string? jsonBody = body == null ? null : _json.Serialize(body);
            ApiTransportRequest request = new ApiTransportRequest(method, _baseUrl + ApiPrefix + path, jsonBody, sendToken ? _accessToken : null, _clientVersion);

            Stopwatch stopwatch = Stopwatch.StartNew();
            using (CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
            {
                timeout.CancelAfter(TimeSpan.FromSeconds(_timeoutSeconds));
                try
                {
                    ApiTransportResponse response = await _transport.SendAsync(request, timeout.Token);
                    ApiResult<T> result = _parser.Parse<T>(response);
                    LogRequest(method, path, response.StatusCode, stopwatch.ElapsedMilliseconds, result.IsSuccess ? null : result.Error);
                    return result;
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                    string detail = "No answer within " + _timeoutSeconds + " seconds.";
                    ApiError error = new ApiError(ApiErrorCodes.ClientTimeout, 0, detail, null, null, null);
                    LogRequest(method, path, 0, stopwatch.ElapsedMilliseconds, error);
                    return ApiResult<T>.Failure(error);
                }
            }
        }

        /// <summary>
        /// Logs one finished request: a Debug line for an answer that worked, a Warning line with the error (its code, status and the
        /// server's trace id, so the line can be matched to the server's log) for one that did not. Only the method, the path (without a
        /// base URL or query), the status and the duration are named: never a token and never a body (<c>07</c> Logging policy).
        /// </summary>
        private void LogRequest(string method, string path, int status, long milliseconds, ApiError? error)
        {
            if (error == null)
            {
                if (_log.IsEnabled(LogLevel.Debug))
                {
                    _log.Debug("Request " + method + " " + path + " -> " + status + " in " + milliseconds + " ms");
                }

                return;
            }

            _log.Warning("Request " + method + " " + path + " failed in " + milliseconds + " ms: " + error);
        }
    }
}
