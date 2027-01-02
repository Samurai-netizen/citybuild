using System.Text.RegularExpressions;
using CityBuilder.Infrastructure.Persistence;
using CityBuilder.Infrastructure.Persistence.Rows;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

namespace CityBuilder.IntegrationTests.Persistence;

/// <summary>
/// The EF Core model of <see cref="CityBuilderDbContext"/> is the schema of core-instructions/06-data-model.md: tables, columns, types,
/// null rules, keys, unique rules, checks, indexes, foreign keys and the concurrency token. It reads EF's relational model, no database
/// and no Docker; the committed migrations are checked against this model by <see cref="MigrationTests"/>.
/// </summary>
public sealed partial class PersistenceModelTests
{
    /// <summary>Every column of every table as 06 lists it: name, PostgreSQL type and whether it may be null.</summary>
    private static readonly Dictionary<string, (string Name, string Type, bool Nullable)[]> _expectedColumns = new()
    {
        ["players"] =
        [
            ("id", "uuid", false), ("dev_name", "text", true), ("install_secret_hash", "bytea", true),
            ("recovery_code_lookup", "bytea", true), ("recovery_code_hash", "bytea", true), ("recovery_code_salt", "bytea", true),
            ("deletion_requested_at", "timestamp with time zone", true), ("deleted_at", "timestamp with time zone", true),
            ("created_at", "timestamp with time zone", false),
        ],
        ["refresh_tokens"] =
        [
            ("id", "uuid", false), ("player_id", "uuid", false), ("family_id", "uuid", false), ("token_hash", "bytea", false),
            ("created_at", "timestamp with time zone", false), ("expires_at", "timestamp with time zone", false),
            ("revoked_at", "timestamp with time zone", true), ("replaced_by_id", "uuid", true),
        ],
        ["cities"] =
        [
            ("id", "uuid", false), ("player_id", "uuid", false), ("era", "smallint", false), ("clock_seconds", "bigint", false),
            ("last_settled_unix", "bigint", false), ("last_seen_unix", "bigint", false), ("next_building_id", "integer", false),
            ("purse", "bigint", false),
            ("next_trip_id", "integer", false), ("next_line_id", "integer", false), ("next_queued_order", "integer", false),
            ("chronicle_chapter", "smallint", false), ("orders_fulfilled", "bigint", false), ("caravans_fulfilled", "bigint", false),
            ("town_named", "boolean", false), ("town_name", "character varying(40)", true), ("order_seed", "bigint", false), ("clock_origin_unix", "bigint", false),
            ("orders_open", "boolean", false), ("next_order_number", "bigint", false), ("next_caravan_at", "bigint", true),
            ("caravans_arrived", "bigint", false), ("research_id", "text", true),
            ("research_started_at", "bigint", true), ("research_ends_at", "bigint", true),
            ("research_legacy_until", "bigint", true), ("research_remaining_work", "bigint", true),
            ("research_segment_started_at", "bigint", true), ("research_total_work", "bigint", true), ("research_workers", "integer", true),
            ("research_speed_permille", "integer", false), ("research_remaining_fraction", "integer", false),
            ("founding_state", "jsonb", true), ("state_version", "bigint", false),
            ("survey", "jsonb", true), ("content_version", "text", false), ("created_at", "timestamp with time zone", false),
            ("updated_at", "timestamp with time zone", false),
        ],
        ["city_stores"] = [("city_id", "uuid", false), ("building_id", "integer", false), ("item_id", "text", false), ("quantity", "bigint", false)],
        ["city_project_needs"] =
            [("city_id", "uuid", false), ("building_id", "integer", false), ("item_id", "text", false), ("quantity", "bigint", false)],
        ["city_research_needs"] = [("city_id", "uuid", false), ("item_id", "text", false), ("quantity", "bigint", false)],
        ["city_trips"] =
        [
            ("city_id", "uuid", false), ("trip_id", "integer", false), ("source_id", "integer", false), ("target_id", "integer", false),
            ("item_id", "text", false), ("quantity", "bigint", false), ("departed_at", "bigint", false), ("arrives_at", "bigint", false),
            ("remaining", "bigint", false), ("leg", "text", false),
        ],
        ["city_delivery_lines"] =
        [
            ("city_id", "uuid", false), ("station_id", "integer", false), ("slot", "smallint", false), ("line_id", "integer", false),
            ("source_id", "integer", false), ("target_id", "integer", false), ("item_id", "text", false), ("quantity", "bigint", false),
        ],
        ["city_buildings"] =
        [
            ("city_id", "uuid", false), ("building_id", "integer", false), ("type_id", "text", false), ("x", "smallint", false),
            ("y", "smallint", false), ("level", "smallint", false), ("assigned_workers", "smallint", false), ("phase", "text", false),
            ("phase_started_at", "bigint", true), ("phase_ends_at", "bigint", true), ("target_level", "smallint", true),
            ("cycle_labor", "bigint", true), ("labor_remaining", "bigint", true), ("segment_started_at", "bigint", true),
            ("construction_workers", "integer", false), ("construction_work_remaining", "bigint", false),
            ("construction_segment_started_at", "bigint", false), ("construction_under_shortage", "boolean", false),
            ("cycle_speed_permille", "integer", false), ("labor_remaining_fraction", "integer", false),
            ("paused", "boolean", false), ("stockpile", "boolean", false), ("queued_order", "integer", true),
        ],
        ["city_research"] = [("city_id", "uuid", false), ("research_id", "text", false), ("completed_at", "bigint", false)],
        ["city_couriers"] =
        [
            ("city_id", "uuid", false), ("station_id", "integer", false), ("slot", "smallint", false), ("state", "text", false),
            ("to_stop", "smallint", false), ("departed_at", "bigint", true), ("arrives_at", "bigint", true), ("stamina_seconds", "bigint", false),
            ("waits_at", "integer", true), ("walk_from_id", "integer", true),
        ],
        ["city_courier_loads"] =
        [
            ("city_id", "uuid", false), ("station_id", "integer", false), ("slot", "smallint", false), ("item_id", "text", false),
            ("from_building_id", "integer", false), ("quantity", "bigint", false),
        ],
        ["city_route_actions"] =
        [
            ("city_id", "uuid", false), ("station_id", "integer", false), ("slot", "smallint", false), ("stop_index", "smallint", false),
            ("action_index", "smallint", false), ("building_id", "integer", false), ("kind", "text", false), ("item_id", "text", false),
            ("amount", "text", false),
        ],
        ["city_goals"] = [("city_id", "uuid", false), ("goal_id", "text", false), ("completed_at", "bigint", false), ("claimed_at", "bigint", true)],
        ["city_chronicle_counters"] = [("city_id", "uuid", false), ("item_id", "text", false), ("produced", "bigint", false), ("baseline", "bigint", false)],
        ["city_decorations"] = [("city_id", "uuid", false), ("decoration_id", "text", false), ("count", "bigint", false)],
        ["city_placed_decorations"] = [("city_id", "uuid", false), ("x", "smallint", false), ("y", "smallint", false), ("decoration_id", "text", false)],
        ["city_orders"] =
        [
            ("city_id", "uuid", false), ("slot", "smallint", false), ("order_number", "bigint", true), ("merchant_id", "text", true),
            ("price", "bigint", true), ("created_at", "bigint", true), ("decoration_id", "text", true), ("refill_at", "bigint", true),
        ],
        ["city_order_goods"] = [("city_id", "uuid", false), ("slot", "smallint", false), ("item_id", "text", false), ("quantity", "bigint", false)],
        ["city_roads"] = [("city_id", "uuid", false), ("x", "smallint", false), ("y", "smallint", false), ("level", "smallint", false), ("kind", "text", false)],
        ["command_receipts"] =
        [
            ("player_id", "uuid", false), ("request_id", "uuid", false), ("command_type", "text", false), ("payload_hash", "bytea", false),
            ("response_json", "json", false), ("created_at", "timestamp with time zone", false),
        ],
        ["ledger_entries"] =
        [
            ("id", "bigint", false), ("city_id", "uuid", false), ("item_id", "text", false), ("delta", "bigint", false),
            ("balance_after", "bigint", false), ("reason", "text", false), ("ref_type", "text", true), ("ref_id", "text", true),
            ("created_at", "timestamp with time zone", false),
        ],
        ["player_events"] =
        [
            ("id", "bigint", false), ("player_id", "uuid", false), ("event_type", "text", false), ("detail", "text", true),
            ("outcome", "text", true), ("value", "bigint", true), ("city_clock", "bigint", false),
            ("created_at", "timestamp with time zone", false),
        ],
        ["client_error_reports"] =
        [
            ("id", "bigint", false), ("client_version", "character varying(32)", false), ("platform", "character varying(32)", false),
            ("error_type", "character varying(128)", false), ("message", "character varying(512)", false),
            ("stack_trace", "character varying(2048)", true), ("context", "character varying(256)", true),
            ("received_at", "timestamp with time zone", false),
        ],
    };

