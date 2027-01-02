# CityBuilder.Application

**Path:** `server/src/CityBuilder.Application/` · **Kind:** .NET class library (`net10.0`) ·
**References:** `CityBuilder.Domain`, `CityBuilder.Simulation` ·
**Referenced by:** `CityBuilder.Api`, `CityBuilder.Infrastructure`, `CityBuilder.Application.Tests`

> *Growing.* The ports `IContentProvider` (M0-07b), `ICityRepository`, `IPlayerRepository` and `IUnitOfWork` (M0-20) exist, the city
> transaction `ICityTransactionRunner` (M0-22), and the settle use case `SettleCity` on it (M0-13, complete with M0-23); the dev login
> `DevLogin`, `ICurrentPlayer` and `INewCityRepository` (M0-25); the command pipeline `CommandPipeline` with `ICityCommand` and the receipt
> port, and the settle's steps shared with it, `CitySettler` (M0-26); the commands `PlaceBuildingCommand` (M0-29), `UpgradeBuildingCommand`
> (M0-31), `AssignWorkersCommand` (M0-32) and `StartResearchCommand` (M0-33); the road commands `PlaceRoadsCommand`, `UpgradeRoadsCommand`
> and `RemoveRoadsCommand` (CR-0008-T1 part D); `StartTripCommand` (part E), `SetRouteCommand` (part G); presence (`PresencePolicy`,
> `CityAggregate.LastSeenUnixSec`) and `ReenergizeCouriersCommand` (part H); `CancelDeliveryCommand` and `SetPausedCommand` (CR-0008-T3);
> `ClaimGoalRewardCommand` (M1-04); `FulfilOrderCommand`, `DismissOrderCommand` and `OrderSeed` (M1-05); the town-management commands
> (M1-06).

For road placement, the shared content precheck rejects forest and rock. Roads on fertile soil follow the usual placement and removal rules. Building placement uses the shared site rule.

Settlement handles the research staffing cutover in the same advance as deliveries and old timer completions. A staffing command uses the settled clock to change the rate.

## Purpose
The use cases (`SettleCity`, `DevLogin`, `PlaceBuilding`, `UpgradeBuilding`, `AssignWorkers`, `StartResearch`, the three road commands, `StartTrip`, `SetRoute`, `ReenergizeCouriers`, `CancelDelivery`, `SetPaused`), the ports they
need (`ICityRepository`, `IUnitOfWork`, `IContentProvider`, `ICommandReceiptRepository`) and the command pipeline, as described in
`core-instructions/03-architecture.md`. It decides what happens; it doesn't know about HTTP or databases.

`OfflineTimeSkip` is used by the standalone Telegram development tool. It settles the real window and runs a separate interval with absence from the start. Both advances share a transaction and a single save. A replay returns the clock from the existing receipt.

