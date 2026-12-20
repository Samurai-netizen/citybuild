#nullable enable

using System;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace CityBuilder.Client.Net
{
    /// <summary>
    /// Manages silent guest registration, sliding refresh token rotation, town recovery on a fresh install, and account deletion
    /// (M1-12 Part C). Pure C# over <see cref="ApiClient"/> and <see cref="IGuestCredentialStore"/> so EditMode tests exercise every path.
    /// </summary>
    public sealed class GuestAuthService
    {
        /// <summary>The API client whose bearer token this service manages.</summary>
        private readonly ApiClient _api;

        /// <summary>Local credential store for install secret and refresh token.</summary>
        private readonly IGuestCredentialStore _store;

        /// <summary>Creates the guest auth service.</summary>
        /// <param name="api">The API client.</param>
        /// <param name="store">The local credential store.</param>
        public GuestAuthService(ApiClient api, IGuestCredentialStore store)
        {
            _api = api ?? throw new ArgumentNullException(nameof(api));
            _store = store ?? throw new ArgumentNullException(nameof(store));
        }

        /// <summary>Current authentication state.</summary>
        public AuthState State { get; private set; } = AuthState.LoggedOut;

        /// <summary>Last error when <see cref="State"/> is <see cref="AuthState.Failed"/>.</summary>
        public ApiError? LastError { get; private set; }

        /// <summary>
        /// Silently signs in on launch: tries the stored refresh token first; if missing or refused (401), registers/signs in with the
        /// stored install secret (generating one on first install).
        /// </summary>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns><see cref="AuthState.LoggedIn"/> or <see cref="AuthState.Failed"/>.</returns>
        public async Task<AuthState> EnsureSignedInAsync(CancellationToken cancellationToken)
        {
            if (State == AuthState.LoggingIn)
            {
                throw new InvalidOperationException("A login is already in progress.");
            }

            State = AuthState.LoggingIn;
            LastError = null;

            try
            {
                StoredGuestCredentials? stored = _store.Load();
                if (stored != null && !string.IsNullOrEmpty(stored.RefreshToken))
                {
                    ApiResult<GuestAuthResponseDto> refreshed = await _api.RefreshAsync(stored.RefreshToken!, cancellationToken);
                    if (refreshed.IsSuccess)
                    {
                        return ApplyTokens(stored.InstallSecret, refreshed.Value!);
                    }

                    if (refreshed.Error!.Code != ApiErrorCodes.AuthenticationRequired)
                    {
                        return Fail(refreshed.Error!);
                    }
                }

                string installSecret = stored != null && !string.IsNullOrEmpty(stored.InstallSecret)
                    ? stored.InstallSecret
                    : GenerateInstallSecret();

                ApiResult<GuestAuthResponseDto> guest = await _api.GuestAuthAsync(installSecret, cancellationToken);
                if (!guest.IsSuccess)
                {
                    return Fail(guest.Error!);
                }

                return ApplyTokens(installSecret, guest.Value!);
            }
            catch
            {
                _api.SetAccessToken(null);
                State = AuthState.LoggedOut;
                throw;
            }
        }

        /// <summary>Issues a single-use recovery code for the currently signed-in player (shown once, stored hashed on the server).</summary>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>The API result carrying the formatted recovery code.</returns>
        public Task<ApiResult<RecoveryCodeResponseDto>> IssueRecoveryCodeAsync(CancellationToken cancellationToken)
        {
            return _api.IssueRecoveryCodeAsync(cancellationToken);
        }

        /// <summary>Restores a town on a fresh install using <paramref name="recoveryCode"/> and a freshly generated install secret.</summary>
        /// <param name="recoveryCode">The recovery code typed by the player.</param>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>The API result; on success the new credentials and access token are saved.</returns>
        public async Task<ApiResult<GuestAuthResponseDto>> RecoverAsync(string recoveryCode, CancellationToken cancellationToken)
        {
            string newInstallSecret = GenerateInstallSecret();
            ApiResult<GuestAuthResponseDto> result = await _api.RecoverAccountAsync(recoveryCode, newInstallSecret, cancellationToken);
            if (result.IsSuccess)
            {
                ApplyTokens(newInstallSecret, result.Value!);
            }

            return result;
        }

        /// <summary>Requests deletion of the signed-in account and clears all local credentials on success.</summary>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>The API result carrying the deletion timestamps.</returns>
        public async Task<ApiResult<DeleteAccountResponseDto>> DeleteAccountAsync(CancellationToken cancellationToken)
        {
            ApiResult<DeleteAccountResponseDto> result = await _api.DeleteAccountAsync(confirm: true, cancellationToken);
            if (result.IsSuccess)
            {
                _api.SetAccessToken(null);
                _store.Clear();
                LastError = null;
                State = AuthState.LoggedOut;
            }

            return result;
        }

        /// <summary>Generates a 43-character URL-safe ASCII install secret (256 bits of entropy).</summary>
        /// <returns>The raw install secret.</returns>
        public static string GenerateInstallSecret()
        {
            byte[] bytes = new byte[32];
            using (RandomNumberGenerator rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(bytes);
            }

            return Convert.ToBase64String(bytes).Replace('+', '-').Replace('/', '_').TrimEnd('=');
        }

        /// <summary>Applies issued tokens to the API client and persists credentials.</summary>
        private AuthState ApplyTokens(string installSecret, GuestAuthResponseDto response)
        {
            if (string.IsNullOrEmpty(response.AccessToken) || string.IsNullOrEmpty(response.RefreshToken))
            {
                return Fail(new ApiError(ApiErrorCodes.ClientInvalidResponse, 200, "The auth response is missing tokens.", null, null, null));
            }

            _api.SetAccessToken(response.AccessToken);
            _store.Save(new StoredGuestCredentials(installSecret, response.RefreshToken));
            LastError = null;
            State = AuthState.LoggedIn;
            return State;
        }

        /// <summary>Records a failure state.</summary>
        private AuthState Fail(ApiError error)
        {
            _api.SetAccessToken(null);
            LastError = error;
            State = AuthState.Failed;
            return State;
        }
    }
}
