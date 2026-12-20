using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using CityBuilder.Api.Contracts;
using CityBuilder.Application.Cities;
using CityBuilder.Application.Metrics;
using CityBuilder.Application.Persistence;
using CityBuilder.Application.Players;
using CityBuilder.Domain.Ledger;
using CityBuilder.Domain.Metrics;
using CityBuilder.Domain.Players;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;

namespace CityBuilder.IntegrationTests.Auth;

/// <summary>
/// In-memory HTTP contract, security, rate-limit, and rotation tests for <c>POST /api/v1/auth/guest</c> and
/// <c>POST /api/v1/auth/refresh</c> (M1-12 Part A, <c>core-instructions/05-api-contract.md</c>, <c>07-security-model.md</c>). No Docker.
/// </summary>
/// <param name="factory">The in-memory server.</param>
public sealed class GuestAuthEndpointTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    /// <summary>The guest auth path.</summary>
    private static readonly Uri _guestAuth = new("/api/v1/auth/guest", UriKind.Relative);

    /// <summary>The refresh path.</summary>
    private static readonly Uri _refresh = new("/api/v1/auth/refresh", UriKind.Relative);

    /// <summary>The dev login path.</summary>
    private static readonly Uri _devLogin = new("/api/v1/auth/dev-login", UriKind.Relative);

    /// <summary>A valid 43-char URL-safe install secret.</summary>
    private const string _validSecretA = "install_secret_alpha_0123456789_ABCDEFGHIJK";

    /// <summary>A second valid 43-char URL-safe install secret.</summary>
    private const string _validSecretB = "install_secret_bravo_9876543210_ZYXWVUTSRQP";

    /// <summary>Invalid or missing install secrets are refused with 400 <c>INVALID_ARGUMENT</c> before touching persistence.</summary>
    /// <param name="body">The raw JSON body.</param>
    [Theory]
    [InlineData("""{ "installSecret": "" }""")]
    [InlineData("""{ "installSecret": "too-short" }""")]
    [InlineData("""{ "installSecret": "0123456789abcdef0123456789abcdef with space" }""")]
    [InlineData("""{ "installSecret": null }""")]
    [InlineData("""{ }""")]
    [InlineData("""null""")]
    public async Task PostGuest_InvalidInstallSecret_Returns400InvalidArgument(string body)
    {
        using HttpClient client = factory.CreateClient();
        using var content = new StringContent(body, Encoding.UTF8, "application/json");
        using HttpResponseMessage response = await client.PostAsync(_guestAuth, content, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using JsonDocument problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal("INVALID_ARGUMENT", problem.RootElement.GetProperty("code").GetString());
    }

    /// <summary>Unknown properties on <c>POST /auth/guest</c> or <c>POST /auth/refresh</c> are refused with 400.</summary>
    /// <param name="path">The endpoint path.</param>
    /// <param name="body">The JSON body with an unexpected field.</param>
    [Theory]
    [InlineData("/api/v1/auth/guest", """{ "installSecret": "install_secret_alpha_0123456789_ABCDEFGHIJK", "playerId": "00000000-0000-0000-0000-000000000001" }""")]
    [InlineData("/api/v1/auth/refresh", """{ "refreshToken": "install_secret_alpha_0123456789_ABCDEFGHIJK", "playerId": "00000000-0000-0000-0000-000000000001" }""")]
    public async Task Security_AuthBodyWithUnknownField_Is400(string path, string body)
    {
        using HttpClient client = factory.CreateClient();
        using var content = new StringContent(body, Encoding.UTF8, "application/json");
        using HttpResponseMessage response = await client.PostAsync(new Uri(path, UriKind.Relative), content, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    /// <summary>
    /// In Production, guest auth works end-to-end (register, access token works, access token expires, refresh rotates, reused refresh
    /// token revokes the entire family) while dev login is 404.
    /// </summary>
    [Fact]
    public async Task Security_Production_GuestLifecycleRefreshAndReuseRevocation_AndDevLogin404()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero));
        var state = new InMemoryAuthStore();
        await using WebApplicationFactory<Program> server = CreateServerWithStore(state, clock, Environments.Production);
        using HttpClient client = server.CreateClient();

        // 1. Dev login is not mapped in Production.
        using HttpResponseMessage devResponse = await client.PostAsJsonAsync(
            _devLogin, new { displayName = "dev1" }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, devResponse.StatusCode);

        // 2. Guest registration succeeds and issues access + refresh tokens.
        using HttpResponseMessage guestResponse = await client.PostAsJsonAsync(
            _guestAuth, new { installSecret = _validSecretA }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, guestResponse.StatusCode);
        GuestAuthResponse? initial = await guestResponse.Content.ReadFromJsonAsync<GuestAuthResponse>(TestContext.Current.CancellationToken);
        Assert.NotNull(initial);
        Assert.False(string.IsNullOrEmpty(initial.AccessToken));
        Assert.False(string.IsNullOrEmpty(initial.RefreshToken));

        // 3. Access token authorizes GET /content.
        using var authedReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/content");
        authedReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", initial.AccessToken);
        using HttpResponseMessage contentOk = await client.SendAsync(authedReq, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, contentOk.StatusCode);

        // 4. Advance clock past access token lifetime (15 min): access token is now 401.
        clock.Advance(TimeSpan.FromMinutes(16));
        using var expiredReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/content");
        expiredReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", initial.AccessToken);
        using HttpResponseMessage contentExpired = await client.SendAsync(expiredReq, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, contentExpired.StatusCode);

        // 5. Refresh rotates the token and issues a working access token.
        using HttpResponseMessage refreshResponse = await client.PostAsJsonAsync(
            _refresh, new { refreshToken = initial.RefreshToken }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, refreshResponse.StatusCode);
        GuestAuthResponse? rotated = await refreshResponse.Content.ReadFromJsonAsync<GuestAuthResponse>(TestContext.Current.CancellationToken);
        Assert.NotNull(rotated);
        Assert.NotEqual(initial.RefreshToken, rotated.RefreshToken);

        using var refreshedReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/content");
        refreshedReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", rotated.AccessToken);
        using HttpResponseMessage contentAfterRefresh = await client.SendAsync(refreshedReq, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, contentAfterRefresh.StatusCode);

        // 6. Reusing the old refresh token revokes the entire family and answers 401.
        using HttpResponseMessage reuseResponse = await client.PostAsJsonAsync(
            _refresh, new { refreshToken = initial.RefreshToken }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, reuseResponse.StatusCode);

        // 7. The rotated token from the same family is now revoked as well (401).
        using HttpResponseMessage deadSuccessor = await client.PostAsJsonAsync(
            _refresh, new { refreshToken = rotated.RefreshToken }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, deadSuccessor.StatusCode);
    }

    /// <summary>Guest registration is rate-limited per device (install secret hash) without blocking another device.</summary>
    [Fact]
    public async Task Security_PostGuest_PastPerDeviceLimit_Is429AndLeavesOtherDeviceAlone()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero));
        var state = new InMemoryAuthStore();
        await using WebApplicationFactory<Program> server = CreateServerWithStore(
            state,
            clock,
            Environments.Development,
            settings: new Dictionary<string, string?>
            {
                ["RateLimits:GuestAuth:Limit"] = "100",
                ["RateLimits:GuestAuthPerDevice:Limit"] = "2",
                ["RateLimits:GuestAuthPerDevice:WindowSeconds"] = "60",
            });
        using HttpClient client = server.CreateClient();

        for (int i = 0; i < 2; i++)
        {
            using HttpResponseMessage ok = await client.PostAsJsonAsync(
                _guestAuth, new { installSecret = _validSecretA }, TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        }

        using HttpResponseMessage limited = await client.PostAsJsonAsync(
            _guestAuth, new { installSecret = _validSecretA }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        Assert.True(limited.Headers.Contains("Retry-After"));

        using HttpResponseMessage otherDevice = await client.PostAsJsonAsync(
            _guestAuth, new { installSecret = _validSecretB }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, otherDevice.StatusCode);
    }

    /// <summary>Guest registration and refresh are rate-limited per remote address.</summary>
    [Fact]
    public async Task Security_PostGuestAndRefresh_PastPerAddressLimit_Are429()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero));
        var state = new InMemoryAuthStore();
        await using WebApplicationFactory<Program> server = CreateServerWithStore(
            state,
            clock,
            Environments.Development,
            settings: new Dictionary<string, string?>
            {
                ["RateLimits:GuestAuth:Limit"] = "1",
                ["RateLimits:GuestAuth:WindowSeconds"] = "60",
                ["RateLimits:Refresh:Limit"] = "1",
                ["RateLimits:Refresh:WindowSeconds"] = "60",
            });
        using HttpClient client = server.CreateClient();

        using HttpResponseMessage guest1 = await client.PostAsJsonAsync(
            _guestAuth, new { installSecret = _validSecretA }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, guest1.StatusCode);
        GuestAuthResponse tokens = (await guest1.Content.ReadFromJsonAsync<GuestAuthResponse>(TestContext.Current.CancellationToken))!;

        using HttpResponseMessage guest2 = await client.PostAsJsonAsync(
            _guestAuth, new { installSecret = _validSecretB }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.TooManyRequests, guest2.StatusCode);

        using HttpResponseMessage refresh1 = await client.PostAsJsonAsync(
            _refresh, new { refreshToken = tokens.RefreshToken }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, refresh1.StatusCode);

        using HttpResponseMessage refresh2 = await client.PostAsJsonAsync(
            _refresh, new { refreshToken = tokens.RefreshToken }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.TooManyRequests, refresh2.StatusCode);
    }

    /// <summary>
    /// End-to-end Part B over HTTP: issue recovery code, recover on a new install secret (old refresh token revoked), wrong recovery
    /// codes are rate-limited (429), and requesting account deletion revokes sessions and blocks re-login (401).
    /// </summary>
    [Fact]
    public async Task Security_RecoveryAndDeletion_EndToEndOverHttp()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero));
        var state = new InMemoryAuthStore();
        await using WebApplicationFactory<Program> server = CreateServerWithStore(
            state,
            clock,
            Environments.Production,
            settings: new Dictionary<string, string?>
            {
                ["RateLimits:Recover:Limit"] = "3",
                ["RateLimits:Recover:WindowSeconds"] = "60",
            });
        using HttpClient client = server.CreateClient();

        // 1. Register guest on device A.
        using HttpResponseMessage guestRes = await client.PostAsJsonAsync(
            _guestAuth, new { installSecret = _validSecretA }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, guestRes.StatusCode);
        GuestAuthResponse initial = (await guestRes.Content.ReadFromJsonAsync<GuestAuthResponse>(TestContext.Current.CancellationToken))!;

        // 2. Issue recovery code.
        using var codeReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/account/recovery-code");
        codeReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", initial.AccessToken);
        using HttpResponseMessage codeRes = await client.SendAsync(codeReq, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, codeRes.StatusCode);
        RecoveryCodeResponse codeBody = (await codeRes.Content.ReadFromJsonAsync<RecoveryCodeResponse>(TestContext.Current.CancellationToken))!;
        Assert.Equal(19, codeBody.RecoveryCode.Length);

        // 3. Recover on device B: succeeds and revokes device A's refresh token.
        using HttpResponseMessage recoverOk = await client.PostAsJsonAsync(
            "/api/v1/auth/recover",
            new { recoveryCode = codeBody.RecoveryCode, newInstallSecret = _validSecretB },
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, recoverOk.StatusCode);
        GuestAuthResponse recovered = (await recoverOk.Content.ReadFromJsonAsync<GuestAuthResponse>(TestContext.Current.CancellationToken))!;

        using HttpResponseMessage oldRefresh = await client.PostAsJsonAsync(
            _refresh, new { refreshToken = initial.RefreshToken }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, oldRefresh.StatusCode);

        // 4. Wrong recovery codes are 401 and rate-limited (429) on the 4th total attempt (1 ok + 2 wrong = 3, 4th = 429).
        for (int i = 0; i < 2; i++)
        {
            using HttpResponseMessage wrong = await client.PostAsJsonAsync(
                "/api/v1/auth/recover",
                new { recoveryCode = "0000-0000-0000-0000", newInstallSecret = _validSecretA },
                TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
        }

        using HttpResponseMessage rateLimited = await client.PostAsJsonAsync(
            "/api/v1/auth/recover",
            new { recoveryCode = "0000-0000-0000-0000", newInstallSecret = _validSecretA },
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.TooManyRequests, rateLimited.StatusCode);

        // 5. Request account deletion: requires confirm=true, returns grace-period timestamps, revokes refresh, blocks guest login.
        using var deleteReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/account/delete")
        {
            Content = JsonContent.Create(new { confirm = true }),
        };
        deleteReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", recovered.AccessToken);
        using HttpResponseMessage deleteRes = await client.SendAsync(deleteReq, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, deleteRes.StatusCode);
        DeleteAccountResponse delBody = (await deleteRes.Content.ReadFromJsonAsync<DeleteAccountResponse>(TestContext.Current.CancellationToken))!;
        Assert.Equal(clock.GetUtcNow().AddDays(30), delBody.PurgeAfterUtc);

        using HttpResponseMessage refreshAfterDelete = await client.PostAsJsonAsync(
            _refresh, new { refreshToken = recovered.RefreshToken }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, refreshAfterDelete.StatusCode);

        using HttpResponseMessage guestAfterDelete = await client.PostAsJsonAsync(
            _guestAuth, new { installSecret = _validSecretB }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, guestAfterDelete.StatusCode);
    }

    /// <summary>Builds an in-memory server wired to <paramref name="store"/> and <paramref name="clock"/>.</summary>
    /// <param name="store">The in-memory persistence store.</param>
    /// <param name="clock">The fake server clock.</param>
    /// <param name="environment">The hosting environment name.</param>
    /// <param name="settings">Optional configuration overrides.</param>
    /// <returns>The configured factory.</returns>
    private WebApplicationFactory<Program> CreateServerWithStore(
        InMemoryAuthStore store,
        FakeTimeProvider clock,
        string environment,
        Dictionary<string, string?>? settings = null) =>
        factory.WithWebHostBuilder(host =>
        {
            host.UseEnvironment(environment);
            if (environment != Environments.Development)
            {
                host.UseSetting("Auth:DevLoginEnabled", "false");
            }

            if (settings is not null)
            {
                foreach ((string key, string? value) in settings)
                {
                    host.UseSetting(key, value);
                }
            }

            host.ConfigureServices(services =>
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(clock);
                services.RemoveAll<IPlayerRepository>();
                services.AddSingleton<IPlayerRepository>(store);
                services.RemoveAll<INewCityRepository>();
                services.AddSingleton<INewCityRepository>(store);
                services.RemoveAll<IRefreshTokenRepository>();
                services.AddSingleton<IRefreshTokenRepository>(store);
                services.RemoveAll<IPlayerEventRepository>();
                services.AddSingleton<IPlayerEventRepository>(store);
                services.RemoveAll<IUnitOfWork>();
                services.AddSingleton<IUnitOfWork>(store);
            });
        });

    /// <summary>Minimal in-memory persistence double for guest auth and refresh endpoint tests.</summary>
    private sealed class InMemoryAuthStore : IPlayerRepository, INewCityRepository, IRefreshTokenRepository, IPlayerEventRepository, IUnitOfWork
    {
        /// <summary>Stored players.</summary>
        private readonly List<Player> _players = [];

        /// <summary>Stored refresh tokens.</summary>
        private readonly List<RefreshToken> _tokens = [];

        /// <inheritdoc />
        public Task<Player?> FindByDevNameAsync(string devName, CancellationToken cancellationToken) =>
            Task.FromResult(_players.SingleOrDefault(p => p.DevName == devName));

        /// <inheritdoc />
        public Task<Player?> FindByInstallSecretHashAsync(byte[] installSecretHash, CancellationToken cancellationToken) =>
            Task.FromResult(_players.SingleOrDefault(p => p.InstallSecretHash is not null && p.InstallSecretHash.AsSpan().SequenceEqual(installSecretHash)));

        /// <inheritdoc />
        public Task<Player?> FindByIdAsync(Guid playerId, CancellationToken cancellationToken) =>
            Task.FromResult(_players.SingleOrDefault(p => p.Id == playerId));

        /// <inheritdoc />
        public Task<Player?> FindByRecoveryCodeLookupAsync(byte[] recoveryCodeLookup, CancellationToken cancellationToken) =>
            Task.FromResult(_players.SingleOrDefault(p => p.RecoveryCodeLookup is not null && p.RecoveryCodeLookup.AsSpan().SequenceEqual(recoveryCodeLookup)));

        /// <inheritdoc />
        public void Add(Player player) => _players.Add(player);

        /// <inheritdoc />
        public Task SetRecoveryCodeAsync(Guid playerId, byte[] lookup, byte[] hash, byte[] salt, CancellationToken cancellationToken)
        {
            ReplacePlayer(playerId, p => new Player(p.Id, p.DevName, p.InstallSecretHash, lookup, hash, salt, p.DeletionRequestedAt, p.DeletedAt));
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task TransferInstallSecretAndClearRecoveryAsync(Guid playerId, byte[] newInstallSecretHash, CancellationToken cancellationToken)
        {
            ReplacePlayer(playerId, p => new Player(p.Id, p.DevName, newInstallSecretHash, null, null, null, p.DeletionRequestedAt, p.DeletedAt));
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task RequestDeletionAsync(Guid playerId, DateTimeOffset requestedAt, CancellationToken cancellationToken)
        {
            ReplacePlayer(playerId, p => new Player(p.Id, p.DevName, p.InstallSecretHash, null, null, null, requestedAt, p.DeletedAt));
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task<int> PurgeExpiredDeletionsAsync(DateTimeOffset cutoff, DateTimeOffset purgedAt, CancellationToken cancellationToken)
        {
            int count = 0;
            for (int i = 0; i < _players.Count; i++)
            {
                Player p = _players[i];
                if (p.DeletionRequestedAt is { } req && req <= cutoff && p.DeletedAt is null)
                {
                    _players[i] = new Player(p.Id, null, null, null, null, null, req, purgedAt);
                    count++;
                }
            }

            return Task.FromResult(count);
        }

        /// <summary>Replaces a stored player by id.</summary>
        /// <param name="playerId">The player's id.</param>
        /// <param name="update">The update projection.</param>
        private void ReplacePlayer(Guid playerId, Func<Player, Player> update)
        {
            int index = _players.FindIndex(p => p.Id == playerId);
            if (index >= 0)
            {
                _players[index] = update(_players[index]);
            }
        }

        /// <inheritdoc />
        public void Add(CityAggregate city, IReadOnlyList<LedgerEntry> startingGrant) { }

        /// <inheritdoc />
        public void Add(IReadOnlyList<PlayerEvent> events) { }

        /// <inheritdoc />
        public Task<RefreshToken?> FindByTokenHashForUpdateAsync(byte[] tokenHash, CancellationToken cancellationToken) =>
            Task.FromResult(_tokens.SingleOrDefault(t => t.TokenHash.AsSpan().SequenceEqual(tokenHash)));

        /// <inheritdoc />
        public void Add(RefreshToken token) => _tokens.Add(token);

        /// <inheritdoc />
        public Task MarkRevokedAsync(Guid tokenId, DateTimeOffset revokedAt, Guid? replacedById, CancellationToken cancellationToken)
        {
            int index = _tokens.FindIndex(t => t.Id == tokenId);
            if (index >= 0)
            {
                RefreshToken t = _tokens[index];
                _tokens[index] = new RefreshToken(t.Id, t.PlayerId, t.FamilyId, t.TokenHash, t.CreatedAt, t.ExpiresAt, revokedAt, replacedById);
            }

            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task RevokeFamilyAsync(Guid familyId, DateTimeOffset revokedAt, CancellationToken cancellationToken)
        {
            for (int i = 0; i < _tokens.Count; i++)
            {
                RefreshToken t = _tokens[i];
                if (t.FamilyId == familyId && !t.IsRevoked)
                {
                    _tokens[i] = new RefreshToken(t.Id, t.PlayerId, t.FamilyId, t.TokenHash, t.CreatedAt, t.ExpiresAt, revokedAt, t.ReplacedById);
                }
            }

            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task RevokeAllForPlayerAsync(Guid playerId, DateTimeOffset revokedAt, CancellationToken cancellationToken)
        {
            for (int i = 0; i < _tokens.Count; i++)
            {
                RefreshToken t = _tokens[i];
                if (t.PlayerId == playerId && !t.IsRevoked)
                {
                    _tokens[i] = new RefreshToken(t.Id, t.PlayerId, t.FamilyId, t.TokenHash, t.CreatedAt, t.ExpiresAt, revokedAt, t.ReplacedById);
                }
            }

            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IUnitOfWorkTransaction>(new NoOpTransaction());

        /// <inheritdoc />
        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        /// <summary>No-op transaction.</summary>
        private sealed class NoOpTransaction : IUnitOfWorkTransaction
        {
            /// <inheritdoc />
            public Task CommitAsync(CancellationToken cancellationToken) => Task.CompletedTask;

            /// <inheritdoc />
            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }
}