    /// <summary>The names of the tables in 06, for the theories.</summary>
    public static TheoryData<string> TableNames => [.. _expectedColumns.Keys];

    /// <summary>The model has exactly the tables of 06 (EF's own migrations history table is not part of the model).</summary>
    [Fact]
    public void Tables_Model_AreTheTablesOfTheDataModel()
    {
        Assert.Equal(_expectedColumns.Keys.Order(), Tables().Select(t => t.Name).Order());
    }

    /// <summary>Each table has exactly the columns of 06, with their PostgreSQL types and null rules.</summary>
    /// <param name="tableName">The table.</param>
    [Theory]
    [MemberData(nameof(TableNames))]
    public void Columns_EachTable_MatchTheDataModel(string tableName)
    {
        ITable table = Table(tableName);

        Assert.Equal(
            _expectedColumns[tableName].OrderBy(c => c.Name, StringComparer.Ordinal),
            table.Columns.Select(c => (c.Name, c.StoreType, c.IsNullable)).OrderBy(c => c.Name, StringComparer.Ordinal));
    }

    /// <summary>
    /// Wall times are <see cref="DateTimeOffset"/> on <c>timestamp with time zone</c> columns, and no property is a <see cref="DateTime"/>, whose
    /// kind could be local or unspecified: Npgsql writes a <see cref="DateTimeOffset"/> to <c>timestamptz</c> only with offset 0, so a wall time
    /// that isn't UTC fails the write instead of being stored shifted (06: wall timestamps are UTC). Every <c>bigint</c> column (simulation
    /// times, labor, quantities, the version, the ledger id) is a <see cref="long"/>, so no value is cut to 32 bits on the way.
    /// </summary>
    [Fact]
    public void ClrTypes_Model_WallTimesAreUtcOffsetsAndBigintsAreLongs()
    {
        var properties = Model().GetEntityTypes().SelectMany(e => e.GetProperties()
            .Select(p => (Name: $"{e.ClrType.Name}.{p.Name}", Type: Nullable.GetUnderlyingType(p.ClrType) ?? p.ClrType, Column: p.GetColumnType())))
            .ToList();

        Assert.DoesNotContain(properties, p => p.Type == typeof(DateTime));
        Assert.All(properties.Where(p => p.Column == "timestamp with time zone"), p => Assert.Equal(typeof(DateTimeOffset), p.Type));
        Assert.All(properties.Where(p => p.Type == typeof(DateTimeOffset)), p => Assert.Equal("timestamp with time zone", p.Column));
        Assert.All(properties.Where(p => p.Column == "bigint"), p => Assert.Equal(typeof(long), p.Type));
        Assert.All(properties.Where(p => p.Type == typeof(long)), p => Assert.Equal("bigint", p.Column));
    }

