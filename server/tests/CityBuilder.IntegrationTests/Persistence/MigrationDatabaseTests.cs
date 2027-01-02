using CityBuilder.Application.Cities;
using CityBuilder.Infrastructure.Content;
using CityBuilder.Infrastructure.Persistence;
using CityBuilder.IntegrationTests.Content;
using CityBuilder.IntegrationTests.Postgres;
using CityBuilder.Simulation;
using CityBuilder.Simulation.State;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Hosting;

namespace CityBuilder.IntegrationTests.Persistence;

/// <summary>
/// The committed migrations on a real, empty PostgreSQL database: the server in Development migrates it at startup and the schema of
/// <c>06</c> is there afterwards; a later migration keeps the rows stored under an earlier one (<see cref="MigrationTests"/> checks the migrations against the model without a database).
/// </summary>
/// <param name="server">The run's PostgreSQL server.</param>
[Trait("Category", "Integration")]
public sealed class MigrationDatabaseTests(PostgresServer server) : PostgresTest(server, migrated: false)
{
    /// <summary>
    /// The last migration before M1-03's reset (<c>MapRoadKindAndReset</c> deletes every player): a test that keeps data across a migration
    /// migrates only up to it (<c>docs/how-to/add-migration.md</c>).
    /// </summary>
    private const string _beforeMapReset = "20261123215944_AddBuilderQueue";

    /// <summary>The tables of the M0 schema (<c>06</c>) and EF's migration history, by name.</summary>
    private static readonly string[] _tables =
    [
        "__EFMigrationsHistory", "cities", "city_buildings", "city_chronicle_counters", "city_courier_loads", "city_couriers", "city_decorations",
        "city_delivery_lines", "city_goals", "city_order_goods", "city_orders", "city_placed_decorations", "city_project_needs", "city_research", "city_research_needs", "city_roads",
        "city_route_actions", "city_stores", "city_trips", "client_error_reports", "command_receipts", "ledger_entries", "player_events", "players", "refresh_tokens",
    ];

    /// <summary>
    /// In Development with the startup migration on, the server applies every committed migration to an empty database before it serves:
    /// all of them are recorded as applied, none is pending, and the tables of <c>06</c> exist.
    /// </summary>
    [Fact]
    public async Task Start_EmptyDatabaseInDevelopment_AppliesEveryMigration()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using WebApplicationFactory<Program> migrating = Factory.WithWebHostBuilder(host => host
            .UseEnvironment(Environments.Development)
            .UseSetting("Database:ApplyMigrationsAtStartup", "true"));

        _ = migrating.Services;

