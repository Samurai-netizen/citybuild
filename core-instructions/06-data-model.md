# Data Model (PostgreSQL 18)

> **Built so far:** the tables below, with their keys, constraints and foreign keys, as the EF Core model and the migration `InitialCreate`
> (M0-19; `docs/modules/CityBuilder.Infrastructure.md`), and PostgreSQL 18.6 in Docker; the mapping to the engine's city state, the
> repositories and the unit of work (M0-20); the row lock and the write transaction, `ICityTransactionRunner` (M0-22); the settle with its
> ledger rows (M0-23); the first login's insert of a player and their city (M0-25); the command receipts, their lookup, a command's ledger
> rows and the migration `ReceiptResponseAsJson` (M0-26); `city_roads` with the migration `AddCityRoads`, its mapping and the `COST_ROAD`
> rows (CR-0008-T1 part D); `cities.purse` and `next_trip_id`, `city_stores`, `city_project_needs`, `city_research_needs` and `city_trips`
> in place of `city_inventory`, with the reset migration `LogisticsStoresTripsAndReset` (D10), their mapping and the
> `SETTLEMENT_DELIVERED` and `SETTLEMENT_REFUNDED` rows (part E); `city_couriers`, `city_courier_loads` and `city_route_actions` with
> the migration `AddCouriersAndRoutes` and their mapping (part G); `cities.last_seen_unix` with the migration `AddLastSeen` (part H);
> `city_delivery_lines`, `cities.next_line_id` and the trips' `remaining` and `leg` with the migration `AddDeliveryLines` (CR-0008-T3,
> amendment 1); `city_buildings.paused` with the migration `AddBuildingPaused` (amendment 2); `player_events` with the migration
> `AddPlayerEvents` and `PlayerEventRepository` (CR-0009-T1); `city_buildings.queued_order` and `cities.next_queued_order` with the
> migration `AddBuilderQueue` (CR-0013, M1-02). A task that builds a part updates this line.
>
> **As built:** this file is the normative schema. The schema the EF Core model defines today, every table, column, key, index and check
> constraint and the migrations in order, is generated in `docs/reference/generated/db-schema.md` and checked in CI (M0-61).

PostgreSQL is the only source of truth. Wall timestamps are `timestamptz` (UTC). Simulation times and labor
are `bigint` city-clock seconds and worker-seconds. Quantities are `bigint`. Item, building, research and era ids are `text` from content.

## Tables (M0)

