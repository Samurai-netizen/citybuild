using CityBuilder.Application.Cities;
using CityBuilder.Domain.Players;
using CityBuilder.Infrastructure.Persistence;
using CityBuilder.Infrastructure.Persistence.Rows;
using CityBuilder.IntegrationTests.Postgres;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Settlement;
using CityBuilder.Simulation.State;
using Microsoft.EntityFrameworkCore;
using static CityBuilder.IntegrationTests.Persistence.DatabaseCities;

namespace CityBuilder.IntegrationTests.Commands;

/// <summary>
/// Cities built by hand on the server's real content and stored in PostgreSQL, for the command tests that need states the commands can't
/// reach yet over HTTP (a producing trading post, a store at its limit, a staffed level-2 woodcutter), and the text views of the stored rows
/// those tests compare. Shared by <c>UpgradeBuildingDatabaseTests</c> (M0-31) and the assign-workers tests (M0-32). The numbers in the
/// builders' comments are the real content's (<c>server/content/mvp-content.json</c>).
/// </summary>
internal static class HandBuiltCities
{
    /// <summary>
    /// The map column of the hand-built town's column 0 (M1-03): the town is a block of open grass in the Era I map's start area, from
    /// (<see cref="Left"/>, <see cref="Top"/>), and each builder's <c>x</c> and row count from there.
    /// </summary>
    public const int Left = 4;

    /// <summary>The map row of the hand-built town's row 0 (<see cref="Left"/>).</summary>
    public const int Top = 4;

    /// <summary>
    /// Stores a new player with a city at clock 0 on the server's content, era 1, no research, last settled at
    /// <see cref="PostgresApiFactory.Start"/>. The zero-length advance a command ends with runs first, so the stored city is canonical and a
    /// request with no time elapsed saves nothing of its own.
    /// </summary>
    /// <param name="factory">The server on the test's database.</param>
    /// <param name="name">The player's dev name.</param>
    /// <param name="coins">The coins in the purse; goods are in the buildings' stores (CR-0008).</param>
    /// <param name="buildings">The buildings, with ids from 1 up; queued ones (CR-0013) with orders from 1 up.</param>
    /// <returns>The player and their city.</returns>
    public static Task<(Guid Player, Guid City)> StoreCityAsync(PostgresApiFactory factory, string name, long coins, params Building[] buildings) =>
        StoreCityWithRoadsAsync(factory, name, coins, [], buildings);

    /// <summary>Stores a new player with a city as <see cref="StoreCityAsync"/> does, with research already completed (M1-02).</summary>
    /// <param name="factory">The server on the test's database.</param>
    /// <param name="name">The player's dev name.</param>
    /// <param name="coins">The coins in the purse; goods are in the buildings' stores (CR-0008).</param>
    /// <param name="completedResearch">The ids of the completed research.</param>
    /// <param name="buildings">The buildings, with ids from 1 up; queued ones (CR-0013) with orders from 1 up.</param>
    /// <returns>The player and their city.</returns>
    public static Task<(Guid Player, Guid City)> StoreResearchedCityAsync(
        PostgresApiFactory factory, string name, long coins, string[] completedResearch, params Building[] buildings) =>
        StoreHandBuiltAsync(factory, name, coins, [], completedResearch, buildings);

    /// <summary>
    /// Stores a new player with a city as <see cref="StoreCityAsync"/> does, with roads on tiles no building stands on (CR-0008).
    /// </summary>
    /// <param name="factory">The server on the test's database.</param>
    /// <param name="name">The player's dev name.</param>
    /// <param name="coins">The coins in the purse; goods are in the buildings' stores (CR-0008).</param>
    /// <param name="roads">The roads.</param>
    /// <param name="buildings">The buildings, with ids from 1 up; queued ones (CR-0013) with orders from 1 up.</param>
    /// <returns>The player and their city.</returns>
    public static Task<(Guid Player, Guid City)> StoreCityWithRoadsAsync(
        PostgresApiFactory factory, string name, long coins, RoadTile[] roads, params Building[] buildings) =>
        StoreHandBuiltAsync(factory, name, coins, roads, [], buildings);