        await using CityBuilderDbContext db = Database.CreateContext();
        Assert.Equal(db.Database.GetMigrations(), await db.Database.GetAppliedMigrationsAsync(cancellationToken));
        Assert.Empty(await db.Database.GetPendingMigrationsAsync(cancellationToken));
        List<string> tables = await db.Database
            .SqlQueryRaw<string>("SELECT table_name::text AS \"Value\" FROM information_schema.tables WHERE table_schema = 'public'")
            .ToListAsync(cancellationToken);
        Assert.Equal(_tables, tables.Order(StringComparer.Ordinal));
    }

    /// <summary>A Trading Post and a held card survive the migration from the preceding schema in an isolated test database.</summary>
    [Fact]
    public async Task SetStockpile_PreviousSchema_GivesExistingPostImmediateSalesAndKeepsItsCard()
    {
        await using CityBuilderDbContext db = Database.CreateContext();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Guid player = Guid.NewGuid();
        Guid city = Guid.NewGuid();
        IMigrator migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync("20261222185336_CourierWalkOrigin", cancellationToken);
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO players (id, dev_name, created_at)
            VALUES ({player}, 'stockpile_migration', now());
            INSERT INTO cities (id, player_id, era, clock_seconds, last_settled_unix, next_building_id, purse, state_version,
                content_version, created_at, updated_at, orders_open, next_order_number, next_caravan_at)
            VALUES ({city}, {player}, 1, 0, 0, 2, 100, 1, 'era1-12', now(), now(), true, 5, 86400);
            INSERT INTO city_buildings (city_id, building_id, type_id, x, y, level, assigned_workers, phase)
            VALUES ({city}, 1, 'trading_post', 12, 12, 1, 0, 'Idle');
            INSERT INTO city_stores (city_id, building_id, item_id, quantity)
            VALUES ({city}, 1, 'planks', 20);
            INSERT INTO city_orders (city_id, slot, order_number, merchant_id, price, created_at)
            VALUES ({city}, 0, 4, 'woodmonger', 52, 0);
            INSERT INTO city_order_goods (city_id, slot, item_id, quantity)
            VALUES ({city}, 0, 'planks', 20);
            """, cancellationToken);
        await migrator.MigrateAsync(cancellationToken: cancellationToken);

        var state = (await DatabaseCities.LoadAsync(Factory, player)).State;
        Assert.False(state.Buildings[0].Stockpile);
        Assert.Equal(4L, state.Orders.Slots[0].Order!.Number);
        Assert.Equal(20L, state.Buildings[0].Store.Single(good => good.Key.Value == "planks").Value);
    }

    /// <summary>Existing coordinates and areas unlocked by research survive the survey migration.</summary>
    [Fact]
    public async Task Migrate_TileDiscovery_KeepsTheTownAndExposesPreviouslyUnlockedLand()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        await using CityBuilderDbContext db = Database.CreateContext();
        IMigrator migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync("20261223022750_AddTradingPostStockpile", cancellationToken: token);
        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO players (id, dev_name, created_at)
            VALUES ('91a7e400-0000-4000-8000-000000000003', 'survey', now());
            INSERT INTO cities (id, player_id, era, clock_seconds, last_settled_unix, next_building_id, purse, state_version,
                content_version, created_at, updated_at)
            VALUES ('c17e0000-0000-4000-8000-000000000003', '91a7e400-0000-4000-8000-000000000003',
                1, 100, 100, 1, 800, 1, 'era1-12', now(), now());
            INSERT INTO city_research (city_id, research_id, completed_at)
            VALUES ('c17e0000-0000-4000-8000-000000000003', 'open_fields', 100);
            INSERT INTO city_roads (city_id, x, y, level, kind)
            VALUES ('c17e0000-0000-4000-8000-000000000003', 12, 5, 1, 'bridge'),
                   ('c17e0000-0000-4000-8000-000000000003', 13, 5, 1, 'road'),
                   ('c17e0000-0000-4000-8000-000000000003', 20, 13, 1, 'road');
            """, token);

        await migrator.MigrateAsync(cancellationToken: token);

        var roads = await db.CityRoads.OrderBy(road => road.X).ToListAsync(token);
        Assert.Equal([(20, 13, "bridge"), (21, 13, "road"), (28, 21, "road")],
            roads.Select(road => ((int)road.X, (int)road.Y, road.Kind)));
        string json = Assert.IsType<string>(await db.Cities.Select(city => city.Survey).SingleAsync(token));
        var survey = System.Text.Json.Nodes.JsonNode.Parse(json)!;
        Assert.Equal(23 * 28, survey["discovered"]!.AsArray().Count);
        Assert.Empty(survey["queue"]!.AsArray());
        Assert.Contains(survey["discovered"]!.AsArray(), tile => (int)tile!["x"]! == 43 && (int)tile["y"]! == 35);
    }

    /// <summary>Existing research settles at the old rate until rollout and preserves its progress or earlier completion.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Migrate_StaffedResearch_PreservesLegacyTimerThroughCutover(bool alreadyFinished)
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        await using CityBuilderDbContext db = Database.CreateContext();
        IMigrator migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync("20261228232416_TileDiscovery", cancellationToken: token);
        Guid player = Guid.NewGuid();
        Guid city = Guid.NewGuid();
        long oldEnd = alreadyFinished ? 1050 : 1900;
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO players (id, dev_name, created_at)
            VALUES ({player}, 'staffing_migration', now());
            INSERT INTO cities (id, player_id, era, clock_seconds, last_settled_unix, next_building_id, purse, state_version,
                research_id, research_started_at, research_ends_at, content_version, created_at, updated_at)
            VALUES ({city}, {player}, 1, 1000, floor(extract(epoch FROM statement_timestamp()))::bigint - 60, 2, 100, 1,
                'sharp_axes', 1000, {oldEnd}, 'era1-13', now(), now());
            INSERT INTO city_buildings (city_id, building_id, type_id, x, y, level, assigned_workers, phase)
            VALUES ({city}, 1, 'scriptorium', 12, 12, 1, 0, 'Idle');
            """, token);
        await migrator.MigrateAsync(cancellationToken: token);

        CityAggregate restored = await DatabaseCities.LoadAsync(Factory, player);
        Assert.Equal(oldEnd, restored.State.ActiveResearch!.EndsAt);
        long cutoff = Assert.IsType<long>(restored.State.ActiveResearch.LegacyUntil);
        Assert.InRange(cutoff, 1060, 1120);
        restored.Advance(ContentFileLoader.Load(ContentFiles.RealEra1ContentPath), 2000);

        if (alreadyFinished)
        {
            Assert.Null(restored.State.ActiveResearch);
            Assert.Equal(oldEnd, restored.ResearchCompletedAt[new ResearchId("sharp_axes")]);
        }
        else
        {
            ActiveResearch research = Assert.IsType<ActiveResearch>(restored.State.ActiveResearch);
            Assert.True(research.IsPaused);
            Assert.Equal((oldEnd - cutoff) * 3, research.Work!.Remaining);
            Assert.Null(research.LegacyUntil);
        }
    }

    /// <summary>Founding persistence starts with legacy defaults and retains the catalog, timer, and survey of an existing city.</summary>
    [Fact]
    public async Task Migrate_FoundingCityState_PreservesLegacyCityAndWorkRate()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        await using CityBuilderDbContext db = Database.CreateContext();
        IMigrator migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync("20261229093352_StaffedResearch", cancellationToken: token);
        Guid player = Guid.NewGuid();
        Guid city = Guid.NewGuid();
        string survey = """{"discovered":[],"queue":[{"x":3,"y":4}],"workDone":2}""";
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO players (id, dev_name, created_at)
            VALUES ({player}, 'founding_migration', now());
            INSERT INTO cities (id, player_id, era, clock_seconds, last_settled_unix, next_building_id, purse, state_version,
                research_id, research_started_at, research_ends_at, research_segment_started_at, research_total_work,
                research_remaining_work, research_workers, content_version, survey, created_at, updated_at)
            VALUES ({city}, {player}, 1, 1000, 1000, 2, 100, 1, 'sharp_axes', 990, 1090, 990, 100, 100, 1,
                'era1-15', CAST({survey} AS jsonb), now(), now());
            INSERT INTO city_buildings (city_id, building_id, type_id, x, y, level, assigned_workers, phase)
            VALUES ({city}, 1, 'scriptorium', 12, 12, 1, 1, 'Idle');
            """, token);
        await migrator.MigrateAsync(cancellationToken: token);

        CityAggregate restored = await DatabaseCities.LoadAsync(Factory, player);
        Assert.Equal("era1-15", restored.ContentVersion);
        Assert.Equal(1090, restored.State.ActiveResearch!.EndsAt);
        Assert.Equal(1000, restored.State.ActiveResearch.Work!.SpeedPermille);
        Assert.Equal(0, restored.State.ActiveResearch.Work.RemainingFraction);
        Assert.Null(restored.State.PreparedResearch);
        Assert.Null(restored.State.CharteredAt);
        Assert.False(restored.State.TownHallTransformed);
        Assert.Equal(0, restored.State.Supplies.TimberStock);
        Assert.Equal(0, restored.State.Buildings[0].ConstructionWorkers);
        Assert.Equal(1000, restored.State.Buildings[0].CycleSpeedPermille);
        Assert.Equal(2, restored.State.Survey.WorkDone);
        Assert.Equal(0, restored.State.Survey.WorkFraction);
    }

    /// <summary>
    /// A receipt stored under <c>InitialCreate</c> (<c>response_json</c> as <c>jsonb</c>) survives <c>ReceiptResponseAsJson</c>: the column
    /// becomes <c>json</c> and keeps the response's value (in the form <c>jsonb</c> had normalized it to).
    /// </summary>
    [Fact]
    public async Task Migrate_ReceiptStoredUnderInitialCreate_KeepsItsResponse()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using CityBuilderDbContext db = Database.CreateContext();
        IMigrator migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync("20261026193554_InitialCreate", cancellationToken: cancellationToken);
        // Raw SQL reads braces as format placeholders, so the JSON's are doubled.
        await db.Database.ExecuteSqlRawAsync(
            "INSERT INTO players (id, dev_name, created_at) VALUES ('91a7e400-0000-4000-8000-000000000001', 'dev1', now()); " +
            "INSERT INTO command_receipts (player_id, request_id, command_type, payload_hash, response_json, created_at) VALUES " +
            "('91a7e400-0000-4000-8000-000000000001', '0b7e9c4a-0000-4000-8000-0000000000b1', 'place-building', " +
            "decode(repeat('07', 32), 'hex'), '{{\"b\": 1,\"a\":[2, 3]}}', now());",
            cancellationToken);

        // Up to ReceiptResponseAsJson only: the later reset migration (CR-0008 D10) deletes every receipt.
        await migrator.MigrateAsync("20261027092603_ReceiptResponseAsJson", cancellationToken: cancellationToken);

        Assert.Equal(
            "json",
            await db.Database.SqlQueryRaw<string>(
                    "SELECT data_type::text AS \"Value\" FROM information_schema.columns " +
                    "WHERE table_name = 'command_receipts' AND column_name = 'response_json'")
                .SingleAsync(cancellationToken));
        Assert.Equal("{\"a\": [2, 3], \"b\": 1}", await db.CommandReceipts.Select(row => row.ResponseJson).SingleAsync(cancellationToken));
    }

    /// <summary>
    /// <c>AddLastSeen</c> (CR-0008-T1 part H) gives a stored city a last-seen second equal to its last settled one: every settle so far was
    /// the player's request, so no one counts as away since 1970.
    /// </summary>
    [Fact]
    public async Task Migrate_AddLastSeen_SetsLastSeenToLastSettled()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using CityBuilderDbContext db = Database.CreateContext();
        IMigrator migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync("20261104190147_AddCouriersAndRoutes", cancellationToken: cancellationToken);
        await db.Database.ExecuteSqlRawAsync(
            "INSERT INTO players (id, dev_name, created_at) VALUES ('91a7e400-0000-4000-8000-000000000002', 'dev2', now()); " +
            "INSERT INTO cities (id, player_id, era, clock_seconds, last_settled_unix, next_building_id, purse, next_trip_id, state_version, " +
            "content_version, created_at, updated_at) VALUES ('c17e0000-0000-4000-8000-000000000002', '91a7e400-0000-4000-8000-000000000002', " +
            "1, 60, 1790000123, 2, 800, 1, 3, 'mvp-2', now(), now());",
            cancellationToken);

        await migrator.MigrateAsync(_beforeMapReset, cancellationToken: cancellationToken);

        var city = await db.Cities.AsNoTracking().Select(row => new { row.LastSettledUnix, row.LastSeenUnix }).SingleAsync(cancellationToken);
        Assert.Equal((1_790_000_123L, 1_790_000_123L), (city.LastSettledUnix, city.LastSeenUnix));
    }

    /// <summary>
    /// The logistics migration resets the dev database (CR-0008 D10, the owner's OK): a player with a city, a receipt and ledger rows stored
    /// under <c>AddCityRoads</c> are all gone after <c>LogisticsStoresTripsAndReset</c>, so the dev name logs in to a new starting city.
    /// </summary>
    [Fact]
    public async Task Migrate_LogisticsMigration_DeletesEveryPlayerAndTheirRows()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using CityBuilderDbContext db = Database.CreateContext();
        IMigrator migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync("20261103215115_AddCityRoads", cancellationToken: cancellationToken);
        await db.Database.ExecuteSqlRawAsync(
            "INSERT INTO players (id, dev_name, created_at) VALUES ('91a7e400-0000-4000-8000-000000000001', 'dev1', now()); " +
            "INSERT INTO cities (id, player_id, era, clock_seconds, last_settled_unix, next_building_id, state_version, content_version, " +
            "created_at, updated_at) VALUES ('c17e0000-0000-4000-8000-000000000001', '91a7e400-0000-4000-8000-000000000001', 1, 60, 0, 2, 3, " +
            "'mvp-1', now(), now()); " +
            "INSERT INTO city_inventory (city_id, item_id, quantity) VALUES ('c17e0000-0000-4000-8000-000000000001', 'coins', 500); " +
            "INSERT INTO city_roads (city_id, x, y, level) VALUES ('c17e0000-0000-4000-8000-000000000001', 1, 1, 1); " +
            "INSERT INTO ledger_entries (city_id, item_id, delta, balance_after, reason, created_at) VALUES " +
            "('c17e0000-0000-4000-8000-000000000001', 'coins', 500, 500, 'STARTING_GRANT', now()); " +
            "INSERT INTO command_receipts (player_id, request_id, command_type, payload_hash, response_json, created_at) VALUES " +
            "('91a7e400-0000-4000-8000-000000000001', '0b7e9c4a-0000-4000-8000-0000000000b1', 'place-building', " +
            "decode(repeat('07', 32), 'hex'), '{{}}', now());",
            cancellationToken);

        await migrator.MigrateAsync(cancellationToken: cancellationToken);

        Assert.Equal(0, await db.Players.CountAsync(cancellationToken));
        Assert.Equal(0, await db.Cities.CountAsync(cancellationToken));
        Assert.Equal(0, await db.CityRoads.CountAsync(cancellationToken));
        Assert.Equal(0, await db.LedgerEntries.CountAsync(cancellationToken));
        Assert.Equal(0, await db.CommandReceipts.CountAsync(cancellationToken));
    }

    /// <summary>
    /// The map migration resets the dev database (M1-03, the owner's choice: every city starts on the map): a player with a city, a road,
    /// a receipt, ledger rows and events stored under <c>AddBuilderQueue</c> are all gone after <c>MapRoadKindAndReset</c>.
    /// </summary>
    [Fact]
    public async Task Migrate_MapMigration_DeletesEveryPlayerAndTheirRows()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using CityBuilderDbContext db = Database.CreateContext();
        IMigrator migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync("20261123215944_AddBuilderQueue", cancellationToken: cancellationToken);
        await db.Database.ExecuteSqlRawAsync(
            "INSERT INTO players (id, dev_name, created_at) VALUES ('91a7e400-0000-4000-8000-000000000009', 'dev9', now()); " +
            "INSERT INTO cities (id, player_id, era, clock_seconds, last_settled_unix, last_seen_unix, next_building_id, purse, next_trip_id, " +
            "next_line_id, state_version, content_version, created_at, updated_at) VALUES ('c17e0000-0000-4000-8000-000000000009', " +
            "'91a7e400-0000-4000-8000-000000000009', 1, 60, 0, 0, 2, 500, 1, 1, 3, 'era1-1', now(), now()); " +
            "INSERT INTO city_roads (city_id, x, y, level) VALUES ('c17e0000-0000-4000-8000-000000000009', 1, 1, 1); " +
            "INSERT INTO ledger_entries (city_id, item_id, delta, balance_after, reason, created_at) VALUES " +
            "('c17e0000-0000-4000-8000-000000000009', 'coins', 500, 500, 'STARTING_GRANT', now()); " +
            "INSERT INTO command_receipts (player_id, request_id, command_type, payload_hash, response_json, created_at) VALUES " +
            "('91a7e400-0000-4000-8000-000000000009', '0b7e9c4a-0000-4000-8000-0000000000b9', 'place-building', " +
            "decode(repeat('07', 32), 'hex'), '{{}}', now()); " +
            "INSERT INTO player_events (player_id, event_type, city_clock, created_at) VALUES " +
            "('91a7e400-0000-4000-8000-000000000009', 'session.start', 0, now());",
            cancellationToken);

        await migrator.MigrateAsync(cancellationToken: cancellationToken);

        Assert.Equal(0, await db.Players.CountAsync(cancellationToken));
        Assert.Equal(0, await db.Cities.CountAsync(cancellationToken));
        Assert.Equal(0, await db.CityRoads.CountAsync(cancellationToken));
        Assert.Equal(0, await db.LedgerEntries.CountAsync(cancellationToken));
        Assert.Equal(0, await db.CommandReceipts.CountAsync(cancellationToken));
        Assert.Equal(0, await db.PlayerEvents.CountAsync(cancellationToken));
    }

    /// <summary>
    /// <c>AddPlayerEvents</c> (CR-0009-T1) only adds a table: a player stored under <c>TripWaitingLeg</c> is still there afterwards, has no
    /// events (nothing is backfilled, CR-0009 → Out of scope), and an event for them can be written.
    /// </summary>
    [Fact]
    public async Task Migrate_AddPlayerEventsOverTripWaitingLeg_KeepsPlayersAndStartsWithNoEvents()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using CityBuilderDbContext db = Database.CreateContext();
        IMigrator migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync("20261117143301_TripWaitingLeg", cancellationToken: cancellationToken);
        await db.Database.ExecuteSqlRawAsync(
            "INSERT INTO players (id, dev_name, created_at) VALUES ('91a7e400-0000-4000-8000-000000000003', 'dev3', now());",
            cancellationToken);

        await migrator.MigrateAsync(_beforeMapReset, cancellationToken: cancellationToken);

        Assert.Equal("dev3", await db.Players.AsNoTracking().Select(row => row.DevName).SingleAsync(cancellationToken));
        Assert.Equal(0, await db.PlayerEvents.CountAsync(cancellationToken));
        await db.Database.ExecuteSqlRawAsync(
            "INSERT INTO player_events (player_id, event_type, city_clock, created_at) VALUES " +
            "('91a7e400-0000-4000-8000-000000000003', 'session.start', 0, now());",
            cancellationToken);
        Assert.Equal(1, await db.PlayerEvents.CountAsync(cancellationToken));
    }

    /// <summary>
    /// <c>AddMerchantOrders</c> (M1-05, decisions 1 and 2) gives a city stored before it the order seed of its id (the last 16 hex digits of
    /// the id as a signed 64-bit number, as <see cref="OrderSeed.Of"/> computes it) and the clock origin of its last settle (the Unix second
    /// at which its clock was 0: last settled − clock), with the board closed: the next settle opens it if the city has a Trading Post.
    /// </summary>
    [Fact]
    public async Task Migrate_AddMerchantOrders_SeedsFromTheIdAndOriginFromTheClock()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using CityBuilderDbContext db = Database.CreateContext();
        IMigrator migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync("20261201162600_AddChronicle", cancellationToken: cancellationToken);
        await db.Database.ExecuteSqlRawAsync(
            "INSERT INTO players (id, dev_name, created_at) VALUES ('91a7e400-0000-4000-8000-000000000005', 'dev5', now()); " +
            "INSERT INTO cities (id, player_id, era, clock_seconds, last_settled_unix, last_seen_unix, next_building_id, purse, next_trip_id, " +
            "state_version, content_version, created_at, updated_at) VALUES ('c17e0000-0000-4000-8000-0000000000a5', " +
            "'91a7e400-0000-4000-8000-000000000005', 1, 600, 1790000123, 1790000123, 2, 800, 1, 3, 'era1-3', now(), now());",
            cancellationToken);

        await migrator.MigrateAsync(cancellationToken: cancellationToken);

        var city = await db.Cities.AsNoTracking()
            .Select(row => new { row.OrderSeed, row.ClockOriginUnix, row.OrdersOpen, row.NextOrderNumber, row.NextCaravanAt, row.CaravansArrived })
            .SingleAsync(cancellationToken);
        Assert.Equal(OrderSeed.Of(new Guid("c17e0000-0000-4000-8000-0000000000a5")), city.OrderSeed);
        Assert.Equal(unchecked((long)0x80000000000000A5UL), city.OrderSeed);
        Assert.Equal((1_789_999_523L, false, 1L, (long?)null, 0L), (city.ClockOriginUnix, city.OrdersOpen, city.NextOrderNumber, city.NextCaravanAt, city.CaravansArrived));
    }

    /// <summary>Migrating a database a second time applies nothing: the migrations run once.</summary>
    [Fact]
    public async Task MigrateAsync_MigratedDatabase_AppliesNone()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Assert.NotEmpty(await DatabaseMigrator.MigrateAsync(Factory.Services, cancellationToken));

        IReadOnlyList<string> second = await DatabaseMigrator.MigrateAsync(Factory.Services, cancellationToken);

        Assert.Empty(second);
    }
}
