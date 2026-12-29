using CityBuilder.Application.Cities;
using CityBuilder.Application.Persistence;
using CityBuilder.Domain.Players;
using CityBuilder.Infrastructure.Persistence;
using CityBuilder.Infrastructure.Persistence.Rows;
using CityBuilder.IntegrationTests.Postgres;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static CityBuilder.IntegrationTests.Persistence.DatabaseCities;

namespace CityBuilder.IntegrationTests.Persistence;

/// <summary>Verifies skipped city state, ledger and idempotency together on PostgreSQL.</summary>
/// <param name="server">The run's PostgreSQL server.</param>
[Trait("Category", "Integration")]
public sealed class OfflineTimeSkipDatabaseTests(PostgresServer server) : PostgresTest(server)
{
    /// <summary>A skip completes research, saves one version, and rolls back a replay targeting a newly mapped city.</summary>
    [Fact]
    public async Task Skip_PersistsOfflineTimeAndRollsBackCrossCityReplay()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        Guid player = Guid.NewGuid();
        Guid city = Guid.NewGuid();
        Guid other = Guid.NewGuid();
        Guid otherCity = Guid.NewGuid();
        Guid request = Guid.NewGuid();
        long start = PostgresApiFactory.Start.ToUnixTimeSeconds();
        await StoreAsync(Factory, new Player(player, "skipdev"), WithFrameSawRunning(ContentOf(Factory), city, player, start));
        await StoreAsync(Factory, new Player(other, "skipdev2"), WithFrameSawRunning(ContentOf(Factory), otherCity, other, start));
        await using CityBuilderDbContext database = Database.CreateContext();
        await database.Database.ExecuteSqlRawAsync("""
            CREATE UNIQUE INDEX ux_telegram_skip_request ON command_receipts (request_id)
            WHERE command_type = 'dev.telegram.offline-skip'
            """, token);
        Factory.Clock.Advance(TimeSpan.FromSeconds(15));

        long advanced = await SkipAsync(player, request, token);
        Assert.Equal(3615, advanced);
        Assert.Equal(advanced, await SkipAsync(player, request, token));
        await Assert.ThrowsAsync<DuplicateKeyException>(() => SkipAsync(other, request, token));

        CityRow stored = await database.Cities.AsNoTracking().SingleAsync(row => row.Id == city, token);
        Assert.Equal((3615L, start + 15, start, 2L), (stored.ClockSeconds, stored.LastSettledUnix, stored.LastSeenUnix, stored.StateVersion));
        CityRow unaffected = await database.Cities.AsNoTracking().SingleAsync(row => row.Id == otherCity, token);
        Assert.Equal((0L, start, 1L), (unaffected.ClockSeconds, unaffected.LastSettledUnix, unaffected.StateVersion));
        Assert.True(await database.CityResearch.AnyAsync(row => row.CityId == city && row.ResearchId == FrameSaw.Value && row.CompletedAt == 3600, token));
        Assert.Single(await database.Set<CommandReceiptRow>().Where(row => row.RequestId == request).ToListAsync(token));
        Assert.Contains(await LedgerAsync(Database, city), row => row.RefId == request.ToString());
        Assert.Empty(await LedgerAsync(Database, otherCity));

        Factory.Clock.Advance(TimeSpan.FromSeconds(20));
        SettleCityResult settled = await SettleAsync(Factory, player);
        Assert.Equal(20, settled.Settlement.ElapsedSeconds);
        Assert.Equal(3635, settled.City.State.Clock);
    }

    /// <summary>Concurrent retries and a regular request settle each real and simulated second exactly once.</summary>
    [Fact]
    public async Task Skip_SerializesWithRegularSettlementAndSameCityReplay()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        Guid player = Guid.NewGuid();
        Guid city = Guid.NewGuid();
        Guid request = Guid.NewGuid();
        long start = PostgresApiFactory.Start.ToUnixTimeSeconds();
        await StoreAsync(Factory, new Player(player, "skiprace"), Starter(ContentOf(Factory), city, player, start));
        Factory.Clock.Advance(TimeSpan.FromSeconds(15));

        Task<SettleCityResult> ordinary = SettleAsync(Factory, player);
        Task<long> first = SkipAsync(player, request, token);
        Task<long> second = SkipAsync(player, request, token);
        await Task.WhenAll(ordinary, first, second);

        Assert.Equal(3615, await first);
        Assert.Equal(3615, await second);
        await using CityBuilderDbContext database = Database.CreateContext();
        CityRow stored = await database.Cities.AsNoTracking().SingleAsync(row => row.Id == city, token);
        Assert.Equal((3615L, start + 15), (stored.ClockSeconds, stored.LastSettledUnix));
        Assert.Single(await database.Set<CommandReceiptRow>().Where(row => row.RequestId == request).ToListAsync(token));
    }

    /// <summary>Invokes the tool's application service without registering a player endpoint.</summary>
    private async Task<long> SkipAsync(Guid player, Guid request, CancellationToken token)
    {
        await using AsyncServiceScope scope = Factory.Services.CreateAsyncScope();
        OfflineTimeSkip skip = ActivatorUtilities.CreateInstance<OfflineTimeSkip>(scope.ServiceProvider);
        return await skip.ExecuteAsync(player, request, 3600, token);
    }
}