    /// <summary>Stores a new player with a city of the roads, the completed research and the buildings, as <see cref="StoreCityAsync"/> does.</summary>
    /// <param name="factory">The server on the test's database.</param>
    /// <param name="name">The player's dev name.</param>
    /// <param name="coins">The coins in the purse.</param>
    /// <param name="roads">The roads.</param>
    /// <param name="completedResearch">The ids of the completed research.</param>
    /// <param name="buildings">The buildings.</param>
    /// <returns>The player and their city.</returns>
    public static async Task<(Guid Player, Guid City)> StoreHandBuiltAsync(
        PostgresApiFactory factory, string name, long coins, RoadTile[] roads, string[] completedResearch, Building[] buildings)
    {
        GameContent content = ContentOf(factory);
        var state = new CityState(
            0,
            era: 1,
            nextBuildingId: buildings.Length + 1,
            purse: coins,
            buildings,
            completedResearch.Select(id => new ResearchId(id)),
            activeResearch: null,
            roads,
            nextQueuedOrder: buildings.Select(building => building.QueuedOrder).DefaultIfEmpty(0).Max() + 1);
        Simulator.Advance(state, content, 0);
        (Guid player, Guid city) = (Guid.NewGuid(), Guid.NewGuid());
        var aggregate = new CityAggregate(
            city, player, state, state.CompletedResearch.Select(id => new KeyValuePair<ResearchId, long>(id, 0)), PostgresApiFactory.Start.ToUnixTimeSeconds(), 0, content.ContentVersion);
        await StoreAsync(factory, new Player(player, name), aggregate);
        return (player, city);
    }

    /// <summary>Seeds a queue from before resident-only dispatch using the database's delivery line schema.</summary>
    public static async Task SeedLegacyDeliveriesAsync(TestDatabase database, Guid city, int sourceId, int targetId, params long[] quantities)
    {
        await using CityBuilderDbContext db = database.CreateContext();
        CancellationToken token = TestContext.Current.CancellationToken;
        CityRow row = await db.Cities.SingleAsync(entry => entry.Id == city, token);
        db.CityDeliveryLines.AddRange(quantities.Select((quantity, index) => new CityDeliveryLineRow
        {
            CityId = city,
            StationId = 4,
            Slot = 1,
            LineId = index + 1,
            SourceId = sourceId,
            TargetId = targetId,
            ItemId = "logs",
            Quantity = quantity,
        }));
        row.NextLineId = quantities.Length + 1;
        await db.SaveChangesAsync(token);
    }

    /// <summary>
    /// Stores a city built by hand (<see cref="StoreCityAsync"/>) with a <c>STARTING_GRANT</c> ledger row for each of its stored totals, as
    /// the first rows of its ledger, so the auditor can audit it like a city a login created (M0-B decision 7). Shared by <c>RaceTests</c>
    /// and <c>ClaimGoalRewardDatabaseTests</c> (M1-04).
    /// </summary>
    /// <param name="factory">The server on the test's database.</param>
    /// <param name="database">The test's database.</param>
    /// <param name="coins">The coins in the purse.</param>
    /// <param name="buildings">The buildings, with ids from 1 up.</param>
    /// <returns>The player and their city.</returns>
    public static async Task<(Guid Player, Guid City)> StoreAuditedCityAsync(
        PostgresApiFactory factory, TestDatabase database, long coins, params Building[] buildings)
    {
        (Guid player, Guid city) = await StoreCityAsync(factory, "racer", coins, buildings);
        await GrantStoredTotalsAsync(database, city);
        return (player, city);
    }

    /// <summary>
    /// Stores <see cref="Contracts.OrderCity"/> (M1-05) for a new player, last settled at <see cref="PostgresApiFactory.Start"/>, with a
    /// <c>STARTING_GRANT</c> ledger row for each of its stored totals as <see cref="StoreAuditedCityAsync"/> does. An open board is made
    /// canonical first (the zero-length advance a command ends with); a closed one is stored as the migration leaves a city with a Trading
    /// Post, so the next settle opens it.
    /// </summary>
    /// <param name="factory">The server on the test's database.</param>
    /// <param name="database">The test's database.</param>
    /// <param name="name">The player's dev name.</param>
    /// <param name="store">The Trading Post's goods (<see cref="Contracts.OrderCity.Create"/>'s default when null).</param>
    /// <param name="paused">Whether the Trading Post is paused.</param>
    /// <param name="open">Whether the board is open (its orders and caravan) or closed (nothing on it yet).</param>
    /// <returns>The player and their city.</returns>
    public static async Task<(Guid Player, Guid City)> StoreOrderCityAsync(
        PostgresApiFactory factory, TestDatabase database, string name = "trader", (string Item, long Quantity)[]? store = null, bool paused = false, bool open = true)
    {
        GameContent content = ContentOf(factory);
        (Guid player, Guid city) = (Guid.NewGuid(), Guid.NewGuid());
        CityAggregate aggregate = Contracts.OrderCity.Create(city, player, PostgresApiFactory.Start, content.ContentVersion, store, paused, open: open);
        if (open)
        {
            Simulator.Advance(aggregate.State, content, 0);
        }

        await StoreAsync(factory, new Player(player, name), aggregate);
        await GrantStoredTotalsAsync(database, city);
        return (player, city);
    }

