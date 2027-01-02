using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using CityBuilder.Application.Cities;
using CityBuilder.Application.Persistence;
using CityBuilder.Application.Players;
using CityBuilder.Domain.Commands;
using CityBuilder.Domain.Ledger;
using CityBuilder.Domain.Players;
using CityBuilder.Infrastructure.Persistence;
using CityBuilder.IntegrationTests.Content;
using CityBuilder.IntegrationTests.Contracts;
using CityBuilder.IntegrationTests.Persistence;
using CityBuilder.IntegrationTests.Postgres;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using static CityBuilder.IntegrationTests.Persistence.DatabaseCities;

namespace CityBuilder.IntegrationTests.Operations;

/// <summary>Rehearses an Era I schema upgrade and restores the pre-upgrade backup into a clean database.</summary>
/// <param name="server">The disposable PostgreSQL container used by the run.</param>
/// <param name="output">The rehearsal output with the cutover state checksum.</param>
[Trait("Category", "Integration")]
public sealed class LegacyCityRestoreDatabaseTests(PostgresServer server, ITestOutputHelper output) : PostgresTest(server)
{
    /// <summary>Runs backup and restore on the same isolated PostgreSQL server as the test databases.</summary>
    private readonly PostgresServer _server = server;

    /// <summary>The schema immediately before founding-city persistence.</summary>
    private const string _previousMigration = "20261229093352_StaffedResearch";

    /// <summary>The legacy catalog registered alongside the opt-in catalog on the upgraded host.</summary>
    private const string _legacyVersion = "era1-15";

    /// <summary>The endpoint whose paid receipt must survive backup and replay.</summary>
    private const string _claimPath = "/api/v1/commands/claim-goal-reward";

    /// <summary>Legacy towns keep their exact state on upgrade and after a backup restore, including receipted work.</summary>
    [Fact]
    public async Task Rehearsal_LegacyCitiesKeepStateThroughUpgradeRetryAndRestore()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        using WebApplicationFactory<Program> legacy = Factory.WithWebHostBuilder(builder =>
            builder.UseSetting("Content:FilePath", ContentFiles.RealEra1ContentPath));
        Guid[] players = await SeedAsync(legacy);
        string claim = $$"""{"requestId":"{{Guid.NewGuid()}}","goalId":"c1_cottage"}""";
        ApiResponse originalReceipt = await ApiClient.PostAsync(legacy, _claimPath, players[2], claim);
        Assert.Equal(HttpStatusCode.OK, originalReceipt.Status);

        Factory.Clock.Advance(TimeSpan.FromSeconds(10));
        foreach (Guid player in players)
        {
            await SettleAsync(legacy, player);
        }

        string checkpoint = await DigestAsync(legacy, Database, players);
        output.WriteLine($"Legacy checkpoint SHA-256 {checkpoint}");
        await MigrateAsync(Database, _previousMigration);
        string backup = await _server.DumpAsync(Database);
        await using TestDatabase upgrade = await _server.CreateDatabaseAsync(migrated: false);
        await _server.RestoreAsync(backup, upgrade);
        await MigrateAsync(upgrade);
        using var upgradedFactory = new PostgresApiFactory(upgrade);
        using WebApplicationFactory<Program> upgraded = WithBothCatalogs(upgradedFactory);
        upgradedFactory.Clock.SetUtcNow(Factory.Clock.GetUtcNow());
        Assert.Equal(checkpoint, await DigestAsync(upgraded, upgrade, players));
        await CheckCitiesAsync(upgraded, players, ContentOf(legacy).Map!);

        ApiResponse restoredReceipt = await ApiClient.PostAsync(upgraded, _claimPath, players[2], claim);
        Assert.Equal(HttpStatusCode.OK, restoredReceipt.Status);
        Assert.Equal(originalReceipt.Body, restoredReceipt.Body);
        Assert.Equal(checkpoint, await DigestAsync(upgraded, upgrade, players));

        Guid interruptedId = Guid.NewGuid();
        await using (AsyncServiceScope scope = upgraded.Services.CreateAsyncScope())
        {
            ICityTransactionRunner transactions = scope.ServiceProvider.GetRequiredService<ICityTransactionRunner>();
            await Assert.ThrowsAsync<OperationCanceledException>(() => transactions.RunAsync<bool>(players[1], async (transaction, ct) =>
            {
                transaction.City.MarkSeen(upgradedFactory.Clock.GetUtcNow().ToUnixTimeSeconds() + 1);
                await transaction.SaveAsync([], new CommandReceipt(interruptedId, "rename-city", new byte[32], "{}"), ct);
                throw new OperationCanceledException("Synthetic interruption after save and before commit.");
            }, token));
        }

        Assert.Equal(checkpoint, await DigestAsync(upgraded, upgrade, players));
        string recovery = $$"""{"requestId":"{{interruptedId}}","name":"New Crossing"}""";
        ApiResponse accepted = await ApiClient.PostAsync(upgraded, "/api/v1/commands/rename-city", players[1], recovery);
        Assert.Equal(HttpStatusCode.OK, accepted.Status);
        string afterRetry = await DigestAsync(upgraded, upgrade, players);
        Assert.NotEqual(checkpoint, afterRetry);
        ApiResponse replayed = await ApiClient.PostAsync(upgraded, "/api/v1/commands/rename-city", players[1], recovery);
        Assert.Equal(accepted.Body, replayed.Body);
        Assert.Equal(afterRetry, await DigestAsync(upgraded, upgrade, players));

