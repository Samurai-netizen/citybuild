# CityBuilder.Infrastructure

**Path:** `server/src/CityBuilder.Infrastructure/` · **Kind:** .NET class library (`net10.0`) ·
**References:** `CityBuilder.Application`, `CityBuilder.Domain` (`CityBuilder.Simulation` comes with them); packages
`Npgsql.EntityFrameworkCore.PostgreSQL` 10.0.3 and `Microsoft.EntityFrameworkCore.Relational` 10.0.14 (EF Core 10) ·
**Referenced by:** `CityBuilder.Api`, `DocTools`

> *Growing.* The content loader exists (M0-07b), the EF Core model with its first migration (M0-19), the mapping, repositories and
> unit of work (M0-20), the row lock and the write transaction (M0-22), the insert of a new player's city (M0-25), and the receipt lookup
> with the migration that stores responses as `json` (M0-26), `city_roads` with the migration `AddCityRoads`, its mapping and the
> `COST_ROAD` text (CR-0008-T1 part D), and the stores, needs, research needs and trips in place of `city_inventory`, with the reset
> migration `LogisticsStoresTripsAndReset`, their mapping and the two delivery ledger texts (part E), and the couriers, their loads and
> the routes with the migration `AddCouriersAndRoutes` and their mapping (part G), and `cities.last_seen_unix` with the migration
> `AddLastSeen` (part H), `city_delivery_lines`, the trip's shuttle columns and `cities.next_line_id` with the migration
> `AddDeliveryLines`, and `city_buildings.paused` with the migration `AddBuildingPaused` (CR-0008-T3), and the trip leg `Waiting` with the load-back
> shapes of `ToSource` in the check `ck_city_trips_quantity`, migration `TripWaitingLeg` (M0-C-3), the Chronicle (M1-04, migration
> `AddChronicle`), the order board (M1-05, migration `AddMerchantOrders`), and the town's name and placed decorations (M1-06, migration
> `AddTownManagement`).

Staffed research saves the current labor segment. The migration records a cutover for active legacy slots so the engine credits progress due before rollout.

## Purpose
The implementations of the Application ports: loading content JSON, EF Core persistence on PostgreSQL, row locks and
transactions (`core-instructions/03-architecture.md`, `06-data-model.md`). It must not reference the Api project or use
ASP.NET Core endpoint types.

