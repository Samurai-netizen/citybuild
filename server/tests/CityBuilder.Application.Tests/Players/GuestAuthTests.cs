using System.Security.Cryptography;
using System.Text;
using CityBuilder.Application.Cities;
using CityBuilder.Application.Content;
using CityBuilder.Application.Metrics;
using CityBuilder.Application.Persistence;
using CityBuilder.Application.Players;
using CityBuilder.Application.Tests.Cities;
using CityBuilder.Domain.Ledger;
using CityBuilder.Domain.Metrics;
using CityBuilder.Domain.Players;
using CityBuilder.Simulation.Content;
using Microsoft.Extensions.Time.Testing;

namespace CityBuilder.Application.Tests.Players;

/// <summary>
/// Unit tests for <see cref="GuestAuth"/> (M1-12 Part A): secret validation, creating one player and starter city per install secret,
/// storing only the SHA-256 hash, idempotent repeat login, race handling, and issuing a refresh token.
/// </summary>
public sealed class GuestAuthTests
{
    /// <summary>A valid 43-character URL-safe install secret used by tests.</summary>
    private const string _validSecret = "abcdefghijklmnopqrstuvwxyz0123456789ABCDEFG";

    /// <summary>The sliding refresh lifetime used by tests.</summary>
    private static readonly TimeSpan _refreshLifetime = TimeSpan.FromDays(30);