        await using TestDatabase restored = await _server.CreateDatabaseAsync(migrated: false);
        await _server.RestoreAsync(backup, restored);
        await using (CityBuilderDbContext db = restored.CreateContext())
        {
            Assert.Equal(_previousMigration, (await db.Database.GetAppliedMigrationsAsync(token)).Last());
        }

        // Bring the recovered copy forward again so the current EF model can read it.
        await MigrateAsync(restored);
        using var restoredFactory = new PostgresApiFactory(restored);
        using WebApplicationFactory<Program> recovered = WithBothCatalogs(restoredFactory);
        Assert.Equal(checkpoint, await DigestAsync(recovered, restored, players));
    }

    /// <summary>Runs a server that creates founding towns and reads older towns with their original catalog.</summary>
    private static WebApplicationFactory<Program> WithBothCatalogs(PostgresApiFactory factory) => factory.WithWebHostBuilder(builder => builder
        .UseSetting("Content:FilePath", Path.Combine(AppContext.BaseDirectory, "content", "era1-founding-content.json"))
        .UseSetting("Content:AdditionalFilePaths:0", ContentFiles.RealEra1ContentPath));

    /// <summary>Applies the requested schema to this test's disposable database.</summary>
    private static async Task MigrateAsync(TestDatabase database, string? target = null)
    {
        await using CityBuilderDbContext db = database.CreateContext();
        await db.GetService<IMigrator>().MigrateAsync(target, TestContext.Current.CancellationToken);
    }

    /// <summary>Seeds three legacy towns with states that require care during a rules migration.</summary>
    private async Task<Guid[]> SeedAsync(WebApplicationFactory<Program> host)
    {
        GameContent content = ContentOf(host);
        MapDefinition map = content.Map!;
        var ground = HallGround(map).ToArray();
        Building[] houses = ground.Take(10).Select((tile, index) => Idle(index + 1, "house", tile)).ToArray();
        var packed = new CityState(100, 1, 11, 900, houses, [], null,
            roads: ground.Skip(10).Select(tile => new RoadTile(tile.X, tile.Y, 1)));

        var logs = new ItemId("logs");
        Building[] workingBuildings =
        [
            Idle(1, "house", ground[0]),
            Idle(2, "house", ground[1]),
            Idle(3, "warehouse", ground[2], store: [new(logs, 100)]),
            Idle(4, "scriptorium", ground[3], 6),
            Idle(5, "courier_station", ground[4], 1),
            new(6, new BuildingTypeId("house"), ground[5].X, ground[5].Y, 1, 0, BuildingPhase.Constructing, 50, 180, 0, 0, 0, 0),
            new(7, new BuildingTypeId("house"), ground[6].X, ground[6].Y, 1, 0, BuildingPhase.Queued, 0, null, 0, 0, 0, 0, queuedOrder: 1),
            new(8, new BuildingTypeId("house"), ground[7].X, ground[7].Y, 1, 0, BuildingPhase.Constructing, 50, 190, 0, 0, 0, 0),
        ];
        Amount all = Amount.Preset(new AmountPresetId("all"));
        var route = new Route(5, 1, [new RouteStop(3, [new RouteAction(RouteActionKind.Take, logs, all)]),
            new RouteStop(5, [new RouteAction(RouteActionKind.Put, logs, all)])]);
        var staffed = new ActiveResearch(new ResearchId("sharp_axes"), 90, 190, null, new ResearchWork(90, 600, 600, 6));
        var working = new CityState(100, 1, 9, 650, workingBuildings, [], staffed,
            couriers: [new Courier(5, 1, CourierState.Walking, 2, 95, 140, 400, [new CourierLoad(logs, 3, 5)], walkFromId: 3)],
            routes: [route], nextQueuedOrder: 2);

        var charter = new ResearchId("town_charter");
        var named = new GoalId("c1_name_town");
        var cottage = new GoalId("c1_cottage");
        var chartered = new CityState(100, 1, 3, 1_000, [Idle(1, "town_hall", ground[0]), Idle(2, "house", ground[1])], [charter], null,
            chronicle: new ChronicleState(1, [new GoalRecord(named, 20, 40), new GoalRecord(cottage, 30, null)], [], [], 0, 0, true),
            townName: "Charter Town");

        return
        [
            await StoreLegacyAsync(host, content, "packed_town", packed, []),
            await StoreLegacyAsync(host, content, "busy_town", working, []),
            await StoreLegacyAsync(host, content, "chartered_town", chartered, [new(charter, 80)]),
        ];
    }

    /// <summary>Enumerates all grass tiles open to a town without land research.</summary>
    private static IEnumerable<(int X, int Y)> HallGround(MapDefinition map) =>
        from y in Enumerable.Range(0, map.Height)
        from x in Enumerable.Range(0, map.Width)
        where map.AreaAt(x, y) == map.StartArea && map.TerrainAt(x, y) == Terrain.Grass
        select (x, y);

    /// <summary>Creates a built legacy building at a known open tile.</summary>
    private static Building Idle(int id, string type, (int X, int Y) tile, int workers = 0, KeyValuePair<ItemId, long>[]? store = null) =>
        new(id, new BuildingTypeId(type), tile.X, tile.Y, 1, workers, BuildingPhase.Idle, 0, null, 0, 0, 0, 0, store);

    /// <summary>Stores an isolated synthetic city with a reconciled starting ledger.</summary>
    private async Task<Guid> StoreLegacyAsync(WebApplicationFactory<Program> host, GameContent content, string name, CityState state,
        KeyValuePair<ResearchId, long>[] completed)
    {
        Guid player = Guid.NewGuid();
        var city = new CityAggregate(Guid.NewGuid(), player, state, completed, Factory.Clock.GetUtcNow().ToUnixTimeSeconds(), 0, _legacyVersion);
        IReadOnlyList<LedgerEntry> opening = CityQueries.Totals(state, content).Where(total => total.Quantity > 0)
            .Select(total => new LedgerEntry(total.Item, total.Quantity, total.Quantity, LedgerReason.StartingGrant)).ToArray();
        await using AsyncServiceScope scope = host.Services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<IPlayerRepository>().Add(new Player(player, name));
        scope.ServiceProvider.GetRequiredService<ICityRepository>().Save(city, opening, receipt: null);
        await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(TestContext.Current.CancellationToken);
        return player;
    }

    /// <summary>Asserts that fixture boundary cases survived and the host serves their legacy catalog.</summary>
    private static async Task CheckCitiesAsync(WebApplicationFactory<Program> host, Guid[] players, MapDefinition map)
    {
        foreach (Guid player in players)
        {
            ApiResponse catalog = await ApiClient.GetAsync(host, "/api/v1/content", player);
            Assert.Equal(HttpStatusCode.OK, catalog.Status);
            Assert.Equal(_legacyVersion, (string?)catalog.Json()["contentVersion"]);
            ApiResponse snapshot = await ApiClient.GetAsync(host, "/api/v1/city", player);
            Assert.Equal(HttpStatusCode.OK, snapshot.Status);
            Assert.Equal(_legacyVersion, (string?)snapshot.Json()["contentVersion"]);
        }

        CityState packed = (await LoadAsync(host, players[0])).State;
        Assert.Equal(10, packed.Buildings.Count);
        Assert.All(packed.Buildings, building => Assert.Equal("house", building.TypeId.Value));
        Assert.All(HallGround(map), tile => Assert.True(packed.TryGetBuildingAt(tile.X, tile.Y, out _) || packed.TryGetRoad(tile.X, tile.Y, out _)));
        CityState working = (await LoadAsync(host, players[1])).State;
        Assert.Equal(100, working.Buildings[2].GetStock(new ItemId("logs")));
        Assert.Equal(6, working.ActiveResearch!.Work!.Workers);
        Assert.Equal(1, CityQueries.QueuedOrders(working));
        Assert.Equal(5, Assert.Single(working.Couriers).Carried);
        CityState chartered = (await LoadAsync(host, players[2])).State;
        Assert.True(chartered.HasCompletedResearch(new ResearchId("town_charter")));
        Assert.Equal(40, Assert.Single(chartered.Chronicle.Goals, goal => goal.Id.Value == "c1_name_town").ClaimedAt);
        Assert.Equal(100, Assert.Single(chartered.Chronicle.Goals, goal => goal.Id.Value == "c1_cottage").ClaimedAt);
    }

    /// <summary>Hashes exact state values, research work, ledger entries, command receipts and committed events in deterministic order.</summary>
    private static async Task<string> DigestAsync(WebApplicationFactory<Program> host, TestDatabase database, Guid[] players)
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        var states = new List<string>();
        foreach (Guid player in players)
        {
            CityAggregate city = await LoadAsync(host, player);
            ResearchWork? work = city.State.ActiveResearch?.Work;
            states.Add(SampleCities.Describe(city) + FormattableString.Invariant(
                $"\nresearch work {work?.Total}/{work?.Remaining}+{work?.RemainingFraction}@{work?.SegmentStartedAt} w{work?.Workers} speed {work?.SpeedPermille}"));
        }

        await using CityBuilderDbContext db = database.CreateContext();
        byte[] snapshot = JsonSerializer.SerializeToUtf8Bytes(new
        {
            States = states,
            Ledger = await db.LedgerEntries.AsNoTracking().OrderBy(row => row.Id).ToListAsync(token),
            Receipts = await db.CommandReceipts.AsNoTracking().OrderBy(row => row.PlayerId).ThenBy(row => row.RequestId).ToListAsync(token),
            Events = await db.PlayerEvents.AsNoTracking().OrderBy(row => row.Id).ToListAsync(token),
        });
        return Convert.ToHexString(SHA256.HashData(snapshot));
    }
}