    /// <summary>Each table's primary key is the key of 06, in that column order.</summary>
    /// <param name="tableName">The table.</param>
    /// <param name="keyColumns">Its key columns, comma-separated.</param>
    [Theory]
    [InlineData("players", "id")]
    [InlineData("cities", "id")]
    [InlineData("city_stores", "city_id,building_id,item_id")]
    [InlineData("city_project_needs", "city_id,building_id,item_id")]
    [InlineData("city_research_needs", "city_id,item_id")]
    [InlineData("city_trips", "city_id,trip_id")]
    [InlineData("city_buildings", "city_id,building_id")]
    [InlineData("city_research", "city_id,research_id")]
    [InlineData("city_roads", "city_id,x,y")]
    [InlineData("city_couriers", "city_id,station_id,slot")]
    [InlineData("city_delivery_lines", "city_id,station_id,slot,line_id")]
    [InlineData("city_courier_loads", "city_id,station_id,slot,item_id,from_building_id")]
    [InlineData("city_route_actions", "city_id,station_id,slot,stop_index,action_index")]
    [InlineData("city_goals", "city_id,goal_id")]
    [InlineData("city_chronicle_counters", "city_id,item_id")]
    [InlineData("city_decorations", "city_id,decoration_id")]
    [InlineData("city_placed_decorations", "city_id,x,y")]
    [InlineData("city_orders", "city_id,slot")]
    [InlineData("city_order_goods", "city_id,slot,item_id")]
    [InlineData("command_receipts", "player_id,request_id")]
    [InlineData("ledger_entries", "id")]
    [InlineData("player_events", "id")]
    [InlineData("client_error_reports", "id")]
    [InlineData("refresh_tokens", "id")]
    public void PrimaryKey_EachTable_IsTheKeyOfTheDataModel(string tableName, string keyColumns)
    {
        IPrimaryKeyConstraint key = Assert.IsAssignableFrom<IPrimaryKeyConstraint>(Table(tableName).PrimaryKey);

        Assert.Equal($"pk_{tableName}", key.Name);
        Assert.Equal(keyColumns.Split(','), key.Columns.Select(c => c.Name));
    }