    /// <summary>The test server clock.</summary>
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero));

    /// <summary>Valid install secrets (32 to 128 URL-safe ASCII characters) are accepted.</summary>
    /// <param name="secret">The candidate install secret.</param>
    [Theory]
    [InlineData("0123456789abcdef0123456789abcdef")]
    [InlineData("abcdefghijklmnopqrstuvwxyz0123456789_-ABCDEFG")]
    public void IsValidInstallSecret__validSecret_ReturnsTrue(string secret)
    {
        Assert.True(GuestAuth.IsValidInstallSecret(secret));
    }

    /// <summary>Null, short, overly long, or non-URL-safe secrets are refused.</summary>
    /// <param name="secret">The candidate install secret.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("too-short-secret")]
    [InlineData("0123456789abcdef0123456789abcde")]
    [InlineData("0123456789abcdef0123456789abcdef with space")]
    [InlineData("0123456789abcdef0123456789abcdef+slash/equals=")]
    public void IsValidInstallSecret_InvalidSecret_ReturnsFalse(string? secret)
    {
        Assert.False(GuestAuth.IsValidInstallSecret(secret));
    }

    /// <summary>A first guest login creates one player (with hashed secret only), a starter city, initial events, and a refresh token.</summary>
    [Fact]
    public async Task ExecuteAsync_NewInstallSecret_CreatesPlayerCityAndHashedRefreshToken()
    {
        var harness = new AuthHarness(_clock);

        GuestAuthResult result = (await harness.GuestAuth.ExecuteAsync(_validSecret, _refreshLifetime, TestContext.Current.CancellationToken))!;

        Assert.True(result.IsNewPlayer);
        Assert.NotEqual(Guid.Empty, result.PlayerId);
        Assert.True(RefreshSession.IsValidRefreshToken(result.RefreshToken));
        Assert.Equal(_clock.GetUtcNow().Add(_refreshLifetime), result.RefreshExpiresAt);

        Player stored = Assert.Single(harness.Players.Stored);
        Assert.Equal(result.PlayerId, stored.Id);
        Assert.Null(stored.DevName);
        Assert.Equal(SHA256.HashData(Encoding.UTF8.GetBytes(_validSecret)), stored.InstallSecretHash);

        Assert.Single(harness.NewCities.Added);
        Assert.NotEmpty(harness.Events.Added);

        RefreshToken storedToken = Assert.Single(harness.RefreshTokens.Stored);
        Assert.Equal(result.PlayerId, storedToken.PlayerId);
        Assert.Equal(SHA256.HashData(Encoding.UTF8.GetBytes(result.RefreshToken)), storedToken.TokenHash);
        Assert.False(storedToken.IsRevoked);
    }

    /// <summary>Repeating guest login with the same install secret returns the same player and creates no second city, while issuing a new refresh token.</summary>
    [Fact]
    public async Task ExecuteAsync_ExistingInstallSecret_ReturnsSamePlayerAndIssuesNewRefreshToken()
    {
        var harness = new AuthHarness(_clock);
        GuestAuthResult first = (await harness.GuestAuth.ExecuteAsync(_validSecret, _refreshLifetime, TestContext.Current.CancellationToken))!;

        GuestAuthResult second = (await harness.GuestAuth.ExecuteAsync(_validSecret, _refreshLifetime, TestContext.Current.CancellationToken))!;

        Assert.False(second.IsNewPlayer);
        Assert.Equal(first.PlayerId, second.PlayerId);
        Assert.NotEqual(first.RefreshToken, second.RefreshToken);
        Assert.Single(harness.Players.Stored);
        Assert.Single(harness.NewCities.Added);
        Assert.Equal(2, harness.RefreshTokens.Stored.Count);
    }

    /// <summary>When another request inserts the same install secret first, the loser catches the duplicate key and returns the winner's player.</summary>
    [Fact]
    public async Task ExecuteAsync_DuplicateKeyRace_ReturnsWinningPlayer()
    {
        var harness = new AuthHarness(_clock);
        var winnerId = Guid.CreateVersion7(_clock.GetUtcNow());
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(_validSecret));
        harness.UnitOfWork.SimulateRaceInsert = () =>
        {
            // Roll back the loser's uncommitted staged rows and leave only the winner's committed player.
            harness.Players.Stored.Clear();
            harness.RefreshTokens.Stored.Clear();
            harness.Players.Stored.Add(Player.CreateGuest(winnerId, hash));
        };

        GuestAuthResult result = (await harness.GuestAuth.ExecuteAsync(_validSecret, _refreshLifetime, TestContext.Current.CancellationToken))!;

        Assert.False(result.IsNewPlayer);
        Assert.Equal(winnerId, result.PlayerId);
        Assert.Single(harness.RefreshTokens.Stored);
    }

    /// <summary>An invalid install secret throws <see cref="ArgumentException"/> without touching persistence.</summary>
    [Fact]
    public async Task ExecuteAsync_InvalidSecret_ThrowsArgumentException()
    {
        var harness = new AuthHarness(_clock);

        await Assert.ThrowsAsync<ArgumentException>(
            () => harness.GuestAuth.ExecuteAsync("short", _refreshLifetime, TestContext.Current.CancellationToken));

        Assert.Empty(harness.Players.Stored);
        Assert.Empty(harness.RefreshTokens.Stored);
    }

    /// <summary>In-memory test harness for <see cref="GuestAuth"/> and <see cref="RefreshSession"/>.</summary>
    internal sealed class AuthHarness
    {
        /// <summary>Creates the harness with fakes wired to <paramref name="clock"/>.</summary>
        /// <param name="clock">The fake server clock.</param>
        public AuthHarness(FakeTimeProvider clock)
        {
            Players = new FakePlayerRepository();
            NewCities = new FakeNewCityRepository();
            RefreshTokens = new FakeRefreshTokenRepository();
            Events = new FakePlayerEventRepository();
            UnitOfWork = new FakeUnitOfWork();
            GuestAuth = new GuestAuth(Players, NewCities, RefreshTokens, UnitOfWork, new FakeContentProvider(), clock, Events);
            RefreshSession = new RefreshSession(RefreshTokens, UnitOfWork, clock);
        }

        /// <summary>The fake player repository.</summary>
        public FakePlayerRepository Players { get; }

        /// <summary>The fake new-city repository.</summary>
        public FakeNewCityRepository NewCities { get; }

        /// <summary>The fake refresh token repository.</summary>
        public FakeRefreshTokenRepository RefreshTokens { get; }

        /// <summary>The fake player event repository.</summary>
        public FakePlayerEventRepository Events { get; }

        /// <summary>The fake unit of work.</summary>
        public FakeUnitOfWork UnitOfWork { get; }

        /// <summary>The <see cref="GuestAuth"/> use case under test.</summary>
        public GuestAuth GuestAuth { get; }

        /// <summary>The <see cref="RefreshSession"/> use case under test.</summary>
        public RefreshSession RefreshSession { get; }
    }

    /// <summary>In-memory <see cref="IPlayerRepository"/> fake.</summary>
    internal sealed class FakePlayerRepository : IPlayerRepository
    {
        /// <summary>All stored players.</summary>
        public List<Player> Stored { get; } = [];

        /// <inheritdoc />
        public Task<Player?> FindByDevNameAsync(string devName, CancellationToken cancellationToken) =>
            Task.FromResult(Stored.SingleOrDefault(p => p.DevName == devName));

        /// <inheritdoc />
        public Task<Player?> FindByInstallSecretHashAsync(byte[] installSecretHash, CancellationToken cancellationToken) =>
            Task.FromResult(Stored.SingleOrDefault(p => p.InstallSecretHash is not null && p.InstallSecretHash.AsSpan().SequenceEqual(installSecretHash)));

        /// <inheritdoc />
        public Task<Player?> FindByIdAsync(Guid playerId, CancellationToken cancellationToken) =>
            Task.FromResult(Stored.SingleOrDefault(p => p.Id == playerId));

        /// <inheritdoc />
        public Task<Player?> FindByRecoveryCodeLookupAsync(byte[] recoveryCodeLookup, CancellationToken cancellationToken) =>
            Task.FromResult(Stored.SingleOrDefault(p => p.RecoveryCodeLookup is not null && p.RecoveryCodeLookup.AsSpan().SequenceEqual(recoveryCodeLookup)));

        /// <inheritdoc />
        public void Add(Player player) => Stored.Add(player);

        /// <inheritdoc />
        public Task SetRecoveryCodeAsync(Guid playerId, byte[] lookup, byte[] hash, byte[] salt, CancellationToken cancellationToken)
        {
            Replace(playerId, p => new Player(p.Id, p.DevName, p.InstallSecretHash, lookup, hash, salt, p.DeletionRequestedAt, p.DeletedAt));
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task TransferInstallSecretAndClearRecoveryAsync(Guid playerId, byte[] newInstallSecretHash, CancellationToken cancellationToken)
        {
            Replace(playerId, p => new Player(p.Id, p.DevName, newInstallSecretHash, null, null, null, p.DeletionRequestedAt, p.DeletedAt));
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task RequestDeletionAsync(Guid playerId, DateTimeOffset requestedAt, CancellationToken cancellationToken)
        {
            Replace(playerId, p => new Player(p.Id, p.DevName, p.InstallSecretHash, null, null, null, requestedAt, p.DeletedAt));
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task<int> PurgeExpiredDeletionsAsync(DateTimeOffset cutoff, DateTimeOffset purgedAt, CancellationToken cancellationToken)
        {
            int count = 0;
            for (int i = 0; i < Stored.Count; i++)
            {
                Player p = Stored[i];
                if (p.DeletionRequestedAt is { } req && req <= cutoff && p.DeletedAt is null)
                {
                    Stored[i] = new Player(p.Id, null, null, null, null, null, req, purgedAt);
                    count++;
                }
            }

            return Task.FromResult(count);
        }

        /// <summary>Replaces a stored player by id.</summary>
        /// <param name="playerId">The player's id.</param>
        /// <param name="update">Produces the replacement player.</param>
        private void Replace(Guid playerId, Func<Player, Player> update)
        {
            int idx = Stored.FindIndex(p => p.Id == playerId);
            if (idx >= 0)
            {
                Stored[idx] = update(Stored[idx]);
            }
        }
    }

    /// <summary>In-memory <see cref="INewCityRepository"/> fake.</summary>
    internal sealed class FakeNewCityRepository : INewCityRepository
    {
        /// <summary>All added cities.</summary>
        public List<CityAggregate> Added { get; } = [];

        /// <inheritdoc />
        public void Add(CityAggregate city, IReadOnlyList<LedgerEntry> startingGrant) => Added.Add(city);
    }

    /// <summary>In-memory <see cref="IRefreshTokenRepository"/> fake.</summary>
    internal sealed class FakeRefreshTokenRepository : IRefreshTokenRepository
    {
        /// <summary>All stored refresh tokens.</summary>
        public List<RefreshToken> Stored { get; } = [];

        /// <inheritdoc />
        public Task<RefreshToken?> FindByTokenHashForUpdateAsync(byte[] tokenHash, CancellationToken cancellationToken) =>
            Task.FromResult(Stored.SingleOrDefault(t => t.TokenHash.AsSpan().SequenceEqual(tokenHash)));

        /// <inheritdoc />
        public void Add(RefreshToken token) => Stored.Add(token);

        /// <inheritdoc />
        public Task MarkRevokedAsync(Guid tokenId, DateTimeOffset revokedAt, Guid? replacedById, CancellationToken cancellationToken)
        {
            int index = Stored.FindIndex(t => t.Id == tokenId);
            if (index >= 0)
            {
                RefreshToken current = Stored[index];
                Stored[index] = new RefreshToken(
                    current.Id, current.PlayerId, current.FamilyId, current.TokenHash, current.CreatedAt, current.ExpiresAt,
                    revokedAt, replacedById);
            }

            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task RevokeFamilyAsync(Guid familyId, DateTimeOffset revokedAt, CancellationToken cancellationToken)
        {
            for (int i = 0; i < Stored.Count; i++)
            {
                RefreshToken current = Stored[i];
                if (current.FamilyId == familyId && !current.IsRevoked)
                {
                    Stored[i] = new RefreshToken(
                        current.Id, current.PlayerId, current.FamilyId, current.TokenHash, current.CreatedAt, current.ExpiresAt,
                        revokedAt, current.ReplacedById);
                }
            }

            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task RevokeAllForPlayerAsync(Guid playerId, DateTimeOffset revokedAt, CancellationToken cancellationToken)
        {
            for (int i = 0; i < Stored.Count; i++)
            {
                RefreshToken current = Stored[i];
                if (current.PlayerId == playerId && !current.IsRevoked)
                {
                    Stored[i] = new RefreshToken(
                        current.Id, current.PlayerId, current.FamilyId, current.TokenHash, current.CreatedAt, current.ExpiresAt,
                        revokedAt, current.ReplacedById);
                }
            }

            return Task.CompletedTask;
        }
    }

    /// <summary>In-memory <see cref="IPlayerEventRepository"/> fake.</summary>
    internal sealed class FakePlayerEventRepository : IPlayerEventRepository
    {
        /// <summary>All recorded events.</summary>
        public List<PlayerEvent> Added { get; } = [];

        /// <inheritdoc />
        public void Add(IReadOnlyList<PlayerEvent> events) => Added.AddRange(events);
    }

    /// <summary>In-memory <see cref="IContentProvider"/> fake backed by <see cref="SettleFixture"/>.</summary>
    internal sealed class FakeContentProvider : IContentProvider
    {
        /// <inheritdoc />
        public GameContent Content => SettleFixture.Content;
    }

    /// <summary>In-memory <see cref="IUnitOfWork"/> fake with optional duplicate-key race simulation.</summary>
    internal sealed class FakeUnitOfWork : IUnitOfWork
    {
        /// <summary>When set, the first <see cref="SaveChangesAsync"/> runs this callback and throws <see cref="DuplicateKeyException"/>.</summary>
        public Action? SimulateRaceInsert { get; set; }

        /// <inheritdoc />
        public Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IUnitOfWorkTransaction>(new FakeTransaction());

        /// <inheritdoc />
        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            if (SimulateRaceInsert is { } race)
            {
                SimulateRaceInsert = null;
                race();
                throw new DuplicateKeyException("Simulated unique constraint race.", new InvalidOperationException());
            }

            return Task.CompletedTask;
        }

        /// <summary>No-op transaction fake.</summary>
        private sealed class FakeTransaction : IUnitOfWorkTransaction
        {
            /// <inheritdoc />
            public Task CommitAsync(CancellationToken cancellationToken) => Task.CompletedTask;

            /// <inheritdoc />
            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }
}
