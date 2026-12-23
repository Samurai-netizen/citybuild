#nullable enable

using System;
using System.Threading;
using System.Threading.Tasks;
using CityBuilder.Client.Core;
using CityBuilder.Client.Net;

namespace CityBuilder.Client.Presentation.Bootstrap
{
    /// <summary>
    /// What the client does when it starts (M0-38): log in, load the content, fetch the city and put it in the city store. A plain class over the Net services so a test
    /// runs it against a fake wire; <see cref="GameRoot"/> runs it and shows the outcome. It calls the services, never the views.
    /// <para>
    /// A kept token is tried first (development builds). If the server refuses it, because it expired or the server was reset, the token is
    /// dropped and the flow logs in once more; a refusal after a fresh login is a real failure and is reported as one.
    /// </para>
    /// </summary>
    public sealed class StartupFlow
    {
        /// <summary>Logs in and holds the token.</summary>
        private readonly AuthService _auth;

        /// <summary>Loads and validates the content.</summary>
        private readonly ContentService _content;

        /// <summary>Fetches the city.</summary>
        private readonly ApiClient _api;

        /// <summary>The dev player to be.</summary>
        private readonly string _displayName;

        /// <summary>Receives the first snapshot.</summary>
        private readonly ClientCityStore _store;

        /// <summary>Optional guest auth service (M1-12); when set, silent guest login is used instead of dev login.</summary>
        private readonly GuestAuthService? _guestAuth;

        /// <summary>Creates the flow using development login.</summary>
        /// <param name="auth">The auth service over <paramref name="api"/>.</param>
        /// <param name="content">The content service over <paramref name="api"/>.</param>
        /// <param name="api">The client; the city is fetched with it.</param>
        /// <param name="displayName">The dev player's name (<c>ApiClientSettings.DevDisplayName</c>).</param>
        /// <param name="store">Receives the first snapshot.</param>
        public StartupFlow(AuthService auth, ContentService content, ApiClient api, string displayName, ClientCityStore store)
        {
            _auth = auth;
            _content = content;
            _api = api;
            _displayName = displayName;
            _store = store;
        }

        /// <summary>Creates the flow using silent guest authentication (M1-12 Part C).</summary>
        /// <param name="guestAuth">The guest auth service over <paramref name="api"/>.</param>
        /// <param name="content">The content service over <paramref name="api"/>.</param>
        /// <param name="api">The client; the city is fetched with it.</param>
        /// <param name="store">Receives the first snapshot.</param>
        public StartupFlow(GuestAuthService guestAuth, ContentService content, ApiClient api, ClientCityStore store)
        {
            _guestAuth = guestAuth;
            _auth = null!;
            _content = content;
            _api = api;
            _displayName = string.Empty;
            _store = store;
        }

        /// <summary>Runs login, content and city in that order and stops at the first step that fails.</summary>
        /// <param name="cancellationToken">Cancels the requests; the call then throws (the app is closing).</param>
        /// <param name="reportProgress">Receives the number of completed startup steps.</param>
        /// <returns>How it ended; never throws for a server or network problem.</returns>
        /// <exception cref="System.OperationCanceledException">The token was cancelled.</exception>
        public async Task<StartupOutcome> RunAsync(CancellationToken cancellationToken, Action<int>? reportProgress = null)
        {
            bool restored = _guestAuth == null && _auth.TryRestore(_displayName);
            if (!restored)
            {
                StartupOutcome? loginFailure = await LoginAsync(cancellationToken);
                if (loginFailure != null)
                {
                    return loginFailure;
                }
            }

            reportProgress?.Invoke(1);
            ContentLoadResult content = await _content.LoadAsync(cancellationToken);
            if (restored && IsTokenRefused(content.ApiError))
            {
                // The kept token is no good (expired, or the server was reset): one fresh login, then the same request again.
                restored = false;
                _auth.Forget();
                StartupOutcome? loginFailure = await LoginAsync(cancellationToken);
                if (loginFailure != null)
                {
                    return loginFailure;
                }

                content = await _content.LoadAsync(cancellationToken);
            }

            if (content.IsInvalidContent)
            {
                return StartupOutcome.InvalidContent(content.ContentErrors);
            }

            if (!content.IsSuccess)
            {
                return StartupOutcome.Failed(content.ApiError!);
            }

            reportProgress?.Invoke(2);
            ApiResult<CitySnapshotDto> city = await _api.GetCityAsync(cancellationToken);
            if (restored && IsTokenRefused(city.Error))
            {
                // The content reads no city, so only this request can find that the kept token's player is gone (a reset development database).
                _auth.Forget();
                StartupOutcome? loginFailure = await LoginAsync(cancellationToken);
                if (loginFailure != null)
                {
                    return loginFailure;
                }

                city = await _api.GetCityAsync(cancellationToken);
            }

            ApiError? refused = SnapshotMapper.Apply(_store, city);
            if (refused != null)
            {
                return StartupOutcome.Failed(refused);
            }

            reportProgress?.Invoke(3);
            return StartupOutcome.Connected(content.Content!, content.TimeScale, city.Value!);
        }

        /// <summary>Logs in (silently as guest when <see cref="_guestAuth"/> is configured, otherwise dev login); returns the failed outcome, or null when logged in.</summary>
        private async Task<StartupOutcome?> LoginAsync(CancellationToken cancellationToken)
        {
            if (_guestAuth != null)
            {
                AuthState guestState = await _guestAuth.EnsureSignedInAsync(cancellationToken);
                return guestState == AuthState.LoggedIn ? null : StartupOutcome.Failed(_guestAuth.LastError!);
            }

            AuthState state = await _auth.LoginAsync(_displayName, cancellationToken);
            return state == AuthState.LoggedIn ? null : StartupOutcome.Failed(_auth.LastError!);
        }

        /// <summary>Whether the server refused the token (401, <c>AUTHENTICATION_REQUIRED</c>).</summary>
        private static bool IsTokenRefused(ApiError? error)
        {
            return error != null && error.Code == ApiErrorCodes.AuthenticationRequired;
        }
    }
}
