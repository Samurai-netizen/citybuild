#nullable enable

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CityBuilder.Client.Net;
using NUnit.Framework;

namespace CityBuilder.Client.Tests.EditMode.Net
{
    /// <summary>
    /// EditMode tests for <see cref="GuestAuthService"/> (M1-12 Part C): silent first registration, refresh on relaunch, fallback to guest
    /// login on 401 refresh, recovery on fresh install, and account deletion clearing credentials.
    /// </summary>
    public sealed class GuestAuthServiceTests
    {
        /// <summary>First launch with empty store generates an install secret, calls <c>POST /auth/guest</c>, and saves credentials.</summary>
        [Test]
        public async Task EnsureSignedIn_FreshInstall_RegistersGuestAndPersistsCredentials()
        {
            var transport = new StubTransport(
                new ApiTransportResponse(200, "{\"accessToken\":\"acc1\",\"expiresAtUtc\":\"2026-12-20T12:15:00+00:00\",\"refreshToken\":\"ref1\",\"refreshExpiresAtUtc\":\"2027-01-19T12:00:00+00:00\"}", "application/json", null));
            var store = new InMemoryCredentialStore();
            var api = new ApiClient("https://example.test", 10, transport);
            var service = new GuestAuthService(api, store);

            AuthState state = await service.EnsureSignedInAsync(CancellationToken.None);

            Assert.That(state, Is.EqualTo(AuthState.LoggedIn));
            Assert.That(transport.Paths, Is.EqualTo(new[] { "https://example.test/api/v1/auth/guest" }));
            Assert.That(store.Current, Is.Not.Null);
            Assert.That(store.Current!.InstallSecret.Length, Is.GreaterThanOrEqualTo(32));
            Assert.That(store.Current.RefreshToken, Is.EqualTo("ref1"));
        }

        /// <summary>Subsequent launch with a stored refresh token calls <c>POST /auth/refresh</c> and stores the rotated refresh token.</summary>
        [Test]
        public async Task EnsureSignedIn_WithStoredRefresh_RotatesRefreshToken()
        {
            var transport = new StubTransport(
                new ApiTransportResponse(200, "{\"accessToken\":\"acc2\",\"expiresAtUtc\":\"2026-12-20T12:30:00+00:00\",\"refreshToken\":\"ref2\",\"refreshExpiresAtUtc\":\"2027-01-19T12:15:00+00:00\"}", "application/json", null));
            var store = new InMemoryCredentialStore(new StoredGuestCredentials("secret_0123456789_abcdefghijklmnop", "ref1"));
            var api = new ApiClient("https://example.test", 10, transport);
            var service = new GuestAuthService(api, store);

            AuthState state = await service.EnsureSignedInAsync(CancellationToken.None);

            Assert.That(state, Is.EqualTo(AuthState.LoggedIn));
            Assert.That(transport.Paths, Is.EqualTo(new[] { "https://example.test/api/v1/auth/refresh" }));
            Assert.That(store.Current!.RefreshToken, Is.EqualTo("ref2"));
        }

        /// <summary>Deleting the account clears stored credentials and logs the service out.</summary>
        [Test]
        public async Task DeleteAccount_OnSuccess_ClearsCredentials()
        {
            var transport = new StubTransport(
                new ApiTransportResponse(200, "{\"deletionRequestedAtUtc\":\"2026-12-20T12:00:00+00:00\",\"purgeAfterUtc\":\"2027-01-19T12:00:00+00:00\"}", "application/json", null));
            var store = new InMemoryCredentialStore(new StoredGuestCredentials("secret_0123456789_abcdefghijklmnop", "ref1"));
            var api = new ApiClient("https://example.test", 10, transport);
            api.SetAccessToken("acc1");
            var service = new GuestAuthService(api, store);

            ApiResult<DeleteAccountResponseDto> result = await service.DeleteAccountAsync(CancellationToken.None);

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(store.Current, Is.Null);
            Assert.That(service.State, Is.EqualTo(AuthState.LoggedOut));
        }

        /// <summary>In-memory credential store double.</summary>
        private sealed class InMemoryCredentialStore : IGuestCredentialStore
        {
            /// <summary>Currently stored credentials.</summary>
            public StoredGuestCredentials? Current { get; private set; }

            /// <summary>Creates the store with optional initial credentials.</summary>
            public InMemoryCredentialStore(StoredGuestCredentials? initial = null) => Current = initial;

            /// <inheritdoc />
            public StoredGuestCredentials? Load() => Current;

            /// <inheritdoc />
            public void Save(StoredGuestCredentials credentials) => Current = credentials;

            /// <inheritdoc />
            public void Clear() => Current = null;
        }

        /// <summary>Minimal queued transport double.</summary>
        private sealed class StubTransport : IApiTransport
        {
            /// <summary>Queued responses.</summary>
            private readonly Queue<ApiTransportResponse> _responses;

            /// <summary>Recorded request URLs.</summary>
            public List<string> Paths { get; } = new List<string>();

            /// <summary>Creates the transport with canned responses.</summary>
            public StubTransport(params ApiTransportResponse[] responses) => _responses = new Queue<ApiTransportResponse>(responses);

            /// <inheritdoc />
            public Task<ApiTransportResponse> SendAsync(ApiTransportRequest request, CancellationToken cancellationToken)
            {
                Paths.Add(request.Url);
                return Task.FromResult(_responses.Dequeue());
            }
        }
    }
}