    /// <summary>The unique rules of 06 are unique indexes, and they are the only ones.</summary>
    [Fact]
    public void UniqueIndexes_Model_AreTheUniqueRulesOfTheDataModel()
    {
        Assert.Equal(
            [
                ("cities", "ux_cities_player_id", "player_id"),
                ("city_buildings", "ux_city_buildings_city_id_x_y", "city_id,x,y"),
                ("players", "ux_players_dev_name", "dev_name"),
                ("players", "ux_players_install_secret_hash", "install_secret_hash"),
                ("players", "ux_players_recovery_code_lookup", "recovery_code_lookup"),
                ("refresh_tokens", "ux_refresh_tokens_token_hash", "token_hash"),
            ],
            Tables().SelectMany(t => t.Indexes.Where(i => i.IsUnique).Select(i => (t.Name, i.Name, Columns(i.Columns))))
                .OrderBy(i => i.Item2, StringComparer.Ordinal));
    }

    /// <summary>
    /// The indexes that aren't unique are the ledger's <c>(city_id, created_at)</c> and the player events' <c>(player_id, created_at)</c>
    /// and <c>(event_type, detail)</c> (CR-0009: one player's timeline, and the players per event for the report).
    /// </summary>
    [Fact]
    public void Indexes_Model_AreTheIndexesOfTheDataModel()
    {
        Assert.Equal(
            [
                ("client_error_reports", "ix_client_error_reports_received_at", "received_at"),
                ("ledger_entries", "ix_ledger_entries_city_id_created_at", "city_id,created_at"),
                ("player_events", "ix_player_events_event_type_detail", "event_type,detail"),
                ("player_events", "ix_player_events_player_id_created_at", "player_id,created_at"),
                ("refresh_tokens", "ix_refresh_tokens_family_id", "family_id"),
                ("refresh_tokens", "ix_refresh_tokens_player_id", "player_id"),
            ],
            Tables().SelectMany(t => t.Indexes.Where(i => !i.IsUnique).Select(i => (t.Name, i.Name, Columns(i.Columns))))
                .OrderBy(i => i.Item2, StringComparer.Ordinal));
    }