## Key types
| Type | Responsibility |
|---|---|
| `Content/IContentProvider` | The port for the catalog set. `Content` is the creation default and `ForCity(version)` resolves the saved version for settlement, commands, offline skips and ledger audits. `ICityContentVersionReader` supplies the stored version for the content endpoint without locking the city |
| `Cities/CityAggregate` | A player's city as the server keeps it: `CityId`, `PlayerId`, the engine's `State` (`CityState`), `LastSettledUnixSec` (the server second of the last settle, wall time, separate from the city clock; `06` `last_settled_unix`), `StateVersion` (as loaded), `ContentVersion`, and `ResearchCompletedAt`, the city-clock second each completed research completed (the engine keeps only the ids; `06` `city_research.completed_at`). `Advance(content, seconds)` runs `Simulator.Advance` and records the completion seconds reported by the engine, including a prepared node that also finishes in the window; advance a city only through it. `MarkSettled(second, contentVersion)` records the settlement's end and the content it ran with, and never lets the last settled second decrease |
| `Cities/ICityRepository` | The port to the stored cities: `LoadForUpdateAsync(playerId)` locks the city row for the rest of the transaction and loads it (a missing city or inactive account throws `CityNotFoundException`; outside a transaction, or for a second city, it throws `InvalidOperationException`) and `Save(city, ledger, receipt)`, which only stages the city, its `LedgerEntry` rows and the optional `CommandReceipt`; a city the repository didn't load is inserted. Implemented by `CityRepository` in Infrastructure. Only the runner uses it |
| `Cities/ICityTransactionRunner`, `Cities/CityTransactionRunner` | The one way a use case changes a city (`06`, write transaction pattern): `RunAsync(playerId, work)` begins the transaction (`IUnitOfWork.BeginTransactionAsync`), locks and loads the acting player's city, runs the work, and commits when it returns; any exception rolls everything back and propagates. Between the work and the commit it writes the player events the work recorded and didn't write with the save (`CityTransaction.FlushEventsAsync`, CR-0009-T1). Scoped, one per request, and it runs once: a second or nested run throws before it locks anything, so a request never locks a second city. Registered by Infrastructure's `AddCityBuilderPersistence` |
| `Cities/CityTransaction` | What the work gets: the locked `City`; `SaveAsync(ledger, receipt)`, which stages the city and writes it inside the transaction (`state_version` + 1), once; and `Record(playerEvent)` (CR-0009-T1), which keeps an event of the city's player for the next write: the save, or the runner's before the commit (`IPlayerEventRepository.Add`). Another player's event throws; after the work ends both throw |
| `Persistence/ConcurrencyConflictException` | Another request got in the way: the lock wasn't granted within the lock timeout, or the stored `state_version` wasn't the loaded one. Nothing was committed; the API answers `CONCURRENCY_CONFLICT` (`05`; the command endpoints and the global handler map it, M0-34); the pipeline lets it propagate |
| `Persistence/CityNotFoundException` | The player named by a verified token has no accessible city, including during pending deletion. Nothing was committed. The API answers `AUTHENTICATION_REQUIRED` (`05`). |
| `Metrics/CommandEvents` | What a command's player event says (CR-0009-T1): `BuildingType`, `BuildingTypeOf`, `Research`, `Item` give an id only when the content (or the city) has it, so no client text reaches the table; `Outcome(code)` spells an error code as the API does (`INSUFFICIENT_RESOURCE`; a test holds it to the catalogue) |
| `Metrics/SettlementEvents` | What a settlement completed as player events (CR-0009-T1): `Of(city, settlement, now)` gives one `research.completed` per completed research (detail the id) and one `building.completed` per completed construction or upgrade (detail the type, `value` the level it now has), at the settled city clock; `SettleCity` and both branches of `CommandPipeline` record them after `Close()`, before the command's event |
| `Metrics/SessionPolicy`, `Metrics/SessionEvents` | Play sessions (CR-0009-T1): `SessionPolicy.GapSeconds` (0 or more; the Api makes it from `Metrics:SessionGapSeconds` times the clock's scale) and `StartsSession(lastSeen, now)`, true when more than the gap passed (exactly the gap is the same session). `SessionEvents.StartOf(city, lastSeen, policy, now)` gives `session.start` at the settled clock or null; `SettleCity` and `CommandPipeline` read `LastSeenUnixSec` before `CitySettler.Begin` (which marks the city seen) and record it first, before the settlement's and the command's events. `SessionEvents.FirstLogin(city, now)` gives `player.created` and `session.start`, which `DevLogin` adds in the creating transaction |
| `Metrics/IPlayerEventRepository` | The port to the stored player events (CR-0009-T1): `Add(events)` stages rows that the open transaction's unit of work writes. No read member: game code never reads events (`02` rule 23); the report tool does (CR-0009-T2) |
| `Players/IPlayerRepository` | The port to the stored players: `FindByDevNameAsync(devName)` and `Add(player)` (staged), for the dev login. Implemented by `PlayerRepository` in Infrastructure |
| `Players/ICurrentPlayer` | The acting player of the request: `PlayerId`, taken only from the verified access token (never a body); it throws when the request has no verified token. Implemented by `HttpCurrentPlayer` in the Api |
| `Players/DevLogin`, `Players/DevLoginResult` | The dev login (Development only, `05`): `IsValidDisplayName(name)` (1 to 32 ASCII letters, digits, `_`, `-`, `.`; compared exactly); `ExecuteAsync(displayName)` returns the player of the name and whether this login created them. The first login creates, in one transaction (`IUnitOfWork`), the player, the starter city (`CityFactory.CreateStarterCity`, clock 0, settled at the server's second, the content's version; ids UUID v7; since M1-05 its order seed `OrderSeed.Of(cityId)` and its clock origin the server's second) through `INewCityRepository`, and one `STARTING_GRANT` ledger entry for the starting purse (coins only since CR-0008). A first login also stores the player's `player.created` and `session.start` (CR-0009-T1, `IPlayerEventRepository`); a later login stores no event. A first login that loses a race on the name (`DuplicateKeyException`) returns the winner's player, its own rows (events too) rolled back |
| `Cities/INewCityRepository` | `Add(city, startingGrant)` stages a new player's city with all its rows and its starting grant (stored at state version 1): the one city write without the row lock, because there is no row yet (ADR-0009). Implemented by `CityRepository` in Infrastructure. Only `DevLogin` uses it |
| `Persistence/DuplicateKeyException` | A unique constraint refused a write: another request committed the same key first. The loser's transaction is rolled back; the use case reads what the winner stored |
| `Persistence/IUnitOfWork`, `Persistence/IUnitOfWorkTransaction` | `SaveChangesAsync()` writes everything the repositories staged, together (a stale version or a lock timeout throws `ConcurrencyConflictException`, a unique violation `DuplicateKeyException`); `BeginTransactionAsync()` begins the request's one transaction with the configured lock timeout and returns it: `CommitAsync()` commits, disposing it uncommitted rolls back and leaves nothing staged for a later save. Implemented by `UnitOfWork` in Infrastructure |
| `Cities/SettleCity`, `Cities/SettleCityResult` | `ExecuteAsync(playerId)`: in the city's transaction (`ICityTransactionRunner`), floors the `TimeProvider`'s now (read under the lock) to whole Unix seconds, computes the `SettlementWindow` from the last settled second, advances the city (`CityAggregate.Advance`) by its elapsed seconds, records the new last settled second and the content version, and runs the closing zero-length advance (`04` §7). The advance gets the absence start of `PresencePolicy` and the request becomes the player's last-seen second (`04` §2). Only if anything changed (the last settled second, the last-seen second, the content version, the totals, or a building, compared field by field) it saves the city with the settlement's ledger rows (`CityTransaction.SaveAsync`, so `state_version` + 1); otherwise the transaction commits without a write. Before the save it checks that each item's last ledger balance is the city's total (stores, loads, the purse; CR-0008) (an engine bug would throw and commit nothing). The result carries the city, the `Settlement`, `Saved`, the `ServerTime` the settle read (as the clock gave it) and `StateVersion` (the loaded version + 1 when saved, the loaded one otherwise; the city itself keeps the version it was loaded with), which `GET /city` puts in the snapshot (M0-28); `Settlement.Window.IsClockBehind` (with `ClockBehindSeconds`) calls for the warning of `04` §1, which the Api's settlement log writes (event id 6001, M0-35) |
| `Cities/CitySettler` (internal), `Cities/LedgerWriter` (internal) | The settle's steps, shared by `SettleCity` and `CommandPipeline`, in a fixed order: `Begin(city, content, now, presence)` records the city, advances it by the window with `presence.AbsentFrom(city)` and records `now` as last seen; `RecordCommand(applied, costReason, refundReason, requestId)` takes an applied mutation's refunds and costs (once); `Close()` runs the closing zero-length advance and gives the `Settlement`; then `Changed` and `LedgerEntries()`, which first checks the totals add up (with the command's lines and the deliveries; `StateFingerprint` sees a change of a store, a need, a trip, a courier or the purse) and then writes the rows in the order things happened: without a command one row per item and direction, with one the advance's rows, the command's (`ref_type` `command`, `ref_id` the request id; refunds before costs), then the closing advance's (`06`, decision 042). `LedgerWriter` keeps the running balances (city totals, `CityQueries.Totals`) and leaves out a change of 0; `AddSettlement(SettlementTotals, …)` writes per item in ordinal order produced, refunded, consumed, delivered |
| `Cities/SettlementTotals` | The item totals of one settlement the ledger needs (`Produced`, `Refunded`, `Consumed`, `Delivered`; CR-0008-T1 part E) |
| `Commands/StartTrip/StartTripCommand` | `start-trip` (CR-0008-T1 part E): `RequestId`, `SourceId`, `TargetId`, `ItemId`, `Amount` (the API's text); `Apply` is `TripRules.StartTrip` with the parsed `Amount`; no ledger reasons (the goods stay in the city; a delivery is `SETTLEMENT_DELIVERED` in a later settle); `ValidateShape` refuses ids below 1, the same building twice, an item id that can't be a content id and an amount in none of the three forms (OD-13), so none of them locks the city. Its payload hash is pinned in a test |
| `Cities/PresencePolicy` | When the player counts as away (`04` §2; CR-0008-T1 part H): `GraceSeconds` (0 or more; the Api makes it from `Simulation:PresenceGraceSeconds` times the clock's scale) and `AbsentFrom(city)`, the city-clock second `clock + max(0, lastSeen + grace − lastSettled)` that the settle passes to the advance. `CityAggregate.LastSeenUnixSec` (null in the constructor means the last settled second) and `MarkSeen` (never back) keep the last request |
| `Commands/CancelDelivery/CancelDeliveryCommand` | `cancel-delivery` (CR-0008-T3, amendment 1): `RequestId`, `StationId`, `Slot`, `LineId` (null: every line and the route); `Apply` is `CourierRules.CancelDelivery`; no ledger reasons; `ValidateShape` refuses a station, slot or line id below 1 |
| `Commands/SetPaused/SetPausedCommand` | `set-paused` (CR-0008-T3, amendment 2): `RequestId`, `BuildingId`, `Paused`; `Apply` is `CityRules.SetPaused`; no ledger reasons; `ValidateShape` refuses a building id below 1 |
| `Commands/ReenergizeCouriers/ReenergizeCouriersCommand` | `reenergize-couriers` (part H): `RequestId` only, so any shape is fine; `Apply` is `CourierRules.ReenergizeCouriers`; no ledger reasons |
| `Commands/SetRoute/SetRouteCommand`, `CommandRouteStop`, `CommandRouteAction` | `set-route` (CR-0008-T1 part G): `RequestId`, `StationId`, `Slot`, `Stops` (each a `BuildingId` and `Actions` of `Kind`, `ItemId`, `Amount` as the API's text); `Apply` is `CourierRules.SetRoute` with the engine's stops; no ledger reasons; `ValidateShape` refuses a station or slot below 1, a missing list or more than `MaxStops` (16), a missing stop, a building below 1, 0 or more than `MaxStopActions` (8) actions, a missing action, a kind other than `take`/`put`, an item id that can't be a content id and an amount of none of the three forms, naming the stop (decisions 53, 54); the content's own limits are the rule's `INVALID_ROUTE` |
| `Commands/ICityCommand` | A command: `RequestId`, `CommandType` (stored in the receipt), `CostReason`, `RefundReason`, `ValidateShape()` (null or the `INVALID_ARGUMENT` detail), `Apply(state, content)`, the mutation through `CityRules`, and `EventDetail(state, content)` (CR-0009-T1), the content id of its player event or null. It never sees the transaction or a repository. Implement it as an immutable record whose properties are its data |
| `Commands/CommandPayload` | `Canonical(command)`: the command type, `\n`, and the command's data as JSON with its properties in ordinal name order (the members of `ICityCommand` other than `RequestId` left out); `Hash(command)`: SHA-256 of its UTF-8 bytes (decision 042; a test pins the value) |
| `Commands/CommandPipeline` | `ExecuteAsync(playerId, command, writeResponse)`: the shape check (an empty request id too) before the database; the city's transaction; the receipt lookup under the lock (same hash → `Replayed` with the stored text, another → `IdempotencyConflict`, both before the settle and writing nothing); the settle (`CitySettler`); `command.EventDetail` on the settled city; `command.Apply`; the command's player event (`command.<type>`, outcome `accepted` or the error code, recorded on the transaction); on a rejection the closing advance, a save of the settlement only if it changed, no receipt (`Rejected` with the `MutationErrorCode`); otherwise the closing advance, the response from `writeResponse` (inside the transaction) and one save of the city, its ledger and the receipt (`Succeeded`). A `DuplicateKeyException` on the save reads the stored receipt after the rollback and answers from it (none: rethrown). Scoped; registered by the Api |
| `Commands/CommandResult`, `Commands/CommandOutcome`, `Commands/CommandSuccess` | The pipeline's answer: `Outcome` (`Succeeded`, `Replayed`, `Rejected`, `InvalidArgument`, `IdempotencyConflict`) with `ResponseJson`, `ErrorCode` or `Detail`, and the `Settlement` of a success or a rejection (null for the outcomes decided before the settle), which the Api logs (M0-35). `CommandSuccess` is what the response writer gets: request id, the saved city, the settlement, the new state version, the server time |
| `Commands/ICommandReceiptRepository` | The port that reads a receipt: `FindAsync(playerId, requestId)` (the key includes the player). Implemented by `CommandReceiptRepository` in Infrastructure; receipts are written with the city (`CityTransaction.SaveAsync`) |
| `Commands/PlaceBuilding/PlaceBuildingCommand` | `place-building` (M0-29): `RequestId`, `BuildingTypeId`, `X`, `Y`; `Apply` is `CityRules.PlaceBuilding`; pays `COST_PLACE` (coins only since CR-0008; goods are delivered to the site), never refunds; `ValidateShape` refuses a type id that can't be a content id (`ContentIds`: blank, over 64 characters, other characters; M0-30), and a negative coordinate (OD-13, M0-31), so neither ever locks the city (coordinates past the grid are the rule's `OUT_OF_BOUNDS`). Its payload hash is pinned in a test |
| `Commands/UpgradeBuilding/UpgradeBuildingCommand` | `upgrade-building` (M0-31): `RequestId`, `BuildingId`; `Apply` is `CityRules.UpgradeBuilding`; pays `COST_UPGRADE` (coins only) and, when the upgrade starts at once, gives a running cycle's inputs back as `REFUND_UPGRADE` (when it starts at its last delivery, in a settle, as `SETTLEMENT_REFUNDED`); `ValidateShape` refuses an id below 1, which no city has (OD-13), so it never locks the city; an id of 1 or more the acting player's city doesn't have (ids count from 1 in each city) is the rule's `BUILDING_NOT_FOUND`. Its payload hash is pinned in a test |
| `Commands/ClaimGoalReward/ClaimGoalRewardCommand` | `claim-goal-reward` (M1-04): `RequestId`, `GoalId`; `Apply` is `GoalRules.ClaimGoalReward`; no cost reason, `REWARD_GOAL` as the refund reason (the rule names the reward's coins as refunded currency, so the ledger writes a positive row); `ValidateShape` refuses an id that can't be a content id (OD-13); its event detail is the goal (`CommandEvents.Goal`); its payload hash is pinned in a test |
| `Commands/MerchantOrders/FulfilOrderCommand` | `fulfil-order` (M1-05): `RequestId`, `BuildingId`, `Slot` (`int?`, null = the caravan), `OrderNumber`; `Apply` is `MerchantRules.FulfilOrder`, or `FulfilCaravan` for a null slot; `ORDER_GOODS` as the cost reason (the goods), `ORDER_PAYMENT` as the refund reason (the rule names the price as refunded currency, so the ledger writes a positive row); `ValidateShape` refuses a building id below 1, a negative slot and an order number below 1 (OD-13); its event detail is the named card's merchant (`CommandEvents.Merchant`, null when there is none); its payload hash is pinned in a test |
| `Commands/MerchantOrders/DismissOrderCommand` | `dismiss-order` (M1-05): `RequestId`, `Slot`, `OrderNumber`; `Apply` is `MerchantRules.DismissOrder`; no ledger reasons (nothing moves); `ValidateShape` refuses a negative slot and an order number below 1 (OD-13); event detail as `FulfilOrderCommand`'s; its payload hash is pinned in a test |
| `Cities/OrderSeed` | `Of(cityId)`: a city's order seed (M1-05, `04` §21), the last 16 hex digits of the id read as a signed 64-bit number, the same number the migration `AddMerchantOrders` computes in SQL for stored cities |
| `Commands/StartResearch/StartResearchCommand` | `start-research` (M0-33): `RequestId`, `ResearchId`; `Apply` is `CityRules.StartResearch`; `COST_RESEARCH` for the coins paid up front (its goods are delivered to the science building), no refund reason; `ValidateShape` refuses an id that can't be a content id (`ContentIds`, OD-13), so it never locks the city; an id of the right form the content doesn't have is the rule's `UNKNOWN_RESEARCH`. The research completes in a later settle, which applies its effects. Its payload hash is pinned in a test |
| `Commands/AssignWorkers/AssignWorkersCommand` | `assign-workers` (M0-32): `RequestId`, `BuildingId`, `Workers` (absolute, 0 pauses); `Apply` is `CityRules.AssignWorkers`; no ledger reasons (workers are no resource); `ValidateShape` refuses an id below 1 and a negative count (OD-13), so neither ever locks the city; a count above the level's max is the rule's `WORKER_LIMIT`, more than the free workers `INSUFFICIENT_WORKERS`. Its payload hash is pinned in a test |
| `Commands/Roads/PlaceRoadsCommand`, `UpgradeRoadsCommand`, `RemoveRoadsCommand` | `place-roads`, `upgrade-roads`, `remove-roads` (CR-0008-T1 part D): `RequestId`, `Tiles` (a list of `CommandTile`); `Apply` is `RoadRules.PlaceRoads`, `UpgradeRoads`, `RemoveRoads` with the tiles in the player's order; placing and upgrading pay `COST_ROAD`, removing pays and refunds nothing (no ledger reasons). Their payload hashes are pinned in a test; the tiles' order is part of the payload |
| `Commands/Roads/CommandTile`, `RoadTileList` | A tile a road command names (`X`, `Y`; a record with properties, so the payload hash holds both numbers, which a value tuple's fields would not) and the shape check the three share: 1 to `MaxTiles` (64) tiles, no null, coordinates ≥ 0, each tile once (OD-13), so such a list never locks the city; tiles past the grid are the rule's (`OUT_OF_BOUNDS`, `ROAD_NOT_FOUND`) |
| `Cities/Settlement` | One settlement: the window's advance and the closing zero-length advance as one. Its `Id` (a UUID v7 per settlement), `Window`, `ClockBehindSeconds` (how far the server second was behind the last settled second; 0 unless `Window.IsClockBehind`), `ElapsedSeconds`, the totals of both advances (`Produced`, `Consumed`, `Delivered`, `Moved`, `Refunded`, `CompletedBuildings`, `CompletedResearch`, `EraChanged`), `CourierSeconds` (the larger of the two advances') and `TiredCouriers` (both, by station, slot and second), and `IsEmpty` (a tired courier makes it non-empty). `LedgerEntries(quantitiesBefore)` gives its ledger rows: per item in ordinal order `SETTLEMENT_PRODUCED`, `SETTLEMENT_REFUNDED`, `SETTLEMENT_CONSUMED` and `SETTLEMENT_DELIVERED` (the last two negative), each balance running on from the city total before; `ref_type` `settlement` (`LedgerRefType`), `ref_id` the id (`06`) |
| `Audit/LedgerAuditor`, `Audit/ILedgerAuditSource` | The ledger audit (M0-64): `AuditAllAsync()` and `AuditCityAsync(cityId)` read each stored city with its ledger rows through the read-only port (no lock for update, no settle, no write) and give a `LedgerAuditReport` (`CitiesAudited`, `Mismatches`, `IsClean`). `Audit(AuditedCity, content)` is the pure check: the first row is `STARTING_GRANT`, each row's `balance_after` is the sum of the item's deltas up to it (from 0), and each item's delta sum is its city total (`CityQueries.Totals`; an item the content lacks counts against 0). A `LedgerMismatch` names the city, the `LedgerMismatchKind` (`MissingStartingGrant`, `BalanceChainBroken`, `TotalMismatch`), the item, the row and both numbers. `AuditedLedgerRow` is a row as stored, unchecked (reason null for one the server never writes, such as `DEV_ADJUST`). Registered by the Api with no endpoint; the source is `LedgerAuditSource` in Infrastructure. One city at a time; cross-player with the market (M2, `26`) |


### Town management (M1-06)
`Commands/TownManagement/` holds six commands, each applying one engine rule: `RenameCityCommand` (`rename-city`, `CityRules.NameTown`;
`ValidateShape` refuses a missing name and one over 40 characters, `ValidateOnContent` the content's `TownNameRules` with the rule as a
sentence, both before the lock; no event detail: the name is player text), `MoveBuildingCommand`, `DemolishBuildingCommand`
(`DEMOLISH_GOODS_LOST` for what it spends, `REFUND_DEMOLISH` for what it gives back), `PlaceDecorationCommand`,
`PutAwayDecorationCommand` and `CancelResearchCommand` (`REFUND_RESEARCH`). `TownManagementChecks.OffMap` is their shared "tile past the
map" check. `CommandEvents.Decoration` names a decoration the content has. Tests: `TownManagementCommandTests` (shapes, pinned payloads,
ledger reasons, one pipeline run each).

### The Chronicle (M1-04)
`Settlement.CompletedGoals` joins the two advances' completed goals (ordinal order) and counts in `IsEmpty`. A city stored before M1-04
opens chapter 1 at its next settle, which therefore saves it (`CitySettler.Changed`: the state fingerprint moved). No `goal.completed`
player event yet: the claim's `command.claim-goal-reward` event carries the goal (decision 22).

### The map (M1-03)
`ICityCommand.ValidateOnContent(content)` (default null) is the check against the content, run by `CommandPipeline` after the shape check
and before the city is read or locked (OD-13, decision 054): `PlaceBuildingCommand` refuses a tile past the map and a type where it can
never stand (water, forest, rock, its site unmet); `PlaceRoadsCommand` a tile past the map and forest or rock. Both are
`INVALID_ARGUMENT`; closed land and a locked bridge depend on the city and stay the engine's codes.

### Founding workforce (CR-0042-T16)

`TransferWorkersCommand` validates job and crew rows before the lock. The pipeline checks the planning version after receipt lookup and before settlement. The engine applies both arrays together and the pipeline records any returned upgrade inputs as `REFUND_UPGRADE`. The founding research and Hall commands reuse the engine checks and the shared receipt and ledger path.

## Rules and invariants
- May reference only `CityBuilder.Domain`, `CityBuilder.Simulation` and the BCL, never ASP.NET Core or EF Core
  (`03` dependency table). `CityBuilder.Application.Tests` checks the assembly's references.
- Use cases get content only through `IContentProvider`, never by reading a file; the content never changes while the server runs.
- A use case changes a city only through `ICityTransactionRunner`, which locks only the acting player's city, once per request (`06`,
  lock ordering). `ApplicationDependencyTests` checks that no Application type but the runner and its `CityTransaction` holds an
  `ICityRepository`, that only `DevLogin` holds `INewCityRepository` (the insert of a new city, the one write without the lock), and that
  only `SettleCity` and `CommandPipeline` hold `ICityTransactionRunner`.
- A command changes a city only through `CommandPipeline` (ADR-0004): it implements `ICityCommand` and gets the state and the content,
  nothing that writes. A successful command always saves, its receipt included; a rejection never stores a receipt.
- The acting player comes only from `ICurrentPlayer`, never from a request body (`07`).
- Time comes only from an injected `TimeProvider`, never `DateTime.UtcNow` (`.claude/rules/server.md`). Now is floored to whole seconds
  (`ToUnixTimeSeconds`), and every settle starts where the last one ended, so the dropped fractions are counted by a later settle, never lost
  and never counted twice.
- Every type and member, private ones included, has an XML doc comment (`core-instructions/14-coding-standards.md` → Documentation
  in code): a missing one on a public member fails the build (CS1591), and `CityBuilder.Repository.Tests` checks the rest.
- Warnings are errors (`server/Directory.Build.props`, `src/` projects).

## How to extend
- New command: recipe "New command" in `core-instructions/19-change-recipes.md` (`Commands/<Name>/`): a record implementing `ICityCommand`
  whose `Apply` calls the engine rule; the endpoint passes it to `CommandPipeline` with the snapshot writer. No handler of its own.
  Worked example: `docs/how-to/add-command.md` (PlaceBuilding).
- A new port is an interface here, in a folder named after its feature (like `Content/`), implemented in `CityBuilder.Infrastructure`
  (`14`: interfaces only at layer boundaries).

## Tests
`server/tests/CityBuilder.Application.Tests` (xUnit v3, milliseconds; use cases with fakes). It checks the dependency rule, on the
assembly of `IContentProvider`, that only the runner holds `ICityRepository`, that only `DevLogin` holds `INewCityRepository`, and that
only `SettleCity` and `CommandPipeline` hold the runner. `Commands/` covers the pipeline on the fakes: `CommandPayloadTests` (the canonical
text, the hash pinned to a value computed with `shasum`, declaration order, another value or type), `CommandPipelineTests` (the order of the
steps, the receipt, what the response writer gets, the cost after the settlement's rows), `CommandPipelineIdempotencyTests` (replay, conflicts,
another player's request id, the receipt race won by the same or another payload, a duplicate key without a receipt) and
`CommandPipelineRuleTests` (shape, empty request id, a rejection commits only the settlement, a retried rejection runs again, settle before
mutation, a refund the closing advance consumes), `CommandPipelineEventTests` (CR-0009-T1: one event per applied or refused command, also
with nothing to settle; none for a replay, a conflict, a shape refusal, the receipt race or a failed write) and `CommandEventDetailTests`
(every command's `EventDetail`, and `EveryCityCommand_HasAnEventDetailCase`); `Metrics/CommandEventsTests` spells the outcomes; `Metrics/SettlementEventsTests` (completions after 30 days, an upgrade's new level, nothing completed) and `Cities/SettleCityEventTests` (one event per completion, none again at the same instant); `CommandPipelineEventTests` also pins the settlement's events before the command's, in both branches, and `session.start` first after more than the 1 800 s gap (none at exactly the gap, none for a replay); `Metrics/SessionPolicyTests` (the boundary, a gap of 0, a negative gap) and `Cities/SettleCitySessionTests` (a session start saved with the city, none within the gap, the gap counted from the last request, the session start before the completions). `PipelineFixture` runs the pipeline over the fakes with two test commands
(`PlaceTestCommand`, `UpgradeTestCommand`) and a response writer that records `respond`. `PlaceBuildingCommandTests`, `UpgradeBuildingCommandTests`, `AssignWorkersCommandTests`, `StartResearchCommandTests`, `RoadCommandsTests` (CR-0008-T1 part D: all three road commands, their shared
shape check and its messages, a reordered list being another hash), `StartTripCommandTests` (part E: every shape rule, the amount's
three forms, no ledger reasons), `SetRouteCommandTests` (part G: every shape rule, nested objects in the pinned payload, a pipeline run
whose closing advance sends the courier off) and `ReenergizeCouriersCommandTests` (part H: the pinned payload, a resting courier sent off
with its load) cover
the real commands: the shape check, the pinned payload and hash, the ledger reasons, `Apply` equal to the rule, one run through the pipeline
(the upgrade of a producing sawmill: its refund and its coins' cost rows; 0 workers on a producing sawmill: frozen, no command ledger row; a research started: its `COST_RESEARCH` row; two roads placed: one `COST_ROAD` row; a road removed: no command ledger row). On PostgreSQL (M0-27), `CityBuilder.IntegrationTests`
→ `Commands/` runs the server's registered pipeline with test commands of its own (`DatabaseCommands`): `CommandIdempotencyDatabaseTests` (a
retry writes nothing, also on a restarted host; conflicts; another player's request id), `CommandConcurrencyDatabaseTests` (ten identical
requests queued behind the lock apply once; the receipt race through the unique key, with the same or another payload) and
`CommandRejectionDatabaseTests` (a rejection commits only the settlement; the same request runs again) and `CommandEventDatabaseTests`
(CR-0009-T1, over HTTP: one `player_events` row for an accepted and for a refused command, the version kept when nothing was settled, none
for a replay; a `GET /city` an hour later stores `session.start`, then the `research.completed` row of the research it completes). `Cities/CityTransactionRunnerTests` checks the
transaction's lifecycle on the fakes: begin, lock and load, work, write, commit in that order; a commit without writes when nothing was
saved; a rollback after an exception, a conflict or a failed load; one save per transaction, none after the work; a second or nested run
throwing before it locks anything; player events (CR-0009-T1) written with the save, by the runner once before the commit when the city
isn't saved or after the save, none when the work throws, and `Record` throwing after the work, for another player or for null. `SettleCity` in `Cities/SettleCityTests` with `FakeTimeProvider` (`Microsoft.Extensions.TimeProvider.Testing`):
0 s, 1 s, 8 h, 8 h + 1 s and until the woodcutter's store is full, 30 days (timers finish, production runs until the store is full, no cap
since CR-0008-T1 part H), a timer
completing at its second, the clock behind and catching up, null dependencies, 100 calls 300 ms apart (= one call at 29.7 s), the completion clock of
a research completed in the window, and the save (written once, inside the transaction). `Cities/SettleCityLedgerTests`: the rows of logs made and
used in one window (produced before consumed, balances), their reference to the settlement, and 30 days of a sawmill city ledgered total
by total. `Cities/SettleCityPresenceTests` (part H): stamina spent from 300 s after the last request (against the engine's advance with that
`absentFrom`), none within the grace, the second request counting from the first, no save at the same second again, `AbsentFrom` for three
last-seen seconds, and `MarkSeen` never going back.
`Cities/SettleCitySaveTests`: no save with no time elapsed or at the same instant again; a save for a new content version and for a stored city that
isn't canonical; the result's next `StateVersion` and the unfloored `ServerTime` (saved), the loaded version (not saved). The expected numbers are worked out from the recipes in each test's comment. `Cities/SettleCityTripTests` (CR-0008-T1 part E): a delivery
that starts a waiting upgrade writes `SETTLEMENT_REFUNDED`, then `SETTLEMENT_DELIVERED`; a trip whose whole load goes back saves the city
with no ledger rows (no total changed). `Cities/CityAggregateTests` checks the aggregate's
constructor rules, `Advance` and `MarkSettled`. `Audit/LedgerAuditorTests` (M0-64): a reconciling ledger, no rows, a first row
that isn't the grant, a broken `balance_after`, a missing row, an item the content lacks, and both async entry points over an in-memory source;
the random game over HTTP and a planted row on PostgreSQL are `CityBuilder.IntegrationTests` → `Audit/LedgerAuditDatabaseTests`. `SettleFixture` is a small content in code (a woodcutter store of 1 000 logs; a courier station of 2 couriers with 14 400 s; the presence policy of 300 s; a study as the science building and three builder
slots, decision 41) with cities built through `CityRules` (a woodcutter city) or stored as they are (a sawmill city with logs in its own
store, whose logs are made and used in one window); `InMemoryCityRepository` is the fake repository, unit of work and receipt store in one: it records what happened in order and, like the real
one, loads only inside a transaction; a receipt is visible once written, a second one with its key fails as `DuplicateKeyException`, and
`BeforeNextWrite` lets another request commit between a lookup and a write; `SettleFixture.RunnerPerRequest` gives each call a new runner, as each request gets one. `FakeTimeProvider` can't go
back in time, so a clock behind is a last settled second ahead of now. The content port's implementation and its registration are tested in
`CityBuilder.IntegrationTests` (`Content/`). Run: `dotnet test server/CityBuilder.slnx --filter "Category!=Integration"`.

## Known limitations
- No log lines here: Application has no logging package (`14`). Its results carry what the Api logs (the settlement, `ClockBehindSeconds`).
- The four commands of M0 (PlaceBuilding, UpgradeBuilding, AssignWorkers, StartResearch), the three road commands, `start-trip` and
  `set-route`, `reenergize-couriers`, `cancel-delivery` and `set-paused` of CR-0008 (the last two are tested over HTTP only, in the Api's contract and database tests). The pipeline's own tests keep their test commands.
- `DevLogin` has no tests with fakes: what it does is all persistence (one transaction, a unique index, a race), so it is tested on
  PostgreSQL (`CityBuilder.IntegrationTests`, `Auth/DevLoginDatabaseTests`, also its CR-0009 events: two at the first login, none at a
  later one, two in total for two first logins at once, none from a lost race).

- `Players/` (M1-12): `SecretHasher`, `GuestAuth`, `RefreshSession`, `IRefreshTokenRepository`, `RecoveryCodeGenerator`, `IssueRecoveryCode`, `RecoverAccount`, `DeleteAccount`, `PurgeDeletedAccounts`, and read-only `IPlayerDataExportRepository` / `PlayerDataExport`.
- `Operations/` (M1-13): `IClientErrorReportRepository`, `RecordClientError`, and `ClientErrorInput` (validates length bounds and rejects control chars, Bearer tokens, JWTs, and emails before persisting).

## CR-0024 playtest changes

The restart command uses the shared lock and receipt path, forgets previous research timestamps and reconciles the starter stock with the existing ledger.

The `set-stockpile` command delegates the sale mode change to the shared engine. It records no direct coin or goods movement and uses the existing receipt and settlement pipeline.

The trip command always uses the resident path in the shared engine. It still hashes the original request shape for existing receipts.

## Tile discovery (CR-0035)

SetSurveyCommand validates the office id and tile list, and uses the ordinary settlement, city lock and idempotent receipt.

## Local stock for upgrades (CR-0039)

`SupplyUpgradeFromLocalStockCommand` uses the normal city command pipeline and upgrade ledger reasons.

Settlement writes pantry consumption separately from recipe inputs and project deliveries. The stock reconciliation includes the pantry debit.

Last updated: CR-0042-T16