## Key types
| Type | Responsibility |
|---|---|
| `Content/ContentFileLoader` | `Load(path)`: reads a content file with System.Text.Json into the engine's `GameContentData`, runs `GameContentFactory.Create` and returns the `GameContent`. Strict reader: camelCase, case-sensitive names; an unknown field, a repeated key or a number written as text is an error |
| `Content/ContentLoadException` | Every way a load fails: `FilePath`, `Errors` (one line each) and a message that lists them. A read or JSON problem is one error (with its JSON path and line); content that breaks rules gives every rule error (`ContentError.ToString()`: code, path, message) |
| `Content/ContentProvider` | `IContentProvider` over the creation catalog and any additional versions loaded at startup. The Api registers it as a singleton. `ICityContentVersionReader` reads only the stored version of an active player’s city |
| `Persistence/CityBuilderDbContext` | The EF Core context: one `DbSet` per table of `06` (`Players`, `Cities`, `CityBuildings`, `CityStores`, `CityProjectNeeds`, `CityResearch`, `CityResearchNeeds`, `CityRoads`, `CityTrips`, `CityCouriers`, `CityCourierLoads`, `CityRouteActions` (CR-0008), `CityDeliveryLines` (CR-0008-T3), `CommandReceipts`, `LedgerEntries`, `PlayerEvents` (CR-0009)); applies each configuration by name |
| `Persistence/Rows/*Row` | One persistence model per table (`PlayerRow`, `CityRow`, …): plain properties, one per column, documented with the column name. Not Simulation types; `CityMapping` maps them |
| `Persistence/Mapping/CityMapping`, `CityRows` | `ToRows(city)` and `ToAggregate(rows)`: a `CityAggregate` ↔ its `cities` row (with the purse and the next trip id) and its building, store, project need, research, research need, road, trip, courier, courier load and route action rows (a road row's tile and level; a courier's state by name, ; the builder queue (CR-0013): the phase `Queued` without times, `queued_order` null without an order, `next_queued_order` on the city row |
unknown one or a walk without both times failing the load; a route's action rows by stop and action index from 0 without a gap, one
building per stop, the amount as the API's text, `take`/`put`; a load of a courier the city doesn't have fails the load; part G; a road on a building's tile, on a tile twice or below level 1 fails the load; a construction site is `Constructing` without times and with need rows, a waiting research has null times and need rows; store, need and trip rows of a building the city doesn't have fail the load, `RequireKnownBuildings`; CR-0008), explicitly and without a database. Only the engine's own state is stored (derived values never). A building's nullable columns are null exactly when its phase doesn't use them; the phase is stored as the API spells it (`Producing`); a completed research needs its completion clock. Load rejects a row that breaks the engine's or the mapping's rules with `InvalidOperationException` naming the city |
| `Persistence/Configurations/*Configuration` | One `IEntityTypeConfiguration` per table: every table, column, key, unique index, index, check constraint and foreign key named explicitly in snake_case (`pk_`, `ux_`, `ix_`, `fk_`, `ck_`); `cities.state_version` is the concurrency token |
| `Persistence/Mapping/LedgerMapping` | `ToRow` for a `LedgerEntry` (with its city) and a `CommandReceipt` (with its player), both stamped with a given wall time; `ToReceipt(row)`, the way back for a receipt (a retried command reads it); `ReasonText(reason)`: the `06` text of each ledger reason (`STARTING_GRANT` …); `ReasonOf(text)`, the way back for the ledger audit (null for a text the server never writes, such as `DEV_ADJUST`) |
| `Persistence/Repositories/CityRepository` | `ICityRepository`: `LoadForUpdateAsync` locks the city row by player with `SELECT * FROM cities WHERE player_id = … FOR UPDATE` (the statement of `06`, not composed further), then checks the active player in a separate `SELECT … FOR SHARE` before loading child rows. The account lock lasts through commit. Pending or deleted accounts get the same `CityNotFoundException` as a missing city. Loads child rows tracked (`CityRowsLoader`), and maps them; it throws outside a transaction (the lock would end with the statement) and for a second city in one context, a lock timeout becomes `ConcurrencyConflictException`, and a player without a city `CityNotFoundException`; `Save` maps the city and merges the rows into the tracked ones (changed values written, new rows inserted, a used-up store row set to 0, a building, research, need, road, trip, courier, load part or route action no longer in the state deleted), inserts a city it doesn't track with all its rows, writes `state_version + 1` (the loaded version stays EF's original value, the concurrency check), and adds the ledger rows and the receipt; `created_at`/`updated_at` from one reading of `TimeProvider`. As `INewCityRepository`, `Add(city, startingGrant)` is that insert for a new city (state version 0, not loaded or staged yet, else it throws): the one city write without the lock (ADR-0009) |
| `Persistence/Repositories/CityRowsLoader` (internal) | `LoadAsync(db, cityRow, tracked)`: the rows of every city table for one city row, tracked for `CityRepository` or untracked for `LedgerAuditSource` (M0-64); a new city table is added here once |
| `Persistence/Repositories/LedgerAuditSource` | Application's `ILedgerAuditSource` (M0-64): `ListCityIdsAsync` (every city id, in order) and `LoadAsync(cityId)`, the city and its ledger rows in id order read untracked in one `REPEATABLE READ` transaction (one snapshot, no row lock, rolled back), so a request that commits meanwhile shows as all or nothing; an unknown id throws `CityNotFoundException`. Registered scoped by `AddCityBuilderPersistence` |
| `Persistence/Repositories/CommandReceiptRepository` | `ICommandReceiptRepository`: `FindAsync(playerId, requestId)`, one read of `command_receipts` by its primary key, not tracked, inside the request's transaction when one runs (the pipeline looks up under the city's lock, and again after a lost receipt race, outside one). `response_json` is `json`, so the text comes back as it was written (decision 041) |
| `Persistence/Repositories/PlayerEventRepository` | `IPlayerEventRepository` (CR-0009): `Add(events)` stages one `player_events` row per event, in the given order, so the identity numbers one request's events in it (they share `created_at`, the event's `OccurredAt`); no read member, the request's unit of work writes the rows with the city's save |
| `Persistence/Repositories/PlayerRepository` | `IPlayerRepository`: `FindByDevNameAsync` (not tracked) and `Add` (stamps `created_at`) |
| `Persistence/Repositories/UnitOfWork` | `IUnitOfWork`: one `SaveChangesAsync` of the request's context; a stale `state_version` (EF's `DbUpdateConcurrencyException`) or a lock timeout throws `ConcurrencyConflictException` with EF's exception inside; a unique violation (`23505`) throws `DuplicateKeyException`, naming the constraint. `BeginTransactionAsync` begins the request's one transaction (read committed, PostgreSQL's default) and sets its `lock_timeout` from the settings with `set_config('lock_timeout', …, true)`, for this transaction only. Disposing the transaction without a commit rolls it back and clears the context's change tracker, so a failed save leaves nothing a later `SaveChangesAsync` could write outside the transaction (M0-24) |
| `Persistence/PostgresErrors` | Whether the exception or one it wraps is a PostgreSQL error: `IsLockTimeout(exception)` for `lock_not_available` (`55P03`), `IsUniqueViolation(exception, out constraintName)` for `unique_violation` (`23505`). Was `LockTimeouts` until M0-25 |
| `Persistence/PersistenceSettings` | The connection string and the lock timeout in milliseconds, built by the Api from `ConnectionStrings:CityBuilder` and `Database:LockTimeoutMilliseconds` |
| `Persistence/PersistenceServiceCollectionExtensions` | `AddCityBuilderPersistence(services, settings)`: the `PersistenceSettings` (singleton), the context on Npgsql, the ports over it (`ICityRepository` and `INewCityRepository`, both `CityRepository`; `IPlayerRepository`; `ICommandReceiptRepository`; `IPlayerEventRepository`, `PlayerEventRepository` (CR-0009); `IUnitOfWork`), Application's `ICityTransactionRunner` and the ledger audit's `ILedgerAuditSource` (`LedgerAuditSource`), all scoped, so a request's repositories, unit of work and runner share one context; the repositories take the `TimeProvider` the Api registers. The settings come from a callback, so this project reads no configuration |
| `Persistence/DatabaseMigrator` | `MigrateAsync(services, token)`: applies the pending migrations in a scope of its own and returns their ids; the Api calls it at startup in Development only |
| `Persistence/CityBuilderDbContextDesignTimeFactory` | The context for the dotnet-ef tool, with a placeholder connection string, so `migrations add` needs no settings and never starts the server |
| `Persistence/Migrations/` | The migrations dotnet-ef generated (`20261026193554_InitialCreate`; `20261027092603_ReceiptResponseAsJson`, M0-26: `command_receipts.response_json` from `jsonb` to `json`, its `Down` loses the stored formatting; `20261103215115_AddCityRoads`, CR-0008-T1 part D: the table `city_roads`, its `Down` drops it; `20261104032707_LogisticsStoresTripsAndReset`, part E: first deletes every ledger row, receipt, city and player (D10), then drops `city_inventory`, adds `cities.purse` and `next_trip_id` and the tables `city_stores`, `city_project_needs`, `city_research_needs` and `city_trips`; `20261104190147_AddCouriersAndRoutes`, part G: the tables `city_couriers`, `city_courier_loads` and `city_route_actions`, its `Down` drops them; `20261104234502_AddLastSeen`, part H: `cities.last_seen_unix`, set to `last_settled_unix` for stored cities; `20261111231311_AddDeliveryLines`, CR-0008-T3: `city_delivery_lines`, `city_trips.remaining` and `leg`, `cities.next_line_id`, stored rows get `ToTarget`, 0 and 1; `20261112012041_AddBuildingPaused`, CR-0008-T3: `city_buildings.paused`, false for stored rows, with the check `NOT paused OR phase <> 'Constructing'`; `20261117143301_TripWaitingLeg`, M0-C-3: the trips' quantity check allows a `ToSource` leg carrying goods back (`remaining = 0`) and the `Waiting` leg, its `Down` restores the old check; `20261117184547_AddPlayerEvents`, CR-0009-T1: the table `player_events` with its two indexes, the city clock check and the foreign key to `players` with cascade, its `Down` drops it; `20261123215944_AddBuilderQueue`, M1-02 (CR-0013): `city_buildings.queued_order` (null for stored rows) and `cities.next_queued_order` (1), their checks, and the pause check widened to `Queued`) and the model snapshot. Generated code: `.editorconfig` marks it, the doc checker skips it, nobody edits it by hand |


### The Chronicle (M1-04)
`cities` gains `chronicle_chapter`, `orders_fulfilled`, `caravans_fulfilled` and `town_named`; `city_goals` (completed goals, with the
claim second), `city_chronicle_counters` (produced counter and the open chapter's baseline per item) and `city_decorations` (owned, not
placed) are new, each merged like the other child tables (`CityRepository.Save`). `CityMapping` writes a counter row per produced item with
its baseline (0 for none) and refuses a baseline without a counter; a goal claimed before it completed fails the load. `LedgerMapping`
knows `REWARD_GOAL`. Migration `AddChronicle` (`06`).

### Town management (M1-06)
`cities.town_name` (at most 40 characters, null until named) and `city_placed_decorations` (`CityPlacedDecorationRow`, key city and tile)
are new; the placed rows are merged like the other child tables (key `X`, `Y`). `LedgerMapping` knows `REFUND_DEMOLISH`,
`DEMOLISH_GOODS_LOST` and `REFUND_RESEARCH`. Migration `AddTownManagement` (`06`).

### Merchant orders (M1-05)
`cities` gains the board's values (`order_seed`, `clock_origin_unix`, `orders_open`, `next_order_number`, `next_caravan_at`,
`caravans_arrived`); `city_orders` holds one row per board slot (an order, or an empty slot with `refill_at`) and the caravan in town as
slot −1, `city_order_goods` the goods of each held order; both are merged like the other child tables (keys `Slot`, and `Slot` with
`ItemId`). `CityMapping` writes the caravan first, then the slots; it refuses goods of a slot that holds no order and a gap in the slots.
`LedgerMapping` knows `ORDER_GOODS` and `ORDER_PAYMENT`. Migration `AddMerchantOrders` sets the seed and clock origin of stored cities in
SQL with the board closed, so the next settle opens it when the city has a Trading Post (`06`).

### The map (M1-03)
`city_roads.kind` (`road` or `bridge`; a bridge has level 1) and `city_couriers.waits_at` (a `Blocked` courier's building) are new
columns; the trip legs `BlockedAtSource` and `BlockedAtTarget` fit the existing `leg` text. `CityMapping` reads an unknown road kind as a
failed load. The migration `MapRoadKindAndReset` deletes every ledger row, receipt, city and player first (owner's choice: old cities don't
fit the map); `BlockedWalkers` adds `waits_at` (`06`, `docs/how-to/add-migration.md`).

## Rules and invariants
- May reference Application, Domain, Simulation, EF Core and Npgsql, never `CityBuilder.Api` (`03` dependency table).
  `InfrastructureDependencyTests` checks that the assembly has no reference to Api. The other cell of the table, "no ASP.NET endpoint
  types", is not tested yet (M0-65).
- The loader takes a plain path and reads no configuration; the Api resolves `Content:FilePath` (decision 2 of the M0-07b build log).
  All content checks are the engine's (`04` §14); the loader only adds the JSON layer.
- EF Core mappings live in `Persistence/Configurations`; persistence models are not Simulation types and are mapped explicitly
  (`.claude/rules/server.md`). Names are written out, not produced by a convention, so each one can be checked against `06`.
- Never edit an applied migration; add a new one (`docs/how-to/add-migration.md`). A model change without a migration fails
  `MigrationTests`.
- Every type and member, private ones included, has an XML doc comment (`core-instructions/14-coding-standards.md` → Documentation
  in code): a missing one on a public member fails the build (CS1591), and `CityBuilder.Repository.Tests` checks the rest.
- Warnings are errors (`server/Directory.Build.props`, `src/` projects).

## How to extend
- Content change: `docs/how-to/add-building-or-item.md` (no code here).
- Database change: recipe "Database change" in `core-instructions/19-change-recipes.md` and the worked example in
  `docs/how-to/add-migration.md` (a new migration, never an edited one).
- New port implementation: implement the Application interface here and register it in the Api composition root.

## Tests
No test project of its own; its tests are in `server/tests/CityBuilder.IntegrationTests` and run in the fast suite without Docker:
`Content/ContentFileLoaderTests` (the real `mvp-content.json` loads; an unreadable file, broken JSON, an unknown or misspelt field, a repeated
key, a wrong number type, a missing value and rule errors each fail as described above; every broken file is the real one with one change)
and `InfrastructureDependencyTests` (the dependency rule). Persistence, still without a database: `Persistence/PersistenceModelTests` reads
EF's relational model and checks every table, column (type, null rule), key, unique index, index, check, foreign key, the concurrency token,
value generation, that every name is snake_case, and the CLR types (wall times `DateTimeOffset` on `timestamptz`, no `DateTime`, `bigint` ↔
`long`); `Persistence/MigrationTests` checks that no model change lacks a migration. `Persistence/CityMappingTests` (no database) maps the cities of
`Persistence/SampleCities` (every phase, a frozen cycle, a cycle started at clock 0, completed and running research, era 2; a new empty city) to
rows and back and compares every value (roads, the purse, stores, needs, trips and a waiting research included, CR-0008), checks the columns of each phase and the road rows, and rejects each kind of broken row (roads and the logistics rows among them).
`Persistence/CityRepositoryTests` reads EF's change tracker after `Save` (no database), and checks that a load outside a transaction throws: a new city inserted with every row, a loaded city
(rows attached) merged row by row (city row, buildings, stores, needs, research, roads, trips: a changed level written, a new road inserted, removed ones deleted, a store row kept at 0), an unchanged city writing only the version and `updated_at`,
ledger rows and the receipt stamped with now. `Persistence/PlayerAndLedgerPersistenceTests`: every reason's text, a receipt's row and back, a new player's row, and the
ports' registration. `Persistence/PlayerEventPersistenceTests` (CR-0009): the rows `PlayerEventRepository.Add` stages, and
`PlayerEvents_Columns_AreExactlyThese`, the privacy guard of the table's columns.
On real PostgreSQL (`Category=Integration`, Docker running; `docs/testing/README.md`): `Persistence/MigrationDatabaseTests` (the committed
migrations on an empty database, once; a receipt stored under `InitialCreate` keeps its response through the change to `json`; the reset
migration deletes every player, city, receipt and ledger row; `AddPlayerEvents` keeps a player stored under `TripWaitingLeg`),
`Persistence/PlayerEventDatabaseTests` (CR-0009: an event with every value and one with the nullable ones null come back as written; the ids
follow the order given; deleting a player deletes their events; a negative city clock and an unknown player are refused),
`Persistence/CommandReceiptRepositoryDatabaseTests` (a receipt saved with its city is found with its text byte for byte; another request id
or another player's key finds nothing), `Persistence/CityRepositoryDatabaseTests` (through the server's registered ports, a scope per
request, loads inside a transaction: the content's starter city, the full sample city and one with every time, labor and quantity beyond 32 bits save and load equal; a save writes every table; a
loaded city's changes merge, a used-up store row staying at 0 and removed roads', needs' and trips' rows deleted; a stale `state_version` throws `ConcurrencyConflictException` with EF's
exception inside), `Persistence/CityTransactionDatabaseTests` (the runner: an exception after the writes rolls back the city, the ledger and
the receipt and frees the lock; a version changed without the lock is a conflict, rolled back, and leaves nothing staged for a later save; two transactions on one city serialize, the
second seeing the first's commit; a lock wait beyond the timeout is a conflict caused by `55P03`; the default timeout is 3 s; a request can't
lock a second city, through the runner or the repository; one transaction per request; player events recorded without a city save are
stored in order while `state_version` stays, and none of a work that throws, CR-0009-T1), `Persistence/SettleCityDatabaseTests` (`SettleCity`
through the server: the starter city after 0 s, 30 s and 2 h, saved only when time passed; a 1-hour research left alone for 30 h, its
`city_research` clock and the same ledger totals as a settle at 8 h 2 min; ledger sums equal the total deltas over four settles; repeated settles
at one instant change no row; a settle on a restarted host continues as one settle would; helpers in `Persistence/DatabaseCities`),
`Persistence/ConcurrencyDatabaseTests` (ADR-0009: 20 settles of one city queued behind its lock, at once or in waves while the clock moves
on, end as one settle at the final time; settles and transactions of other cities never wait for a held lock; helpers in
`Persistence/DatabaseLocks`), `Persistence/UnitOfWorkDatabaseTests` (a second player with a stored name throws `DuplicateKeyException`
naming `ux_players_dev_name`), `Auth/DevLoginDatabaseTests` (the first login's insert through the server, the Api module doc → Tests) and
`Persistence/ConstraintDatabaseTests` (the unique
tile index, `quantity >= 0`, `assigned_workers >= 0` and the three checks of `city_roads` refuse broken rows, by constraint name), and
`Audit/LedgerAuditDatabaseTests` (M0-64: `LedgerAuditSource` under the server's `LedgerAuditor` after a long random game over HTTP, and
a ledger row planted by hand, with a `DEV_ADJUST` reason, found).

## Known limitations
- A JSON problem stops the reader, so a file with a syntax error and a rule error shows only the syntax error until it is fixed.
- `city_buildings.phase` is free text: the database doesn't check that it names a phase of the engine; `CityMapping` does on load.
- A deadlock (`40P01`) or a serialization failure isn't mapped to a conflict: with one row lock per transaction, taken first, neither can
  happen in M0. The market's lock ordering (M2, `06`) revisits it.

- `Persistence/` (M1-12): `RefreshTokenRow`, `RefreshTokenConfiguration`, `RefreshTokenRepository` (`FOR UPDATE` rotation and family revocation), `PlayerDataExportRepository`, updated `PlayerRow`/`PlayerConfiguration` (guest secret hash, recovery code lookup/hash/salt, deletion timestamps), `LedgerEntryConfiguration` (detached FK so purged towns leave `ledger_entries` auditable), and migrations `AddGuestAuthAndRefreshTokens` and `AddRecoveryAndDeletion`.
- `Persistence/` (M1-13): `ClientErrorReportRow`, `ClientErrorReportConfiguration` (`client_error_reports`, indexed on `received_at`, zero player/personal-data columns), `ClientErrorReportRepository`, and migration `AddClientErrorReports`.

## CR-0024 playtest changes

Courier rows persist an optional walk origin. A reset updates the existing city and keeps its receipts and ledger history.

The `city_buildings.stockpile` flag persists a Trading Post's sale mode. The migration defaults existing rows to immediate selling and leaves stored orders in place. The application supplies the mode on writes.

`LedgerMapping` reads and writes `SETTLEMENT_UPKEEP_CONSUMED` through the existing ledger reason column.

## Tile discovery (CR-0035)

The tile discovery migration shifts the old Era I layout and records previously unlocked tiles. SurveyMapping persists the queue and work in the city row.

## Founding city state (CR-0042-T14)

`FoundingCityState` adds exact construction, production and research segment fields. `FoundingStateMapping` round-trips the pantry,
prepared research, Charter, Hall form and founding Chronicle counters as an optional object in the city row. `SurveyMapping`
reads missing fractional work as zero. The migration preserves legacy content versions and gives existing rows their original work rates.
The PostgreSQL repository test reloads a founding city between events and compares continued settlement with the city kept in memory.

Last updated: CR-0042-T14