    /// <summary>The check constraints are those of 06, each on its table.</summary>
    [Fact]
    public void CheckConstraints_Model_AreTheChecksOfTheDataModel()
    {
        Assert.Equal(
            [
                ("cities", "ck_cities_caravans_arrived", "caravans_arrived >= 0"),
                ("cities", "ck_cities_caravans_fulfilled", "caravans_fulfilled >= 0"),
                ("cities", "ck_cities_chronicle_chapter", "chronicle_chapter >= 0"),
                ("cities", "ck_cities_era", "era >= 1"),
                ("cities", "ck_cities_founding_state", "jsonb_typeof(founding_state) = 'object'"),
                ("cities", "ck_cities_next_line_id", "next_line_id >= 1"),
                ("cities", "ck_cities_next_order_number", "next_order_number >= 1"),
                ("cities", "ck_cities_next_queued_order", "next_queued_order >= 1"),
                ("cities", "ck_cities_next_trip_id", "next_trip_id >= 1"),
                ("cities", "ck_cities_orders_fulfilled", "orders_fulfilled >= 0"),
                ("cities", "ck_cities_orders_open", "(orders_open and next_caravan_at >= 0) or (not orders_open and next_order_number = 1 and caravans_arrived = 0 and next_caravan_at is null)"),
                ("cities", "ck_cities_purse", "purse >= 0"),
                ("cities", "ck_cities_research_fraction", "research_remaining_fraction BETWEEN 0 AND 999"),
                ("cities", "ck_cities_research_speed", "research_speed_permille BETWEEN 0 AND 1000"),
                ("city_buildings", "ck_city_buildings_assigned_workers", "assigned_workers >= 0"),
                ("city_buildings", "ck_city_buildings_construction_work",
                    "construction_workers >= 0 AND construction_work_remaining >= 0 AND construction_segment_started_at >= 0"),
                ("city_buildings", "ck_city_buildings_cycle_speed", "cycle_speed_permille BETWEEN 0 AND 1000"),
                ("city_buildings", "ck_city_buildings_labor_fraction", "labor_remaining_fraction BETWEEN 0 AND 999"),
                ("city_buildings", "ck_city_buildings_labor_remaining", "labor_remaining >= 0"),
                ("city_buildings", "ck_city_buildings_level", "level >= 1"),
                ("city_buildings", "ck_city_buildings_paused", "NOT paused OR phase NOT IN ('Constructing', 'Queued')"),
                ("city_buildings", "ck_city_buildings_queued_order", "queued_order IS NULL OR queued_order >= 1"),
                ("city_buildings", "ck_city_buildings_stockpile", "NOT stockpile OR phase NOT IN ('Constructing', 'Queued')"),
                ("city_buildings", "ck_city_buildings_x", "x >= 0"),
                ("city_buildings", "ck_city_buildings_y", "y >= 0"),
                ("city_chronicle_counters", "ck_city_chronicle_counters_baseline", "baseline >= 0 and baseline <= produced"),
                ("city_chronicle_counters", "ck_city_chronicle_counters_produced", "produced >= 1"),
                ("city_courier_loads", "ck_city_courier_loads_quantity", "quantity > 0"),
                ("city_couriers", "ck_city_couriers_slot", "slot >= 1"),
                ("city_couriers", "ck_city_couriers_stamina_seconds", "stamina_seconds >= 0"),
                ("city_couriers", "ck_city_couriers_to_stop", "to_stop >= 0"),
                ("city_couriers", "ck_city_couriers_waits_at", "(state = 'Blocked') = (waits_at is not null)"),
                ("city_couriers", "ck_city_couriers_walk", "(departed_at is null and arrives_at is null) or (departed_at is not null and arrives_at is not null and departed_at >= 0 and arrives_at > departed_at)"),
                ("city_decorations", "ck_city_decorations_count", "count >= 1"),
                ("city_delivery_lines", "ck_city_delivery_lines_buildings", "source_id <> target_id"),
                ("city_delivery_lines", "ck_city_delivery_lines_quantity", "quantity > 0"),
                ("city_delivery_lines", "ck_city_delivery_lines_slot", "slot >= 1"),
                ("city_goals", "ck_city_goals_claimed_at", "claimed_at is null or claimed_at >= completed_at"),
                ("city_goals", "ck_city_goals_completed_at", "completed_at >= 0"),
                ("city_order_goods", "ck_city_order_goods_quantity", "quantity > 0"),
                ("city_orders", "ck_city_orders_decoration", "decoration_id is null or slot = -1"),
                ("city_orders", "ck_city_orders_held", "(refill_at is null and order_number >= 1 and merchant_id is not null and price >= 0 and created_at >= 0) or (slot >= 0 and refill_at >= 0 and order_number is null and merchant_id is null and price is null and created_at is null and decoration_id is null)"),
                ("city_orders", "ck_city_orders_slot", "slot >= -1"),
                ("city_placed_decorations", "ck_city_placed_decorations_tile", "x >= 0 AND y >= 0"),
                ("city_project_needs", "ck_city_project_needs_quantity", "quantity > 0"),
                ("city_research_needs", "ck_city_research_needs_quantity", "quantity > 0"),
                ("city_roads", "ck_city_roads_kind", "kind in ('road', 'bridge') and (kind = 'road' or level = 1)"),
                ("city_roads", "ck_city_roads_level", "level >= 1"),
                ("city_roads", "ck_city_roads_x", "x >= 0"),
                ("city_roads", "ck_city_roads_y", "y >= 0"),
                ("city_route_actions", "ck_city_route_actions_action_index", "action_index >= 0"),
                ("city_route_actions", "ck_city_route_actions_kind", "kind in ('take', 'put')"),
                ("city_route_actions", "ck_city_route_actions_slot", "slot >= 1"),
                ("city_route_actions", "ck_city_route_actions_stop_index", "stop_index >= 0"),
                ("city_stores", "ck_city_stores_quantity", "quantity >= 0"),
                ("city_trips", "ck_city_trips_arrives_at", "arrives_at > departed_at"),
                ("city_trips", "ck_city_trips_quantity", "(leg = 'ToTarget' and quantity > 0) or (leg = 'ToSource' and ((quantity = 0 and remaining > 0) or (quantity > 0 and remaining = 0))) or (leg = 'Waiting' and quantity > 0 and remaining = 0) or (leg = 'BlockedAtSource' and quantity = 0 and remaining > 0) or (leg = 'BlockedAtTarget' and ((quantity = 0 and remaining > 0) or (quantity > 0 and remaining = 0)))"),
                ("city_trips", "ck_city_trips_remaining", "remaining >= 0"),
                ("player_events", "ck_player_events_city_clock", "city_clock >= 0"),
            ],
            Tables().SelectMany(t => t.CheckConstraints.Select(c => (t.Name, c.Name, c.Sql)))
                .OrderBy(c => c.Item2, StringComparer.Ordinal));
    }