| Table | Key columns | Constraints / notes |
|---|---|---|
| `players` | `id uuid pk`, `dev_name text null`, `install_secret_hash bytea null`, `recovery_code_lookup bytea null`, `recovery_code_hash bytea null`, `recovery_code_salt bytea null`, `deletion_requested_at`, `deleted_at`, `created_at` | `unique(dev_name)`, `unique(install_secret_hash)`, `unique(recovery_code_lookup)` (M1-12); after grace-period purge, personal/credential columns are cleared and `deleted_at` is set |
| `refresh_tokens` | `id uuid pk`, `player_id uuid`, `family_id uuid`, `token_hash bytea`, `created_at`, `expires_at`, `revoked_at null`, `replaced_by_id uuid null` | `unique(token_hash)`, `index(family_id)`, `index(player_id)`; FK to `players` cascade (M1-12); rotated on refresh and family-revoked on reuse |
| `cities` | `id uuid pk`, `player_id uuid`, `era smallint`, `clock_seconds bigint`, `last_settled_unix bigint`, `last_seen_unix bigint`, `next_building_id int`, `purse bigint`, `next_trip_id int`, `next_line_id int`, `next_queued_order int` (default 1; CR-0013, migration `AddBuilderQueue`), `research_id text null`, `research_started_at bigint null`, `research_ends_at bigint null`, `state_version bigint`, `content_version text`, `created_at`, `updated_at` | `unique(player_id)` (one city per player); checks: `era >= 1`, `purse >= 0` (the currency, `04` §16), `next_trip_id >= 1`, `next_line_id >= 1`, `next_queued_order >= 1`; `state_version` is a concurrency token; `research_started_at` and `research_ends_at` are null while a running research waits for goods; a paused research keeps its start and has no end |
| `city_stores` | `(city_id, building_id, item_id) pk`, `quantity bigint` | `check (quantity >= 0)`; FK to `city_buildings`, cascade; a row per good the store holds, kept at 0 (CR-0008) |
| `city_project_needs` | `(city_id, building_id, item_id) pk`, `quantity bigint` | `check (quantity > 0)`; FK to `city_buildings`, cascade; the goods a construction site or a waiting upgrade still needs; no rows = no project waiting |
| `city_research_needs` | `(city_id, item_id) pk`, `quantity bigint` | `check (quantity > 0)`; FK to `cities`, cascade; only while the running research waits at the science building |
| `city_trips` | `(city_id, trip_id) pk`, `source_id int`, `target_id int`, `item_id text`, `quantity bigint`, `departed_at bigint`, `arrives_at bigint`, `remaining bigint` (default 0), `leg text` (default `ToTarget`) | checks: `quantity > 0` on a `ToTarget` leg; on a `ToSource` leg `quantity = 0 and remaining > 0` (back for the next load) or `quantity > 0 and remaining = 0` (carrying back what the target didn't take); `quantity > 0 and remaining = 0` on a `Waiting` leg (at the source until its store has room); `quantity = 0 and remaining > 0` on a `BlockedAtSource` leg and the two `ToSource` shapes on a `BlockedAtTarget` leg (waiting for a path, M1-03, migration `BlockedWalkers`); `remaining >= 0`, `arrives_at > departed_at`; FK to `cities`, cascade; the row changes at each end of a leg and goes when the trip ends (amendment 1, migration `AddDeliveryLines`; the two load-back shapes since M0-C-3, migration `TripWaitingLeg`) |
| `city_buildings` | `(city_id, building_id) pk`, `type_id`, `x smallint`, `y smallint`, `level smallint`, `assigned_workers smallint`, `phase text`, `phase_started_at bigint null`, `phase_ends_at bigint null`, `target_level smallint null`, `cycle_labor bigint null`, `labor_remaining bigint null`, `segment_started_at bigint null`, `paused boolean` (default false; CR-0008 D23, migration `AddBuildingPaused`), `stockpile boolean` (default false; CR-0028, migration `AddTradingPostStockpile`), `queued_order int null` (the builder queue, CR-0013, migration `AddBuilderQueue`: set on a `Queued` construction and on a building whose upgrade is queued) | `unique(city_id, x, y)`; checks: `x, y >= 0`, `level >= 1`, `assigned_workers >= 0`, `labor_remaining >= 0`, `NOT paused OR phase NOT IN ('Constructing', 'Queued')`, `NOT stockpile OR phase NOT IN ('Constructing', 'Queued')`, `queued_order IS NULL OR queued_order >= 1`; a `Queued` row has no phase times |
| `city_research` | `(city_id, research_id) pk`, `completed_at bigint` | completed nodes only |
| `command_receipts` | `(player_id, request_id) pk`, `command_type`, `payload_hash bytea`, `response_json json`, `created_at` | Successful commands only; `json`, not `jsonb`, keeps the response text as written (decision 041); cleanup job later |
| `ledger_entries` | `id bigint identity pk`, `city_id`, `item_id`, `delta bigint`, `balance_after bigint`, `reason text`, `ref_type text`, `ref_id text`, `created_at` | `index (city_id, created_at)`; no FK to `cities` (M1-12) so purged towns leave the resource ledger auditable |
| `player_events` | `id bigint identity pk`, `player_id uuid`, `event_type text`, `detail text null`, `outcome text null`, `value bigint null`, `city_clock bigint`, `created_at` | `index (player_id, created_at)`, `index (event_type, detail)`; `check (city_clock >= 0)`; FK to `players`, cascade; the player metrics (CR-0009): append-only, the player's id and content ids only, never a name, token, address or request body (`07`); never read by game code (`02` rule 23); read only by the metrics report, `tools/MetricsReport`, in a read-only transaction (CR-0009-T2); `id` orders the events of one request, which share `created_at` |

Ledger reasons in M0: `STARTING_GRANT`, `SETTLEMENT_PRODUCED`, `SETTLEMENT_CONSUMED`, `COST_PLACE`, `COST_UPGRADE`,
`REFUND_UPGRADE`, `COST_RESEARCH`; CR-0008 adds `COST_ROAD` (part D), `SETTLEMENT_DELIVERED` and `SETTLEMENT_REFUNDED` (part E; below);
M1-04 adds `REWARD_GOAL` (a claimed Chronicle goal's coins, positive, `ref_type` `command`, `ref_id` the request id); M1-05 adds
`ORDER_GOODS` (a fulfilled order's or caravan's goods, negative, per item) and `ORDER_PAYMENT` (its price, positive), both `ref_type`
`command`, `ref_id` the request id; M1-06 adds `REFUND_DEMOLISH` (a demolished building's share of coins and a running cycle's inputs,
positive), `DEMOLISH_GOODS_LOST` (the goods lost with it, negative, per item) and `REFUND_RESEARCH` (a cancelled research's share of coins,
positive), all `ref_type` `command`. `DEV_ADJUST` is written only by the developer's goods script of the server panel (`server-panel/goods.sql`, CR-0006) on the dev database,
never by the server (`ref_type` `dev-panel`, `ref_id` the mode: add, remove or set); the delta is the change really made. Later: `MARKET_ESCROW`, `MARKET_PROCEEDS`, `MARKET_FEE`, `MAILBOX_DELIVERY`, `ERA_CHARTER`.
A settlement writes, per item in ordinal order, one `SETTLEMENT_PRODUCED` row (its total output), one `SETTLEMENT_REFUNDED` row (inputs
given back when an upgrade started at its last delivery), one `SETTLEMENT_CONSUMED` row (its total input, negative) and one
`SETTLEMENT_DELIVERED` row (goods walkers handed to projects, negative), each only when it is not 0, with `ref_type` = `settlement` and
`ref_id` = the settlement's id, a UUID v7 made for it (there is no settlements table). Each `balance_after` runs on from the item's city
total before the settlement (`04` §16: stores, loads, the purse), so the gains first keep every balance ≥ 0, and the last one of an item
equals its total. A command's rows go between its settlement's, in the order things happened (decision 042): the
advance's rows, then the command's (`REFUND_*`, then `COST_*`, each per item in ordinal order, `ref_type` = `command`, `ref_id` = the
`requestId`), then the closing zero-length advance's `SETTLEMENT_*` rows, with the settlement's reference. The closing advance can consume
what an upgrade refunded, so its rows never come first.
CR-0042-T8 adds `SETTLEMENT_UPKEEP_CONSUMED`. Each row debits whole supply goods opened from the hall pantry for the
settled interval. It uses the same settlement reference as recipe consumption and project deliveries.

Derived on load, never stored: reserved outputs, stall reasons, workers provided/on trips/free, builders busy, effective store limits and
labor, city totals, a building's project.

## Tables for logistics (CR-0008: `city_roads` built in CR-0008-T1 part D, the stores, needs and trips above in part E, the courier tables in part G, `last_seen_unix` in part H)
| Table / column | Key columns | Constraints / notes |
|---|---|---|
| `cities` + `last_seen_unix bigint` (built) | — | the server second of the last request that settled the city (not a replay), on the same clock as `last_settled_unix`; it never decreases; migration `AddLastSeen` sets it to `last_settled_unix` for stored cities |
| `city_roads` (built) | `(city_id, x, y) pk`, `x smallint`, `y smallint`, `level smallint`, `kind text` (`road` or `bridge`; M1-03, migration `MapRoadKindAndReset`, default `road`) | `x, y >= 0`, `level >= 1`, `kind in ('road', 'bridge') and (kind = 'road' or level = 1)` (a bridge has one level); never on a building's tile (the engine checks it on load); FK to `cities`, cascade; a removed road's row is deleted |
| `city_couriers` (built) | `(city_id, station_id, slot) pk`, `state text`, `to_stop smallint`, `departed_at bigint null`, `arrives_at bigint null`, `stamina_seconds bigint`, `waits_at int null` (M1-03) | `waits_at` is set exactly in the state `Blocked`: the building the courier waits at for a path (migration `BlockedWalkers`); `slot >= 1`, `to_stop >= 0`, `stamina_seconds >= 0`, a walk has both times (`departed_at >= 0`, `arrives_at > departed_at`) or neither; `state` is the API's spelling; the times are set exactly while walking or returning; FK `(city_id, station_id)` to `city_buildings`, cascade |
| `city_courier_loads` (built) | `(city_id, station_id, slot, item_id, from_building_id) pk`, `quantity bigint` | `quantity > 0`; FK to `city_couriers`, cascade; `from_building_id` gets the goods back when the courier is stopped (no FK; the engine checks it names a building of the city) |
| `city_delivery_lines` (built, amendment 1) | `(city_id, station_id, slot, line_id) pk`, `source_id int`, `target_id int`, `item_id text`, `quantity bigint` | `quantity > 0`, `source_id <> target_id`, `slot >= 1`; `line_id` is unique in the city (given out by `cities.next_line_id`; no index of its own checks it); FK `(city_id, station_id, slot)` to `city_couriers`, cascade (the key's first columns, so no index of its own); a courier runs its lines in `line_id` order; the row goes when the line ends or is cancelled; `cities.next_line_id int` (default 1, `>= 1`) gives the ids (migration `AddDeliveryLines`) |
| `cities` + Chronicle columns (built, M1-04) | `chronicle_chapter smallint`, `orders_fulfilled bigint`, `caravans_fulfilled bigint`, `town_named boolean` (defaults 0, 0, 0, false) | `chronicle_chapter >= 0`, `orders_fulfilled >= 0`, `caravans_fulfilled >= 0`; the open chapter and the Chronicle's counters (`04` §20); a city stored before M1-04 keeps chapter 0 until its next settle opens chapter 1 (migration `AddChronicle`) |
| `city_goals` (built, M1-04) | `(city_id, goal_id) pk`, `completed_at bigint`, `claimed_at bigint null` | `completed_at >= 0`, `claimed_at is null or claimed_at >= completed_at`; one row per completed goal, never deleted; `claimed_at` is set once, by `claim-goal-reward`; FK to `cities`, cascade |
| `city_chronicle_counters` (built, M1-04) | `(city_id, item_id) pk`, `produced bigint`, `baseline bigint` | `produced >= 1`, `baseline >= 0 and baseline <= produced`; what the city's cycles made of the item since the Chronicle began, and that counter when the open chapter opened; a row only for an item made; FK to `cities`, cascade |
| `city_decorations` (built, M1-04) | `(city_id, decoration_id) pk`, `count bigint` | `count >= 1`; the decorations the city owns and has not placed (M1-06 places them); FK to `cities`, cascade |
| `cities.town_name` (built, M1-06) | `town_name varchar(40) null` | the town's name, null until the player names it (the snapshot shows the content's `townName.defaultName`); checked by the shared `TownNameRules` before it is stored (migration `AddTownManagement`) |
| `city_placed_decorations` (built, M1-06) | `(city_id, x, y) pk`, `decoration_id text` | `x >= 0 AND y >= 0` (`ck_city_placed_decorations_tile`); one decoration standing on a tile, none on a building's or a road's tile (the engine's check); FK to `cities`, cascade |
| `cities` + order board columns (built, M1-05) | `order_seed bigint`, `clock_origin_unix bigint`, `orders_open boolean`, `next_order_number bigint` (default 1), `next_caravan_at bigint null`, `caravans_arrived bigint` | `next_order_number >= 1`, `caravans_arrived >= 0`; open: `next_caravan_at >= 0`; closed: `next_order_number = 1`, `caravans_arrived = 0`, `next_caravan_at` null (`ck_cities_orders_open`). The seed and the clock origin (the Unix second of city clock 0) feed the generator (`04` §21) and are never sent to a client; migration `AddMerchantOrders` sets them for stored cities in SQL (the seed from the id's last 16 hex digits, as `OrderSeed.Of`; the origin `last_settled_unix - clock_seconds`) with the board closed, so the next settle opens it when the city has a Trading Post |
| `city_orders` (built, M1-05) | `(city_id, slot) pk`, `order_number bigint null`, `merchant_id text null`, `price bigint null`, `created_at bigint null`, `decoration_id text null`, `refill_at bigint null` | one row per board slot, slots from 0 without a gap, and the caravan in town as slot −1 (`slot >= -1`); a row holds an order (`refill_at` null, `order_number >= 1`, merchant, `price >= 0`, `created_at >= 0`) or is an empty slot (`slot >= 0`, `refill_at >= 0`, the rest null) (`ck_city_orders_held`); only the caravan has a decoration (`ck_city_orders_decoration`); FK to `cities`, cascade; the caravan's row goes when it is fulfilled or leaves |
| `city_order_goods` (built, M1-05) | `(city_id, slot, item_id) pk`, `quantity bigint` | `quantity > 0`; the goods of the order held in the slot (−1 the caravan); FK `(city_id, slot)` to `city_orders`, cascade; the mapping refuses goods of an empty slot |
| `city_route_actions` (built) | `(city_id, station_id, slot, stop_index, action_index) pk`, `building_id int`, `kind text`, `item_id text`, `amount text` | `slot >= 1`, indices from 0, `kind in ('take', 'put')`; a route is its actions in order, its stops without a gap; every action of one stop names the same building (the mapping checks both on load); `amount` as the API writes it (`05`); FK `(city_id, station_id)` to `city_buildings`, cascade; a slot's route may outlive its courier |

- **Ledger (CR-0008):** `balance_after` is the item's **city total** (`04` §16). Coins go through the purse: `COST_*` rows are coins only.
  New reasons (built, parts D and E): `COST_ROAD` (placing and upgrading roads, one row per item and command like every `COST_*`), `SETTLEMENT_DELIVERED` (goods walkers handed to projects, negative,
  per settlement and item) and `SETTLEMENT_REFUNDED` (inputs back when an upgrade started inside the advance). A move between two stores, a
  load and a returned load change no total and write no row. The starting grant is coins only.
- The local upgrade stock command records spent goods as `COST_UPGRADE` and any returned cycle inputs as `REFUND_UPGRADE`. Store and outstanding need rows are updated in the same city transaction.
- **Reconciliation (audited, M0-64):** each city's ledger starts with its `STARTING_GRANT`; each row's `balance_after` is the sum of the
  item's deltas up to and including it (the balance before plus its `delta`, from 0); and each item's sum of deltas is its city total. `LedgerAuditor` checks
  all three on the stored rows (no settle, no write; `docs/testing/README.md`). `DEV_ADJUST` rows count like any other.
- **The reset migration (CR-0008 D10, built in part E as `LogisticsStoresTripsAndReset`):** it deletes every player and everything of theirs (cities and their rows, receipts,
  ledger rows) on the database it runs on, so each dev name logs in to a new starting city; the content numbers stay in the content file.
  The owner approved it (G-Destructive, OD-14).
- **The map reset (M1-03, `MapRoadKindAndReset`):** the same deletes, so every city starts on the map of `29`; the owner chose it over keeping
  old cities as all grass (build log BL-20261124-01, decision 1). These two are the migrations that delete data.
- **Mapping (CR-0008, built):** a construction site is `Constructing` with `phase_started_at` and `phase_ends_at` null and need rows; an upgrade
  waiting for goods is `Idle` or `Producing` with need rows; every other phase as below.

**Mapping to the engine** (`CityMapping`, M0-20):
- `city_buildings`: a nullable column is null exactly when the building's phase doesn't use it, where the engine keeps 0. Constructing uses
  `phase_started_at`, `phase_ends_at`; Upgrading those and `target_level`; Idle none; Producing `phase_started_at`, `cycle_labor`,
  `labor_remaining`, `segment_started_at`, and `phase_ends_at` unless the cycle is frozen (no workers). A cycle can start at clock 0, so 0
  is never a stand-in for null. `phase` is the API's spelling (`Constructing`, `Upgrading`, `Idle`, `Producing`).
- An empty research slot has no id, times, work segment or need rows. Waiting research has an id and need rows. Supplied research
  has an id and a start. Its end is null at zero workers when staffed rules apply.
- `research_segment_started_at`, `research_total_work`, `research_remaining_work` (bigints) and `research_workers` (integer)
  preserve the staffed research's current segment. A pre-staffing active slot carries `research_legacy_until` (bigint), the cutover
  city clock calculated when the migration runs. Settlement completes an earlier timer at the old end or converts its accrued progress
  at the cutoff under the city lock. Existing need rows remain until delivery. Rolling back requires restoring a pre-migration backup.
- `city_research.completed_at` is the city-clock second the research completed: its `research_ends_at`. The engine keeps only the ids;
  the server's city aggregate keeps the clocks and records each one when an advance completes the research.
- `city_stores`: a store row stays at 0 when its goods are taken (an upsert); a good the level no longer holds keeps its row until it is
  empty. `city_project_needs`, `city_research_needs` and `city_trips` rows are deleted when a need is filled or a trip ends; `city_delivery_lines` rows when a line ends or is cancelled.
- A row that breaks these rules or the engine's fails the load; a broken city is never settled and saved over.

A column without `null` in the table is `NOT NULL`; `ledger_entries.ref_type` and `ref_id` are nullable too (a `STARTING_GRANT` has no
reference). `players.id` and `cities.id` are set by the application; `ledger_entries.id`, `player_events.id` and `client_error_reports.id` are identities.

**Operations diagnostics (`client_error_reports`, M1-13):** standalone table (`id`, `client_version`, `platform`, `error_type`, `message`, `stack_trace`, `context`, `received_at`, indexed on `received_at`) storing bounded client error reports from `POST /api/v1/client-errors` with **no** foreign key to `players` and zero personal data; pruned after 30 days (`scripts/ops/prune-client-errors.sql`).

**Foreign keys:** `cities.player_id` → `players`; `city_buildings`, `city_research`, `city_research_needs`, `city_roads`, `city_trips`,
`city_goals`, `city_chronicle_counters`, `city_decorations`, `city_placed_decorations` and `city_orders` →
`cities`, `city_stores`, `city_project_needs`, `city_couriers` and `city_route_actions` → `city_buildings`, `city_courier_loads` and
`city_delivery_lines` → `city_couriers`, `city_order_goods` → `city_orders`, with `ON DELETE CASCADE`
(the city owns its state); `ledger_entries.city_id` → `cities` and `command_receipts.player_id` → `players` with `ON DELETE RESTRICT` (the audit
trail never disappears with what it belongs to), and `cities.player_id` is `RESTRICT` as well. `player_events.player_id` → `players` is
`ON DELETE CASCADE`: the events are analytics, not audit, so a player's events go with the player (CR-0009).

**Names:** snake_case everywhere, constraints included: `pk_<table>`, `ux_<table>_<columns>` (unique), `ix_<table>_<columns>`,
`fk_<table>_<principal>_<column>`, `ck_<table>_<column>`.

The Telegram development tool (CR-0036) uses `command_receipts` with type `dev.telegram.offline-skip`. Its receipt and settlement ledger commit with the city in one transaction. Its setup script installs a partial unique index on the skip request id in the dedicated development database. The index prevents the same Telegram message from being applied to two cities if the allowlist changes before a replay.
### Tile discovery (CR-0035)

`cities.survey` is nullable `jsonb`. When set it contains `discovered`, `queue` and `workDone`. The same city row lock protects edits and settlements. Null is an empty discovery state. The migration shifts old Era I building, decoration and road coordinates by (+8, +8), then records cells unlocked by the old research. Southern rows outside the new discovery limit hold previously open legacy tiles. Existing buildings keep their relative coordinates and ids. Rolling back the map migration requires restoring a pre-migration backup.

## Write transaction pattern

```
BEGIN
  SELECT * FROM cities WHERE player_id = @p FOR UPDATE      -- serializes all writes to this city
  SELECT id FROM players WHERE id = @p AND deletion_requested_at IS NULL AND deleted_at IS NULL FOR SHARE
  if no active player, roll back and return AUTHENTICATION_REQUIRED
  (command) SELECT receipt → replay or conflict, then ROLLBACK
  (workforce transfer) compare expectedStateVersion with the locked row → stale version, then ROLLBACK
  load city_buildings, city_stores, city_project_needs, city_research, city_research_needs, city_roads, city_trips,
       city_couriers, city_courier_loads, city_route_actions, city_delivery_lines, city_goals, city_chronicle_counters, city_decorations,
       city_orders, city_order_goods, city_placed_decorations
  settle → mutate (if command) → zero-length advance
  UPDATE cities SET …, state_version = state_version + 1 WHERE id = @c AND state_version = @v
  upsert buildings, upsert stores, merge needs, research needs, roads and trips (insert, update, delete), insert research completions,
  insert ledger rows, insert receipt, insert player_events (those recorded so far)
  (after the work) insert player_events recorded without a city save, or after it  -- CR-0009; the cities row is not touched
COMMIT
```

- **Account deletion (M1-16).** Read the player in a separate statement after the city lock. Under read committed this sees
  a deletion that committed while waiting. The shared player lock conflicts with the deletion update until the city transaction
  ends. Both checks precede settlement and replay. Read-only ledger audits can still inspect the retained city.
- **Nothing changed** (no time elapsed, the same content, nothing produced, consumed, completed or started): the city is not written, so
  `state_version` and `updated_at` stay. The transaction commits empty, unless the work recorded a player event (CR-0009): then only its
  `player_events` rows are inserted. Repeated settles at one instant write no city rows.
- **Business-rule rejection:** the settlement is committed (time passed is real), but there is no mutation and no receipt. Its
  `command.<type>` event is written: with the settlement's save, or alone at an instant where nothing else changed (`state_version` stays).
- **Settlement events (CR-0009):** a settle, alone or in a command, records one `research.completed` (detail the research id) and one
  `building.completed` (detail the type, `value` the new level) per completion, before the command's event. **Limitation:** an event's
  `city_clock` and `created_at` are those of the request that settled the city, not of the second the completion happened inside the window,
  so a completion during a long offline gap is dated at the player's return (the city's `research_completed_at` has the exact second).
- **Session events (CR-0009):** a settle, alone or in a command, more than `Metrics:SessionGapSeconds` (default 1800, real time) after
  the player's last-seen second (read before the settle marks the city seen) records `session.start` first; a session start always moves
  `last_seen_unix`, so the city is saved. The first dev login writes `player.created` and `session.start` with the new player and city;
  a later login writes none. A replay, a conflict and a shape refusal settle nothing and start no session.
- **Unexpected exception:** full rollback; nothing is committed.
- **Unique violation on the receipt insert** (two identical requests raced): roll back, read the stored receipt, return it (a different
  payload hash: `IDEMPOTENCY_CONFLICT`; no receipt behind it: the exception propagates).
- **As built (M0-26, `CommandPipeline`):** the runner has loaded the child rows with the lock before the receipt lookup runs; a replay or a
  conflict stages nothing, so its commit is empty, the same as a rollback. A successful command always saves, receipt included, even when
  its mutation changed nothing.
- A lock wait timeout (configure ~3 s) → `CONCURRENCY_CONFLICT`; the client retries with the same `requestId`.
  Built as `Database:LockTimeoutMilliseconds` (default 3000), set per transaction as `lock_timeout`.
- The `FOR UPDATE` lock is the primary guard. The `state_version` check is a second guard that turns any unlocked
  write path (a bug) into a loud failure instead of a silent lost update.
- **One entry point (M0-22):** a use case changes a city only through `ICityTransactionRunner.RunAsync(playerId, work)`: it begins the
  transaction, takes the lock and loads the city, runs the work (which saves the city once, `CityTransaction.SaveAsync`), and commits when
  the work returns; an exception rolls everything back. The player events the work records (`CityTransaction.Record`, CR-0009) are
  written with that save; those recorded without a save, or after it, are written by the runner after the work and before the commit
  (`CityTransaction.FlushEventsAsync`). So an event exists exactly when its transaction commits. A request runs it once, so it never locks a second city; the repository also
  refuses a load outside a transaction or of a second city; a rollback leaves nothing staged for a later save (M0-24). A lock timeout and a
  stale `state_version` both surface as
  `ConcurrencyConflictException`, which the API maps to `CONCURRENCY_CONFLICT`. The modules: `docs/modules/CityBuilder.Application.md`,
  `CityBuilder.Infrastructure.md`.

**The first login (M0-25):** one transaction inserts the player, the starter city (all its rows, `state_version` 1) and one `STARTING_GRANT`
ledger row for the starting purse (coins only since CR-0008), so the ledger reconciles with the totals from its first row. It is the one city write without the
row lock (there is no row yet, ADR-0009) and goes through `INewCityRepository`, which only `DevLogin` holds. Two first logins of one name:
`unique(dev_name)` refuses the second insert (`DuplicateKeyException`), and that login returns the first one's player.

## Lock ordering (binding now, matters from M2)
1. The acting player's own city row. **Never lock another player's city.**
2. The same player's active account row for share, through commit (M1-16).
3. Then shared aggregates (per-item market lock, guild row).
4. Then rows inside them in ascending id.
Effects for other players go to `mailbox_deliveries` and are applied by their own next settle. Why, and why this can't deadlock:
`docs/adr/ADR-0009-row-lock-own-city.md`; concurrent settles are tested there (M0-24).

## Planned tables (not M0 — for orientation)
`accounts` (M1), `market_orders`, `market_trades`, `mailbox_deliveries`, `item_price_history`, `guilds`,
`guild_members`, `guild_projects` (M2). See `26-open-market.md`.

## Founding city persistence (CR-0042-T14)

`FoundingCityState` is additive. It keeps existing `cities.content_version` values.

| Table | Added columns | Constraints and defaults |
|---|---|---|
| `city_buildings` | `construction_workers int`, `construction_work_remaining bigint`, `construction_segment_started_at bigint`, `construction_under_shortage boolean` | Nonnegative crew count, work and segment start. Defaults are 0 and false. A crew project retains its phase start while it waits on goods or workers and can have no end. |
| `city_buildings` | `cycle_speed_permille int`, `labor_remaining_fraction int` | Production segment speed 0–1000 (default 1000). Fractional worker-seconds in thousandths, 0–999 (default 0). |
| `cities` | `research_speed_permille int`, `research_remaining_fraction int` | Staffed research speed 0–1000 (default 1000) and fractional worker-seconds in thousandths, 0–999 (default 0). |
| `cities` | `founding_state jsonb null` | An object containing pantry stock, coverage and grace spent, the paid prepared research and outstanding goods, Charter completion and Hall form, supply counters and epilogue baseline. Null restores the legacy defaults. |

The existing `survey` object also stores fractional work. Older objects without that field restore zero. Derived worker totals, current
shortage reasons and effective rates are computed from the loaded city and content. The segment speed stored with active work accounts
for time already spent at that rate.

## EF Core conventions
- Mappings live in `Infrastructure` (`IEntityTypeConfiguration<T>`); there are no attributes on domain types.
- Persistence models are separate from Simulation types. Mapping is explicit and round-trip tested.
- Use snake_case naming, written out in each configuration. Migrations are committed. Never edit an applied migration; add a new one
  (`docs/how-to/add-migration.md`).
- Migrations are applied at startup only in Development (`Database:ApplyMigrationsAtStartup`); elsewhere on purpose, never as a side effect.
- Read paths that don't settle (e.g. content) use `AsNoTracking()`.
- Integration tests run against a real PostgreSQL 18.6 container (Testcontainers), never SQLite or InMemory.

## Docker note
The official `postgres:18` images changed their data directory layout. Mount the volume at `/var/lib/postgresql`
(not `/var/lib/postgresql/data`), and verify this against the image docs when setting up. Verified for `postgres:18.6` in M0-19: the image
declares `/var/lib/postgresql` as its volume and keeps the data in `/var/lib/postgresql/18/docker` (`docker-compose.yml`).

## Era I playtest changes (CR-0024)

`city_couriers.walk_from_id` is an optional walking origin. Earlier persisted walks have null. The existing `to_stop` can hold
the extra leg of a delivery line, which remains in the queue until its excess load is back in storage.

A city restart merges a starter state into the same city row. Existing ledger and receipt rows remain. Ledger reasons
`RESTART_DISCARDED` and `RESTART_GRANT` record negative and positive net deltas, with the reset's request id as reference.