    /// <summary>
    /// Writes a <c>STARTING_GRANT</c> ledger row for each of the stored city's positive totals, as the first rows of its ledger, so the
    /// auditor can audit it like a city a login created (M0-B decision 7).
    /// </summary>
    /// <param name="database">The test's database.</param>
    /// <param name="city">The stored city.</param>
    /// <returns>A task that completes when the rows are written.</returns>
    private static async Task GrantStoredTotalsAsync(TestDatabase database, Guid city)
    {
        Dictionary<string, long> totals = await StoredTotalsAsync(database, city, new ItemId("coins"));
        await using CityBuilderDbContext db = database.CreateContext();
        db.LedgerEntries.AddRange(totals.Where(total => total.Value > 0).OrderBy(total => total.Key, StringComparer.Ordinal).Select(total => new LedgerEntryRow
        {
            CityId = city,
            ItemId = total.Key,
            Delta = total.Value,
            BalanceAfter = total.Value,
            Reason = "STARTING_GRANT",
            CreatedAt = PostgresApiFactory.Start,
        }));
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>A completed, idle house (4 workers at level 1, 6 at level 2) on row 0.</summary>
    /// <param name="id">Its id.</param>
    /// <param name="level">Its level.</param>
    /// <param name="x">Its column.</param>
    /// <returns>The building.</returns>
    public static Building House(int id, int level = 1, int x = 0) =>
        new(id, new BuildingTypeId("house"), Left + x, Top, level, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0);

    /// <summary>A house waiting in the builder queue as order <paramref name="order"/> (CR-0013) on row 2: level 1, no workers, no timer.</summary>
    /// <param name="id">Its id.</param>
    /// <param name="order">Its place in the queue, from 1.</param>
    /// <param name="x">Its column.</param>
    /// <returns>The building.</returns>
    public static Building QueuedHouse(int id, int order, int x = 0) =>
        new(id, new BuildingTypeId("house"), Left + x, Top + 2, 1, 0, BuildingPhase.Queued, 0, null, 0, 0, 0, 0, queuedOrder: order);

    /// <summary>
    /// A woodcutter on row 1 (60 labor a log at both levels; max workers 2 at level 1, 4 at level 2): <c>Constructing</c> from 0 to its 60
    /// seconds, <c>Upgrading</c> from 0 to level 2's 120 seconds, <c>Idle</c>, or <c>Producing</c> a cycle of 60 labor since clock 0 with its
    /// workers.
    /// </summary>
    /// <param name="id">Its id.</param>
    /// <param name="phase">Its phase.</param>
    /// <param name="workers">Its workers (0 while constructing).</param>
    /// <param name="x">Its column.</param>
    /// <param name="level">Its level (1 while constructing or upgrading).</param>
    /// <returns>The building.</returns>
    /// <param name="logs">The logs in its store (a store of 40 at level 1, 80 at level 2).</param>
    public static Building Woodcutter(int id, BuildingPhase phase, int workers, int x = 1, int level = 1, long logs = 0) => phase switch
    {
        BuildingPhase.Constructing => new(id, new BuildingTypeId("woodcutter"), Left + x, Top + 1, 1, 0, phase, 0, 60, 0, 0, 0, 0, Goods(("logs", logs))),
        BuildingPhase.Upgrading => new(id, new BuildingTypeId("woodcutter"), Left + x, Top + 1, 1, workers, phase, 0, 120, 2, 0, 0, 0, Goods(("logs", logs))),
        BuildingPhase.Producing => new(id, new BuildingTypeId("woodcutter"), Left + x, Top + 1, level, workers, phase, 0, 60 / workers, 0, 60, 60, 0, Goods(("logs", logs))),
        _ => new(id, new BuildingTypeId("woodcutter"), Left + x, Top + 1, level, workers, phase, 0, null, 0, 0, 0, 0, Goods(("logs", logs))),
    };

    /// <summary>
    /// A level-1 sawmill at the town's (1,2) producing since clock 0 with 2 workers: 180 labor, ends at 90; its 2 logs are in the cycle, and its store
    /// (40 logs, 20 planks at level 1) holds <paramref name="logs"/> more.
    /// </summary>
    /// <param name="id">Its id.</param>
    /// <param name="logs">The logs in its store.</param>
    /// <returns>The building.</returns>
    public static Building Sawmill(int id, long logs = 0) =>
        new(id, new BuildingTypeId("sawmill"), Left + 1, Top + 2, 1, 2, BuildingPhase.Producing, 0, 90, 0, 180, 180, 0, Goods(("logs", logs)));

    /// <summary>
    /// A level-1 trading post at the town's (1,2) producing since clock 0 with 2 workers: 120 labor, ends at 60; its 2 planks are in the cycle, and its
    /// store (40 planks at level 1) holds <paramref name="planks"/> more.
    /// </summary>
    /// <param name="id">Its id.</param>
    /// <param name="planks">The planks in its store.</param>
    /// <returns>The building.</returns>
    public static Building TradingPost(int id, long planks = 0) =>
        new(id, new BuildingTypeId("trading_post"), Left + 1, Top + 2, 1, 2, BuildingPhase.Producing, 0, 60, 0, 120, 120, 0, Goods(("planks", planks)));

    /// <summary>A completed scriptorium (the science building, research happens there) on row 3.</summary>
    /// <param name="id">Its id.</param>
    /// <param name="x">Its column.</param>
    /// <returns>The building.</returns>
    public static Building Scriptorium(int id, int x = 0) =>
        new(id, new BuildingTypeId("scriptorium"), Left + x, Top + 3, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0);

    /// <summary>A completed warehouse on row 3 (100 logs and 100 planks at level 1) holding the given goods.</summary>
    /// <param name="id">Its id.</param>
    /// <param name="logs">The logs in its store.</param>
    /// <param name="planks">The planks in its store.</param>
    /// <param name="x">Its column.</param>
    /// <returns>The building.</returns>
    public static Building Warehouse(int id, long logs, long planks, int x = 1) =>
        new(id, new BuildingTypeId("warehouse"), Left + x, Top + 3, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0, Goods(("logs", logs), ("planks", planks)));

    /// <summary>A completed courier station on row 3 without workers (2 couriers carrying 10 at level 1; CR-0008-T1 part G).</summary>
    /// <param name="id">Its id.</param>
    /// <param name="x">Its column.</param>
    /// <returns>The building.</returns>
    public static Building CourierStation(int id, int x = 3) =>
        new(id, new BuildingTypeId("courier_station"), Left + x, Top + 3, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0);

    /// <summary>Goods as the engine's pairs, leaving out those at 0 (a store or a project's needs).</summary>
    /// <param name="goods">The goods and quantities.</param>
    /// <returns>The pairs above 0.</returns>
    public static KeyValuePair<ItemId, long>[] Goods(params (string Item, long Quantity)[] goods) =>
        [.. goods.Where(good => good.Quantity > 0).Select(good => new KeyValuePair<ItemId, long>(new ItemId(good.Item), good.Quantity))];

    /// <summary>A ledger row as text: item, delta, balance, reason, reference type and id.</summary>
    /// <param name="row">The row.</param>
    /// <returns>For example <c>coins -150 850 COST_UPGRADE command …</c>.</returns>
    public static string Line(LedgerEntryRow row) => $"{row.ItemId} {row.Delta} {row.BalanceAfter} {row.Reason} {row.RefType} {row.RefId}";

    /// <summary>A stored building row as text, read by a context of the test's own.</summary>
    /// <param name="database">The test's database.</param>
    /// <param name="city">The city.</param>
    /// <param name="buildingId">The building.</param>
    /// <returns>For example <c>2 woodcutter L1 Upgrading 0-120 target 2 workers 0</c>.</returns>
    public static async Task<string> BuildingAsync(TestDatabase database, Guid city, int buildingId)
    {
        await using CityBuilderDbContext db = database.CreateContext();
        CityBuildingRow row = await db.CityBuildings.AsNoTracking()
            .SingleAsync(building => building.CityId == city && building.BuildingId == buildingId, TestContext.Current.CancellationToken);
        return $"{row.BuildingId} {row.TypeId} L{row.Level} {row.Phase} {row.PhaseStartedAt}-{row.PhaseEndsAt} target {row.TargetLevel ?? 0} workers {row.AssignedWorkers}";
    }

    /// <summary>
    /// A city's stored totals above 0 as text in ordinal item order (<see cref="Persistence.DatabaseCities.StoredTotalsAsync"/>: the purse for coins, the
    /// stores and loads for goods), read by a context of the test's own.
    /// </summary>
    /// <param name="database">The test's database.</param>
    /// <param name="city">The city.</param>
    /// <returns>For example <c>coins 850, logs 100, planks 30</c>.</returns>
    public static async Task<string> StockAsync(TestDatabase database, Guid city)
    {
        Dictionary<string, long> totals = await StoredTotalsAsync(database, city, new ItemId("coins"));
        return string.Join(", ", totals.Where(total => total.Value > 0).OrderBy(total => total.Key, StringComparer.Ordinal)
            .Select(total => $"{total.Key} {total.Value}"));
    }
}