    /// <summary>
    /// The foreign keys of 06: a city's state rows go with the city (cascade), the city, the ledger and the receipts block the delete
    /// of what they belong to (restrict), because they are the audit trail; a player's events go with the player (cascade, CR-0009:
    /// analytics, not audit).
    /// </summary>
    [Fact]
    public void ForeignKeys_Model_AreTheForeignKeysOfTheDataModel()
    {
        Assert.Equal(
            [
                ("cities", "fk_cities_players_player_id", "player_id", "players", ReferentialAction.Restrict),
                ("city_buildings", "fk_city_buildings_cities_city_id", "city_id", "cities", ReferentialAction.Cascade),
                ("city_chronicle_counters", "fk_city_chronicle_counters_cities_city_id", "city_id", "cities", ReferentialAction.Cascade),
                ("city_courier_loads", "fk_city_courier_loads_city_couriers_slot", "city_id,station_id,slot", "city_couriers", ReferentialAction.Cascade),
                ("city_couriers", "fk_city_couriers_city_buildings_station_id", "city_id,station_id", "city_buildings", ReferentialAction.Cascade),
                ("city_decorations", "fk_city_decorations_cities_city_id", "city_id", "cities", ReferentialAction.Cascade),
                ("city_delivery_lines", "fk_city_delivery_lines_city_couriers", "city_id,station_id,slot", "city_couriers", ReferentialAction.Cascade),
                ("city_goals", "fk_city_goals_cities_city_id", "city_id", "cities", ReferentialAction.Cascade),
                ("city_order_goods", "fk_city_order_goods_city_orders_slot", "city_id,slot", "city_orders", ReferentialAction.Cascade),
                ("city_orders", "fk_city_orders_cities_city_id", "city_id", "cities", ReferentialAction.Cascade),
                ("city_placed_decorations", "fk_city_placed_decorations_cities_city_id", "city_id", "cities", ReferentialAction.Cascade),
                ("city_project_needs", "fk_city_project_needs_city_buildings_building_id", "city_id,building_id", "city_buildings", ReferentialAction.Cascade),
                ("city_research", "fk_city_research_cities_city_id", "city_id", "cities", ReferentialAction.Cascade),
                ("city_research_needs", "fk_city_research_needs_cities_city_id", "city_id", "cities", ReferentialAction.Cascade),
                ("city_roads", "fk_city_roads_cities_city_id", "city_id", "cities", ReferentialAction.Cascade),
                ("city_route_actions", "fk_city_route_actions_city_buildings_station_id", "city_id,station_id", "city_buildings", ReferentialAction.Cascade),
                ("city_stores", "fk_city_stores_city_buildings_building_id", "city_id,building_id", "city_buildings", ReferentialAction.Cascade),
                ("city_trips", "fk_city_trips_cities_city_id", "city_id", "cities", ReferentialAction.Cascade),
                ("command_receipts", "fk_command_receipts_players_player_id", "player_id", "players", ReferentialAction.Restrict),
                ("player_events", "fk_player_events_players_player_id", "player_id", "players", ReferentialAction.Cascade),
                ("refresh_tokens", "fk_refresh_tokens_players", "player_id", "players", ReferentialAction.Cascade),
            ],
            Tables().SelectMany(t => t.ForeignKeyConstraints.Select(f =>
                    (t.Name, f.Name, Columns(f.Columns), f.PrincipalTable.Name, f.OnDeleteAction)))
                .OrderBy(f => f.Item2, StringComparer.Ordinal));
    }

    /// <summary><c>cities.state_version</c> is the only concurrency token (06, write transaction pattern).</summary>
    [Fact]
    public void ConcurrencyTokens_Model_OnlyCityStateVersion()
    {
        Assert.Equal(
            [(nameof(CityRow), nameof(CityRow.StateVersion))],
            Model().GetEntityTypes().SelectMany(e => e.GetProperties().Where(p => p.IsConcurrencyToken)
                .Select(p => (e.ClrType.Name, p.Name))));
    }

    /// <summary>
    /// The database numbers the ledger and the player events (identity columns, CR-0009); every other key comes from the application or
    /// the content, never from a database default.
    /// </summary>
    [Fact]
    public void ValueGeneration_Model_OnlyTheLedgerAndEventIdsAreIdentities()
    {
        IEntityType clientErrors = Model().FindEntityType(typeof(ClientErrorReportRow))!;
        IEntityType ledger = Model().FindEntityType(typeof(LedgerEntryRow))!;
        IEntityType events = Model().FindEntityType(typeof(PlayerEventRow))!;

        Assert.Equal(NpgsqlValueGenerationStrategy.IdentityByDefaultColumn,
            clientErrors.FindProperty(nameof(ClientErrorReportRow.Id))!.GetValueGenerationStrategy());
        Assert.Equal(NpgsqlValueGenerationStrategy.IdentityByDefaultColumn,
            ledger.FindProperty(nameof(LedgerEntryRow.Id))!.GetValueGenerationStrategy());
        Assert.Equal(NpgsqlValueGenerationStrategy.IdentityByDefaultColumn,
            events.FindProperty(nameof(PlayerEventRow.Id))!.GetValueGenerationStrategy());
        Assert.Equal(
            [
                (nameof(ClientErrorReportRow), nameof(ClientErrorReportRow.Id)),
                (nameof(LedgerEntryRow), nameof(LedgerEntryRow.Id)),
                (nameof(PlayerEventRow), nameof(PlayerEventRow.Id)),
            ],
            Model().GetEntityTypes().SelectMany(e => e.GetProperties().Where(p => p.ValueGenerated != ValueGenerated.Never)
                .Select(p => (e.ClrType.Name, p.Name))).OrderBy(p => p.Item1, StringComparer.Ordinal));
    }

    /// <summary>Every name in the schema (tables, columns, keys, indexes, foreign keys, checks) is snake_case (06, EF Core conventions).</summary>
    [Fact]
    public void Names_Model_AreAllSnakeCase()
    {
        IEnumerable<string> names = Tables().SelectMany(t =>
            new[] { t.Name, t.PrimaryKey!.Name }
                .Concat(t.Columns.Select(c => c.Name))
                .Concat(t.Indexes.Select(i => i.Name))
                .Concat(t.ForeignKeyConstraints.Select(f => f.Name))
                .Concat(t.CheckConstraints.Select(c => c.Name ?? "(a check without a name)")));

        Assert.All(names, name => Assert.Matches(SnakeCase(), name));
    }

    /// <summary>The tables of the relational model.</summary>
    /// <returns>Every table the context maps.</returns>
    private static IEnumerable<ITable> Tables() => Model().GetRelationalModel().Tables;

    /// <summary>One table of the relational model.</summary>
    /// <param name="name">The table's name.</param>
    /// <returns>The table; the test fails when it is missing.</returns>
    private static ITable Table(string name) => Assert.Single(Tables(), t => t.Name == name);

    /// <summary>Column names joined by commas, the form the expectations use.</summary>
    /// <param name="columns">The columns, in their order.</param>
    /// <returns>For example <c>city_id,x,y</c>.</returns>
    private static string Columns(IEnumerable<IColumn> columns) => string.Join(',', columns.Select(c => c.Name));

    /// <summary>
    /// The full design-time model (with check constraints and relational names), built from a context that never opens a connection.
    /// </summary>
    /// <returns>The model.</returns>
    private static IModel Model()
    {
        using CityBuilderDbContext context = PersistenceTestContext.Create();
        return context.GetService<IDesignTimeModel>().Model;
    }

    /// <summary>Lower-case words joined by single underscores.</summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex("^[a-z][a-z0-9]*(_[a-z0-9]+)*$")]
    private static partial Regex SnakeCase();
}
