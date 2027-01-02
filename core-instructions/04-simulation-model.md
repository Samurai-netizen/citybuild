# Simulation Model — the production engine

The core mechanic is **waiting while your workers run production chains and carry the goods**. This file is the spec
for the engine that computes what happened during that waiting. It lives in `shared/Simulation/`,
runs authoritatively on the server, and runs on the client for display only.

> **CR-0008 (logistics) is specified here and built in CR-0008-T1, part by part.** Built so far: the walking rules and road levels in
> content (§14 rules 11, 12), roads in the city state, the path rule (§17) and the road mutations (§8) (part C); stores, the purse and
> projects (§16), the delivery rule (§6), amounts and presets (§19 without routes), trips (§18) with `StartTrip` (§8), the report's
> `delivered`, `moved` and `refunded` (§11), and the start rule per store (part E); couriers and routes (§19: `SetRoute`, staffing a
> station, an upgrade stopping its couriers, arrivals and departures in the order of §6, a stop's takes and puts) (part F); presence,
> stamina and `ReenergizeCouriers` (§2, §8, §11), with the offline production cap and its dormant tail removed (part H). Part I (review,
> performance) updates this line. Sections 16 to 19 are new; sections 1 to 15 keep their numbers (other files refer to them).

## 1. Time
- Simulation time is **integer seconds** (`long`) on a per-city **city clock**.
- The server converts `now` (`TimeProvider`, UTC, floored to whole seconds) into
  `elapsed = nowSec − city.LastSettledUnixSec`. `elapsed < 0` → 0, keep `LastSettledUnixSec`, log a warning
  (`SettlementWindow.Compute`; the engine computes, the server logs). Each settle starts where the last one ended, so floored fractions are never lost.
- Every settlement advances the clock by the **full** elapsed time.
- Client time is never an input. The **absence start** (§2) is an input of the advance that the server derives; the client passes none.
- Development servers may run a scaled `TimeProvider` (`Simulation:DevTimeScale`, e.g. 60 = one hour per minute, 1 to 1000).
  The engine doesn't know about it; startup refuses any scale ≠ 1 outside Development. It counts from a fixed origin
  (`now = origin + (real now − origin) × scale`), so it continues across restarts; changing the scale moves it, so the dev database is
  reset after a change (`docs/getting-started.md` → Configuration).

The standalone Telegram tool can advance an isolated development city (CR-0036). It settles the real window without recording a visit, then advances the simulation from the resulting city clock with absence starting immediately. The extra interval advances the city clock only. The next ordinary request still computes elapsed time from the real settlement timestamp.

## 2. Presence and courier stamina (the offline production cap is removed)
The fixed offline production cap and its dormant tail are gone (CR-0008). Production stops on its own: a producer stops when its store is
full or its inputs run out (§6), and goods move only with walkers (§18, §19). What bounds a long absence is the couriers' **stamina**.
- **Presence is the server's:** every authenticated city request (`GET /city`, every command that settles; not a replay) records its
  server second as the city's last-seen time. The player counts as **absent** from `lastSeen + grace` until their next request; the grace
  is `Simulation:PresenceGraceSeconds` (300) × `DevTimeScale`. The settle passes that second, on the city clock, to the advance as
  `absentFrom` (null: present for the whole window); the client sends no time and no "I'm here" flag (`07`).
- **Stamina** (seconds) is spent only by walks, and only for the part of a walk at or after `absentFrom`: a walk from `d` to `a` spends
  `max(0, a − max(d, absentFrom))`, counted when it arrives. While the game is open, couriers never tire.
- A courier whose stamina reaches 0 at an arrival does that stop's actions, then walks home and **rests** with its load (§19). Only
  `ReenergizeCouriers` (§8) refills stamina.
- Constructions, upgrades and research can work throughout the window at their current rates (§7). A project starts when its goods
  and any required workers are ready (§16).
- Courier stamina bounds delivery work during an absence (§12).

## 3. Workers and labor
- With `founding`, the catalog's founders are present from city creation, including before the camp is placed. Completed houses add
  workers for their current level. A house under construction or queued adds none. When a house upgrades, it adds any new workers at completion.
  `free = provided − Σ assigned − workers on trips` (§18). Couriers are assigned workers: a delivery by courier uses no free worker.
- Every producer and courier station level has `MaxWorkers`. `0 ≤ assigned ≤ MaxWorkers`. Placing a building never needs workers. The
  workers of a courier station are its couriers, one per worker (§19); they do no labor.
- A recipe costs **labor** in worker-seconds per cycle. Effective labor =
  `ceil(Labor × (1000 − Σ reductions‰) / 1000)`, summing the `LaborReduction`s of the building's type in completed research.
- With `w` workers, a cycle takes `ceil(remainingLabor / w)` seconds. More workers → faster. `w = 0` → frozen.
- **Changing workers keeps progress:** at full speed with whole worker-seconds remaining, at time `t`, `done = (t − SegmentStartedAt) × wOld`,
  `LaborRemaining = max(0, LaborRemaining − done)`, `SegmentStartedAt = t`,
  `PhaseEndsAt = t + ceil(LaborRemaining / wNew)`, or `null` (frozen) if `wNew = 0`. This runs on every assignment to a producing
  building: the same count again starts a new segment but never moves the end.
- **Supply speed (CR-0042-T9):** where `upkeep` is enabled, a working producer earns `w × speedPermille` thousandths of a
  worker-second per second. Its remaining work includes any fraction of a worker-second. Staffing and speed changes credit the
  previous segment before setting the next rate. Zero speed holds the active batch and its reservations and prevents new batches.
  The input and output quantities of each batch stay the same.
- **Atomic transfers (CR-0042-T6):** `CityRules.TransferWorkers` takes distinct building ids and their final worker counts at the
  settled clock. `AssignWorkers` uses the same checks for one building. The net increase must fit the shared free count, regardless
  of the order of the entries. A resident on a manual trip remains occupied. Courier load returns share each origin store's room
  across every removed slot in the transfer. With `founding`, a Survey Office accepts zero workers or at least its configured minimum.
  A refusal changes no assignments, work or stock. A successful transfer keeps the earned work of producers, scribes and surveyors.
- With `constructionCrews`, construction assignments count in the same pool as building jobs and manual trips. The engine can
  transfer both kinds of assignment in one mutation. Each target may appear once per kind.
  The per-site cap is the catalog base plus completed `ConstructionCrewLimitBonus` effects.
- **Staffing after construction:** with `founding`, a completed building starts with zero workers. In legacy catalogs
  a newly completed building with worker slots takes `min(free, MaxWorkers)`. Assigning 0 workers freezes a cycle; **pausing** (`SetPaused`, §8, CR-0008 D23) lets a
  producer finish its cycle and start no new one, with its workers still assigned.
- Houses and warehouses have no recipe and take no workers. The Scriptorium has no recipe and its assigned workers can continue research during an upgrade.

## 4. Building phases
| Phase | Meaning | Timer fields |
|---|---|---|
| `Constructing` | Placed and unusable. Legacy catalogs use a builder slot. Crew-based construction waits for both goods and residents (§16) | `PhaseStartedAt`, `PhaseEndsAt` (end null while waiting), and crew state when enabled |
| `Upgrading` | No production; legacy catalogs use a builder slot; level rises at completion | `PhaseStartedAt`, `PhaseEndsAt`, `TargetLevel`, and crew state when enabled |
| `Idle` | Ready, not producing | — |
| `Producing` | Inputs consumed, outputs reserved | `CycleLabor`, `LaborRemaining`, `LaborRemainingFraction`, `CycleSpeedPermille`, `SegmentStartedAt`, `PhaseEndsAt` (null if frozen) |
| `Queued` | Placed and paid, waiting in the **builder queue** (CR-0013, §8): takes its tile and counts toward `maxPerCity`; no builder slot, no workers, no store, accepts no deliveries | — (`QueuedOrder` ≥ 1) |

Unused phase fields are 0, with `PhaseEndsAt` null and `CycleSpeedPermille` at full speed. `Producing` keeps the cycle's start in
`PhaseStartedAt`, so equal situations are equal field by field. An `Idle` or `Producing` building with an **upgrade waiting for goods or crew** (§16) keeps working. It may
instead have a **queued upgrade** (CR-0013): `QueuedOrder` ≥ 1, no needs yet; it keeps working too.
For a new crew construction, `PhaseStartedAt` records when the site was ordered. For an upgrade, it records when the crew first starts
work. The crew segment starts only when goods and workers
are available. A crew member assigned while goods are missing already counts as occupied. Each second accrues the configured exact
work rate for that crew size. Reassignment credits the elapsed segment at the old rate, then uses
`now + ceil(remainingWork / newRate)` with a positive crew and all goods. With zero workers the end is null and work is preserved.
An upgrade keeps the old building's work running while it waits for either input. Once upgrading, removing the crew leaves the
building in that phase without a timer. The current level's jobs stay assigned, houses still provide their current residents,
and Scriptorium research continues. Completion releases the crew, as does demolition of an unfinished new site. Crew projects
take no builder slot or place in the legacy queue.

**Paused** is a flag beside the phase (CR-0008 D23), only on a producer or a courier station: a paused producer starts no cycle (§6), a
paused station's couriers go home and stay there (§19). It changes nothing else: the store stays open to walkers (D25), timers run, and
it stays through an upgrade.
**Stall reason** (derived, never stored), shown to players. Constructing and upgrading buildings, cycles running with workers, idle
producers that can start and unpaused courier stations with couriers have none. For every other building the first match wins:
`NoRecipe` (houses, warehouses, the science building) · `NoWorkers` (a frozen cycle) · `Paused` (an idle paused producer, a paused
courier station; D23) · `NoWorkers` (idle producer, courier station without couriers) ·
`Stockpiling:item` · `MissingInput:item` · `StorageFull:item`, all about the building's **own store** (§16). The item is the first in recipe order (ordinal ids).

A finished Trading Post starts in **Sell immediately** mode. In **Stockpile** mode (CR-0028), an ordinary sale starts only when
the actual stock of every recipe input reaches its effective storage limit (planks in Era I). Each run checks this again after the
previous run. A running sale keeps its worker and timer rules. Merchant order and caravan fulfilment use their own stock checks.

## 5. Research
- One research slot in M0. Research happens at the **science building** (§16): `StartResearch` needs a completed one, pays the node's
  coins, fills the slot, and waits for the node's goods to be delivered there. Once the goods are in, the Scriptorium requires
  `DurationSeconds × rules.researchBaselineWorkers` worker-seconds. Each assigned worker contributes one unit per city-clock second.
  At zero workers the slot keeps its progress and has no completion time. A staffing change credits the previous segment's work and
  projects completion after `CeilDiv(remaining work, assigned workers)` seconds at the new rate. Upgrading keeps the assignments
  and their rate. Older content with no science staffing cap uses the fixed research timer.
- With `rules.allowPreparedResearch`, a second node can be funded while the active slot is occupied. Every prerequisite must be
  complete or be the active node, and the new node must belong to the city's era. A delivery to the science building fills the
  building project, then active research, then prepared research. Both projects record their outstanding goods separately.
  Only the active project can earn work. At completion the prepared project takes the open slot at the same city-clock second
  and uses the existing staffing. It waits there if it still needs goods or workers. Preparation requires staffed research.
- Cancelling either project refunds the configured coin share, rounded down per node. Delivered goods stay consumed.
  Cancelling the active project promotes an independent prepared project at the current second. If the prepared project
  needs the active one, cancellation requires both project IDs and refunds both. Either funded project protects the science
  building from demolition.
- On completion, the node is added to `CompletedResearch` and its effects apply at that moment:
  `UnlockBuilding(type)`, `LaborReduction(type, ‰)`, `StorageCapBonus(item, +n)` (raises the limit of the item in every store that holds
  it, §16), `UnlockAmountMode(mode)` (§19), `WalkSpeedBonus(‰)` (§17) (M0 set); since M1-02 `MaxLevelBonus(type, +n)` (a type's max level
  is its `baseMaxLevel` plus the bonuses, §8), `BuilderSlots(+n)` (builder slots = `builderSlots` + the bonuses, §8) and `GrantCharter`
  (the city is **chartered**, `25`). These effects are derived from `CompletedResearch`. A node may have several effects. More types in `25`.
- For a founding catalog, completing a node with `GrantCharter` also records the first completion second as `CityState.CharteredAt`.
  It stays fixed even when the advance continues. The Charter leaves the city in Era I and the Hall in camp form. The player can choose
  `TransformTownHall` at any Hall level once the Charter is earned and there is no active, queued or material-waiting Hall upgrade.
  The command stores the permanent form choice without touching the Hall's identity, tile, level, stores or connections. It has no
  resource or reward effects.
- A cycle that starts from that second on uses the effects (completion comes before starts, §6), and so does a walk. Running cycles keep
  their labor, walks their arrival.
- **Era transition** *(planned: built with Era II, `25`)*: when every research node of the current era is completed, `Era += 1` at that
  moment. The M0 engine never changes `Era`, and the report's `eraChanged` is always false (decision 031).

## 6. Rules
**Start rule:** a producer starts a cycle at time `t` if it is `Idle`, not paused (§8), has `w ≥ 1`, its own store holds every input, and every output
that is not the currency fits its own store (`stock + qty ≤` the effective limit, §16; nothing is reserved while it is idle). On start:
subtract the inputs from its store, reserve the outputs, `CycleLabor = LaborRemaining = effective labor`, `SegmentStartedAt = t`,
`PhaseEndsAt = t + ceil(labor / w)`. A start touches only its own store, so one pass in ascending `Id` starts everything that can start.
**Completion rule** at `t == PhaseEndsAt`: `Producing` → the outputs move from reserved into the building's store, the currency into the
purse, then `Idle`. `Constructing` → `Idle`, with auto-staffing in legacy catalogs. `Upgrading` → `Level = TargetLevel`, then `Idle`.
**Delivery rule:** a walker that arrives with goods fills the building's waiting project first (§16), then its store up to its room; what
is left stays with a courier or goes back to a trip's source (§18).
**Ordering at the same `t`:** (1) research completion → (2) building completions in ascending `Id` → (3) trip arrivals in ascending trip
id → (4) courier arrivals in ascending (station `Id`, slot), then the order board (§21: it opens, empty slots refill in slot order, a
caravan arrives) → (5) starts: queued orders while a builder is free, lowest `QueuedOrder` first
(§8, CR-0013), then cycles in ascending `Id`, then couriers leaving their station in ascending (station `Id`, slot) → (6) the Chronicle: the open chapter's goals the city now meets complete, in the chapter's order, and a finished chapter opens the next (§20). Each step is fully applied before the next one. This order is visible to players.

## 7. The algorithm
```
Advance(city, content, elapsedSeconds, absentFrom) -> SettlementReport
  T0 = city.Clock; target = T0 + max(elapsedSeconds, 0)
  t = T0
  loop:
    CompleteDue(city, t)     # research; buildings by Id; trip arrivals by id; courier arrivals by (station, slot); the order board (§21)
    StartEligible(city, t)   # held loads back where room appeared (§19); cycles by Id; couriers at their station by (station, slot)
    Chronicle(city, t)       # goals the city meets complete; a finished chapter opens the next (§20)
    next = min(next due time of every event source)
    if next is none or next > target: break
    t = next
  city.Clock = target
```
`Advance(city, 0)` (a **zero-length advance**) runs `StartEligible` at the current clock (and completes an event due exactly there).
Every city request ends with one, after its mutation if it has one (`03`, request lifecycle step 7; the caller runs it, not the mutation), so
the state it stores and returns is canonical: another zero-length advance would change nothing.
The event sources (research timer, building timers, trip arrivals, courier arrivals, the order board of §21, later the mailbox of §13) are a list in the order of §6;
`next` is the earliest of them. An event due at the clock completes first, in the order of §6 (a canonical city has none: every timer and
walk ends ≥ 1 s after it starts, but a restored city may). An event due before the clock means an invalid city: `Advance` throws before it
changes anything. Within one advance the map does not change (only mutations change it), so a walk's time between two buildings is computed
once per advance and kept (§17).

With city upkeep, elapsed work and consumption through an event second use the preceding interval's rates. Completions and deliveries
then apply before recalculating coverage for the next interval. Founding grace covers both goods. Afterwards, a good causes a shortage
when it has positive resident demand and both its paid coverage and pantry stock are zero. Either missing good activates the same
shortage rates. Construction uses the crew's shortage rate. Production, research and survey use the working building type's
`shortageSpeedPermille`. Their finish seconds round up once from exact remaining work. A zero rate preserves work, assigned staff,
and queued survey tiles. A refill that covers the last missing good resumes eligible work at the delivery second, even when
the upkeep clock was idle. A manual pause and a missing crew still apply. A courier's arrival and cargo actions stay in their normal order. With upkeep, its
next leg uses the station's supply speed after all same-second deliveries, including another courier's refill. Apply the rate
to the path cost and round up to seconds once. A leg already underway keeps its arrival time, and resident trips use normal speed.

## 8. Mutations (all happen at `city.Clock`, after settling)
| Mutation | Checks (error code) | Effect |
|---|---|---|
| PlaceBuilding | type known (`UNKNOWN_BUILDING_TYPE`), of the city's era or earlier, unlocked and allowed by the founding rule (`BUILDING_LOCKED`), in bounds (`OUT_OF_BOUNDS`), on grass, or on fertile soil for farms (`TERRAIN_BLOCKED`), with the type's site met (`NEEDS_FOREST`, `NEEDS_ROCK`, `NEEDS_FERTILE_SOIL`; M1-03, §17), on open land (`LAND_CLOSED`), tile free of buildings and roads (`TILE_OCCUPIED`), below the type's `maxPerCity` and any limit from the completed hall (`BUILDING_LIMIT`), a free legacy builder or room in the legacy builder queue when applicable (`NO_FREE_BUILDER`), the cost's coins (`INSUFFICIENT_RESOURCE`) | pay the coins, `Id = NextBuildingId++`, `Constructing`; its project needs the cost's goods (§16); with legacy rules and no goods, the timer runs from now for the build seconds. With no free builder: `Queued` with `QueuedOrder = NextQueuedOrder++` (CR-0013). With crew rules the new site waits for a crew and any goods |
| UpgradeBuilding | exists (`BUILDING_NOT_FOUND`), Idle/Producing without a waiting or queued upgrade (`BUILDING_BUSY`), level < the type's max level now (`MAX_LEVEL`; base max level + completed `MaxLevelBonus`, §5), a free legacy builder or room in the legacy builder queue when applicable (`NO_FREE_BUILDER`), the next level's coins (`INSUFFICIENT_RESOURCE`) | pay the coins; under legacy rules the upgrade starts now if the cost has no goods, or the building keeps working until those goods arrive (§16). With no free builder the upgrade is queued (`QueuedOrder = NextQueuedOrder++`, CR-0013) and the building keeps working. With crew rules an ordered upgrade keeps the building working until it has both goods and crew |
| AssignWorkers | exists (`BUILDING_NOT_FOUND`), a building with worker slots (`INVALID_ARGUMENT`), not Constructing or Queued (`BUILDING_BUSY`), `0 ≤ n ≤ MaxWorkers` of the current level, also while upgrading, and any nonzero survey crew under `founding` meets its minimum (`WORKER_LIMIT`), the increase `n − assigned` ≤ free (`INSUFFICIENT_WORKERS`); a station's removed couriers' combined loads fit back into their stores (`COURIER_BUSY`, M0-C-3) | set `n`; a producer gets the labor segment update (§3); a station gains couriers at its station or loses its highest slots (§19) |
| TransferWorkers (engine only, CR-0042-T6/T7) | unique targets per kind (`INVALID_ARGUMENT`), job assignments meet the checks of `AssignWorkers`, crew assignments name active or waiting projects in a crew catalog and fit each project’s cap (`WORKER_LIMIT`), net increase fits the free pool (`INSUFFICIENT_WORKERS`), combined removed courier loads fit (`COURIER_BUSY`) | set all counts together, preserving building labor and crew work (§3–4); start crew work on any waiting upgrade that is now ready |
| StartResearch | known (`UNKNOWN_RESEARCH`), not done (`RESEARCH_COMPLETED`), slot free (`RESEARCH_IN_PROGRESS`), prerequisites + current era (`RESEARCH_LOCKED`), a completed science building (`NO_SCIENCE_BUILDING`), the coins (`INSUFFICIENT_RESOURCE`) | pay the coins, fill the slot; the goods are delivered to the science building, then the timer runs (§5) |
| PlaceRoads(tiles) | a completed camp if founding is enabled (`BUILDING_LOCKED`), every tile in bounds (`OUT_OF_BOUNDS`), none on forest or rock (`TERRAIN_BLOCKED`), every tile on open land (`LAND_CLOSED`), a water tile only once the bridge is unlocked (`BRIDGE_LOCKED`; M1-03), without a building or road (`TILE_OCCUPIED`), the coins of level 1 for every tile, of the bridge for a water tile (`INSUFFICIENT_RESOURCE`) | pay, a level-1 road on every tile, a bridge on a water tile (§17) |
| UpgradeRoads(tiles) | every tile has a road (`ROAD_NOT_FOUND`) below the last road level (`MAX_LEVEL`; a bridge has one level), the coins of every next level (`INSUFFICIENT_RESOURCE`) | pay, every road one level up |
| RemoveRoads(tiles) | every tile has a road (`ROAD_NOT_FOUND`) | remove them, bridges too; nothing is refunded (a walker left without a path waits, §17) |
| StartTrip(source, target, item, amount) | both buildings exist (`BUILDING_NOT_FOUND`), item known (`UNKNOWN_ITEM`) and not the currency (`INVALID_ARGUMENT`), amount allowed (§19: `INVALID_ARGUMENT` for an unknown preset, `AMOUNT_MODE_LOCKED`), the target accepts the item (`ITEM_NOT_ACCEPTED`: its waiting project needs it or its store holds it), a walk joins source and target (`NO_PATH`, M1-03); a resident is free (`INSUFFICIENT_WORKERS`); the amount gives at least 1 (`NOTHING_TO_CARRY`) | a resident takes the first load and walks (§18) |
| SetRoute(station, slot, stops) | station exists (`BUILDING_NOT_FOUND`) and is a courier station (`INVALID_ARGUMENT`), slot 1..MaxWorkers of its level, 0 or 2..`maxRouteStops` stops, 1..`maxStopActions` actions per stop, no two consecutive stops (last and first included) at one building (`INVALID_ROUTE`), every stop's building exists (`BUILDING_NOT_FOUND`), every item known (`UNKNOWN_ITEM`) and not the currency (`INVALID_ARGUMENT`), every amount allowed (as StartTrip); with 1 or more stops: a built `routeBuilding` (`ROUTES_LOCKED`) and no delivery lines on the slot's courier (`COURIER_BUSY`), a walk for every leg, station to first stop to … to station (`NO_PATH`, M1-03) | replace the slot's route (0 stops clears it); the slot's courier, if any, returns its load and starts again from its station (§19) |
| CancelDelivery(station, slot, line or all) | station exists (`BUILDING_NOT_FOUND`) and is a courier station (`INVALID_ARGUMENT`), the slot has a courier (`INVALID_ARGUMENT`), the line is one of its lines (`DELIVERY_NOT_FOUND`); "all" always applies | remove the line, or every line and the route; a courier whose running line or route went returns its load and starts again from its station (§19) |
| SetPaused(building, paused) | exists (`BUILDING_NOT_FOUND`), a producer or courier station (`INVALID_ARGUMENT`), not Constructing or Queued (`BUILDING_BUSY`) | set the flag (the same value again changes nothing); a running cycle runs on; a station's couriers act as §19 says |
| SetStockpile(building, stockpile) (CR-0028) | exists (`BUILDING_NOT_FOUND`), is the content's order building (`INVALID_ARGUMENT`), is finished (`BUILDING_BUSY`) | set its sale mode; no stock, workers or running cycle change |
| ReenergizeCouriers | — | every courier's stamina is its station level's; resting couriers are at their station again, ready to leave (§19) |
| ClaimGoalReward(goal) | a goal of the content's Chronicle (`UNKNOWN_GOAL`), completed (`GOAL_NOT_COMPLETED`: open, or of a chapter not opened yet), not claimed (`GOAL_ALREADY_CLAIMED`) (M1-04, §20) | the goal is claimed at the clock; its coins go into the purse (named as refunded currency, the ledger's `REWARD_GOAL`), its decoration, if any, into the owned decorations; nothing is paid |
| FulfilOrder(building, slot, number) | the slot holds the order with that number (`ORDER_NOT_FOUND`), the building is a finished building of the content's order building, the Trading Post (`ORDER_BUILDING_MISSING`), its store holds every good of the order (`ORDER_GOODS_SHORT`) (M1-05, §21) | the goods leave that store (spent), the price goes into the purse (named as refunded currency, the ledger's `ORDER_PAYMENT`; the goods are `ORDER_GOODS`), the slot is empty until the clock plus the open chapter's tier's refill wait, the Chronicle counts one order fulfilled |
| FulfilCaravan(building, number) | the caravan in town has that number (`ORDER_NOT_FOUND`), then the building checks of FulfilOrder (M1-05, §21) | as FulfilOrder; its decoration, if any, goes into the owned decorations, the caravan leaves (the next one keeps its day start) and the Chronicle counts one caravan fulfilled |
| MoveBuilding(building, x, y) (M1-06) | exists (`BUILDING_NOT_FOUND`), not Constructing, Queued or Upgrading (`BUILDING_BUSY`), then the tile checks of PlaceBuilding: in bounds (`OUT_OF_BOUNDS`), terrain and site (`TERRAIN_BLOCKED`, `NEEDS_…`), open land (`LAND_CLOSED`), no building (its own tile included), road or decoration (`TILE_OCCUPIED`) | the building stands on the new tile with its level, store, workers, cycle, pause and projects; nothing is paid. Walks under way keep their arrival; every later walk uses the new tile (§17) |
| DemolishBuilding(building, confirmLoss) (M1-06) | exists (`BUILDING_NOT_FOUND`), not Upgrading, without an upgrade waiting or queued (`BUILDING_BUSY`), its type `demolishable` (`NOT_DEMOLISHABLE`: the Town Hall), a finished house's workers ≤ the free workers (`INSUFFICIENT_WORKERS`), a finished science building with no research in the slot (`RESEARCH_IN_PROGRESS`), a station's couriers' loads all fit back (`COURIER_BUSY`), nothing lost or `confirmLoss` (`GOODS_INSIDE`) | `demolishRefundPermille` of the coins paid (its cost's and each upgrade's coins up to its level, rounded down) go into the purse (refunded). Lost (spent): its store, a running cycle's inputs (refunded first), the loads of trips from it, what trips to it can't put back into their sources, courier loads taken from it. Trips naming it end (a trip to it puts its load back at once); lines naming it go; route stops at it go (a route left with < 2 stops or one building twice in a row is cleared); a courier whose work changed stops working (§19); a station's couriers give their loads back and go with its routes and lines; its workers, tile and any occupied builder or queue position are free |
| PlaceDecoration(decoration, x, y) (M1-06) | known (`UNKNOWN_DECORATION`), one owned and not placed (`DECORATION_NOT_OWNED`), a completed camp if founding is enabled (`BUILDING_LOCKED`), in bounds (`OUT_OF_BOUNDS`), grass or fertile soil (`TERRAIN_BLOCKED`), open land (`LAND_CLOSED`), the tile free of buildings, roads and decorations (`TILE_OCCUPIED`) | one owned decoration stands on the tile; nothing is paid. It produces nothing, needs no workers and is crossed like a building (§17) |
| PutAwayDecoration(x, y) (M1-06) | a decoration stands there (`DECORATION_NOT_FOUND`) | it leaves the tile and is owned again; nothing is paid |
| CancelResearch(research) (M1-06) | the slot holds that research (`RESEARCH_NOT_RUNNING`) | `cancelResearchRefundPermille` of its cost's coins (rounded down) go into the purse (refunded); goods already delivered stay spent; the slot is free at once |
| NameTown(name) (M1-06) | the name passes `TownNameRules` (`INVALID_ARGUMENT`; the server refuses it before the lock, `05`) | `CityState.TownName` is the name (the engine never reads it) and the town is named for the Chronicle's `townNamed` goal |
| DismissOrder(slot, number) | the slot holds the order with that number (`ORDER_NOT_FOUND`) (M1-05, §21) | the slot is empty until the clock plus the refill wait; nothing is paid, moved or counted. The caravan can't be dismissed |

**Starting an upgrade** (legacy: at once or when its last good arrives; crew projects: when both the goods and crew are ready): a running cycle (frozen or not) ends without output and its inputs go back
into the building's store (they always fit: a running cycle's inputs are reserved, §16); the building is `Upgrading` to `TargetLevel = Level + 1`. The next level's upgrade seconds give the legacy timer or, in a crew project,
the work required from one builder. A courier station's couriers stop (§19). Staffing that starts one or more upgrades returns the
combined cycle input refunds in its mutation result. **Legacy builders busy** = `Constructing` + `Upgrading` + upgrades waiting for goods; a free builder means busy < builder slots
(`builderSlots` + completed `BuilderSlots`, §5).
**Builder queue** (CR-0013): with no free builder, a placement or upgrade that passes every other check is queued while fewer than
`builderQueueLength` orders wait; its coins are paid then, so it can't fail later. Queued orders are not busy builders. At every start
step (§6, step 5) they start while a builder is free, lowest `QueuedOrder` first (the order they were made in): a construction as a
construction site, or with its timer from then when its cost has no goods; an upgrade waits for its goods, or starts (above). So an order
starts at the exact second a construction or upgrade completes or a research adds a slot. Cancelling a queued order is M1-06.
Checks run in the listed order; the first failure is returned and changes nothing; a list of tiles or stops is applied all or nothing. An
applied mutation names what it paid and refunded (the ledger rows of `06`). "Current era" means the node's era equals the city's, and a
frozen cycle counts as running (its inputs are refunded). A worker assignment to a building without worker slots is `INVALID_ARGUMENT`.

**Founding camp (CR-0042-T5).** When content defines `founding`, the city starts with an empty map. The hall is the only
building that can be placed until it completes. Its first construction needs no coins or deliveries. With crew rules, the founders can staff the camp themselves.
Its site counts toward its one-per-city limit. The site and completed hall are permanent. The finished hall follows the
ordinary move rule and retains its id. Roads, bridges and decorations can be placed once the hall completes.
The hall's current completed level sets the cottage limit. Construction sites and queued cottages count immediately.
A cottage upgrade uses its existing place, and demolition releases it.

## 9. Determinism rules (shared code)
- Integers only (`long` quantities, seconds, milliseconds and labor; `int` building instance ids, trip ids, slots and permille). Content
  ids are typed structs over text, compared ordinally, such as `ItemId` (decision 022 in `12`). No `float`, `double` or `decimal`.
- Game values are divided only through `IntegerMath`, on non-negative integers: durations round up (`CeilDiv`), labor reductions and walk
  bonuses use `ApplyPermilleReduction`, amounts round down (§19), display estimates round down (`FloorDiv`, §15). Index arithmetic (a
  midpoint, a heap parent) is not game logic.
- Never depend on `Dictionary`/`HashSet` enumeration order. Iterate sorted ids or arrays; a per-advance cache is read by key only.
- No `DateTime`, no randomness, no static mutable state, no I/O inside the engine.
- Use `checked` arithmetic. Overflow is a bug, not a wrap.

## 10. Invariants (each has a test)
1. Same input → structurally identical output and report.
2. **Split invariance:** for one `absentFrom`, advancing `a` then `b` equals advancing `a + b`, for any lengths.
3. **Timer invariance:** construction, upgrade and research completion times don't depend on how time is split, for any lengths.
4. Conservation per item: `final total = initial + produced − consumed − upkeep consumed − delivered + refunded − spent`, where a total counts every store,
   the hall pantry, every load on a walker and, for the currency, the purse (§16).
5. No negative quantity in a store, a load, a project's needs or the purse.
6. Nothing pushes a store's `stock + reserved` above its effective limit: production, deliveries, refunds and returned loads all stop there
   (M0-C-3); goods that don't fit stay with their walker (§18, §19).
7. The clock never decreases.
8. Nothing is produced before construction completes, and nothing during an upgrade.
9. `Σ assigned jobs + Σ assigned crews + workers on trips ≤ provided`. Each building's jobs fit its `MaxWorkers`, each crew fits its base
   and researched project cap, and a station has exactly one courier per worker.
10. Legacy busy builders ≤ builder slots. At most one research is active. When preparation is enabled, at most one other funded
    project receives goods, and it earns no work while prepared.
11. Labor accounting: a cycle completes at the first second at which the worker-seconds put into it, over every worker change, reach its labor.
12. A walk crosses another building only when every path does, and then through as few buildings as possible (§17).
13. Locked buildings are never placed, research prerequisites are always respected, and a locked amount mode is never used.
14. No stamina is spent before `absentFrom`; a load never exceeds its carry limit.
15. A courier has a route or delivery lines, never both; at most `maxDeliveryLines` lines each; every line names its courier's station and
    slot, two different buildings and a quantity of 1..that station level's carry limit; a removed courier leaves no lines (§18).
16. Only producers and courier stations are paused, never while constructing; a paused producer starts no cycle; a courier of a paused
    station never leaves its station (D23, D24).
17. At most `builderQueueLength` orders are queued; after every advance no builder is free while an order is queued; queued orders start
    in the order they were made (CR-0013).
18. Buildings stand on open grass or, for farms, open fertile soil, with their type's site met. Roads stand on open grass or fertile soil and bridges on
    water; no walk steps onto water without a bridge or onto land under mist (M1-03).
19. **Chronicle timing** (M1-04): a goal completes at the first second at which its chapter is open and the city meets it, the same for
    one advance or many; it completes once, and its second never changes.
20. **Chapters in order:** the next regular chapter opens at the second the preceding chapter's last goal completes. An optional
    Charter chapter opens on Charter research independently. No goal of an unopened chapter completes, and produced counters never
    decrease.
21. **Order timing** (M1-05, §21): the board opens at the second the first order building is finished, an empty slot refills at exactly
    its second and a caravan arrives at exactly each day start, the same for one advance or many; an order is the generator's function of
    the seed, its number and the city at its second.
22. **Orders inside the content:** an order asks only for goods the city can make, each amount inside its tier's range and at most the
    largest finished order store's limit, at a price inside its band; no card repeats within its tier's order space.
23. **Nothing orphaned** (M1-06): every trip, delivery line, courier, route stop and load names buildings the city has, after any sequence
    of placing, moving and demolishing; a placed decoration shares its tile with no building or road.
24. **Founding and cottages** (CR-0042-T5): the founding hall occupies at most one tile. It must complete before other placement opens,
    and cottages in every phase fit the completed hall level's limit.
25. **Workforce transfer** (CR-0042-T6): a successful transfer preserves total residents, reserved outputs and earned work. A rejected
    transfer changes no assignment, stock, cargo or progress.

**Supply work (CR-0042-T9):** shortage and refill preserve exact earned work and reserved goods. Staffing and manual pauses
still determine eligibility. Splitting a settlement at depletion or refill gives the same progress and completions.

Which tests hold each invariant, error code and threat: `docs/testing/COVERAGE-MATRIX.md` (M0-81).

## 11. Settlement report
Returned with every settled snapshot: `elapsedSeconds` (the simulated seconds, ≥ 0); `produced{item:qty}` (outputs of completed cycles, the
currency included); `consumed{item:qty}` (inputs of started cycles); `delivered{item:qty}` (goods walkers handed to projects, used up);
`moved{item:qty}` (goods walkers put into stores or a pantry); `refunded{item:qty}` (inputs of cycles an upgrade ended, when its last good arrived during
the advance); `courierSeconds` (the most stamina one courier spent, 0 when none did); `tiredCouriers[{stationId, slot, at}]` (couriers
whose stamina ran out, at the second it did); `completedBuildings[id]` (constructions and upgrades), `completedResearch[id]`,
`completedGoals[id]` (Chronicle goals, M1-04; their seconds are in the city's Chronicle), `eraChanged` (false until the era transition, M2). Ids ascending, items in ordinal order.
The engine also reports `UpkeepConsumed` for pantry units opened, with a separate debit in the ledger. Resource changes are
persisted as aggregated ledger entries (`06`). `ResearchCompletedAt` gives the actual city-clock second of each completion, including
a prepared project promoted and completed in the same advance. The server persists these seconds with the completed nodes.
On the server a settlement is the window's
advance plus the request's closing zero-length advance (§7), so what a command's mutation made startable counts in its report and its
ledger rows (`Settlement`, M0-23).

## 12. Performance budget
Worst case (CR-0008): an 8×8 city of 26 houses at level 2 (156 workers) and 38 courier stations at level 2 (152 couriers, 8 h stamina),
every route between two adjacent buildings, Sturdy Boots done (4 s walks): one settlement after a long absence covers the grace and the
stamina, about 7,300 arrivals per courier, ≈ 1.1 M events. Producers add less per tile than couriers (a 10 s cycle at best). Target:
< 500 ms on a dev machine in Release (CI uses a generous limit: 2 s in Release). Measured in CR-0008-T1 part I: 1,105,952 arrivals in one
settlement, **308 ms** median in Release (Apple A18 Pro); the producer case (64 producers, 8 h) 47 ms. Era I (M1-02): all 13 types at their highest level on the 8×8 map, 18 producers and 108 couriers on the three chains, 191 ms for 8 h away and 106 ms for 7 days after it. On the 18×14 map (M1-03: the same 64 buildings where the map lets them stand, every area open, a bridge on every river tile): 242 ms and 155 ms. Above the target: the 005 fallback
in `12`. The test and the measured numbers: `docs/modules/CityBuilder.Simulation.md` → Tests → `Performance/`.

## 13. Planned extension — external deliveries (not in M0)
Market fills, expired-order returns and other cross-player transfers will arrive through a **mailbox**
(`26-open-market.md`). The settle passes them in as timed events (`t = max(tradeTime, T0)`), processed
before building completions, into a destination store decided in M2 (`26` binding rule 4), ignoring its limit. Keep the event sources in
`Advance` a list, not hard-coded, so this is an additive change.

## 14. Content rules (checked when content loads)
Content becomes a `GameContent` only through `GameContentFactory`, and the engine relies on every rule below. The factory checks the shape
first (required values present, ids `[a-z][a-z0-9_]*` of at most 64 characters, known kinds and effect types, no value where none belongs,
quantities, durations, milliseconds and labor ≤ 10¹²; grid size and worker counts ≤ 32767, the `smallint` columns of `06`; `maxRouteStops`
2..16 and `maxStopActions` 1..8, the API's list limits), then every rule, and lists every error with a stable code (`docs/modules/CityBuilder.Simulation.md`).
1. Recipe and bonus amounts, labor, durations, store limits, tile times, carry limits, stamina, grid size and slots > 0; cost and starting
   amounts ≥ 0; an effect's permille 1..1000; `MaxLaborReductionPermille` 0..1000; exactly one research slot (§5); `builderQueueLength`
   0..32767, 0 when absent (no queue, CR-0013).
2. Ids are unique per kind; era numbers are 1..n; every reference (era, item, building type, research node) exists.
3. Levels are 1..max. A house level provides ≥ 1 worker and nothing else; a producer level has ≥ 1 worker slot, a recipe with an output and
   a store; a courier station level has ≥ 1 worker slot, a carry limit and stamina; a warehouse level has a store; a science building level
   may have worker slots for research. Max workers, workers provided, carry limits and stamina never drop from one level to the next.
4. Exactly one item is the **currency** (`currency: true`). It is never a recipe input, in a store or a storage bonus, and never carried;
   it may be a recipe output and in costs. A storage bonus targets a good, a labor reduction a producer.
5. A building type that is not available at the start is unlocked by exactly one research node; one that is available, by none.
6. The research graph has no cycle, and every prerequisite is in the same era or an earlier one.
7. Σ labor reductions of one building type ≤ `MaxLaborReductionPermille`, and with all of them applied every level's shortest cycle,
   `CeilDiv(effective labor, MaxWorkers)`, is ≥ `MinCycleSeconds`.
8. Every item in a cost, a recipe, a store or the starting city belongs to the era of what uses it (building type, research node, starting
   city) or an earlier one (OD-10).
9. **Stores:** a producer level's store holds every good of its recipe with a limit ≥ that good's recipe quantity; a store's goods and
   limits never shrink from one level to the next.
10. Exactly one building type is the **science building** (kind `science`), with `maxPerCity` 1; `maxPerCity`, where given, is ≥ 1.
11. **Roads:** the ground time is 1..1 000 000 ms per tile (so a walk's sum can't overflow); road levels 1..n; tile times strictly fall from
    level to level and are below the ground time; every level has a cost (to place
    at level 1, to upgrade to it above), the currency only (CR-0008 D6). `crossingSpeedPermille` 1..1000.
12. **The shortest possible walk** (one step between adjacent buildings, every walk bonus applied, §17) takes ≥ `MinWalkSeconds`;
    Σ walk bonuses ≤ `MaxWalkBonusPermille` (≤ 900).
13. **Routes and amounts:** 1..8 amount presets with unique ids and a percentage 1..100; `tripCarryLimit` ≥ 1; `maxDeliveryLines` 1..100;
    `routeBuilding`, when given, names a known building type (without it routes need no building); an `UnlockAmountMode` names `percent` or `exact`.
13a. **Level caps** (M1-02): a type's `baseMaxLevel` (absent: its last level) is 1..its last level, and the `MaxLevelBonus`es of all research
    never raise it past the last level (`LevelCapMismatch`); a `MaxLevelBonus` names a type with a level above its base max level
    (`InvalidEffectTarget`); a `MaxLevelBonus` or `BuilderSlots` amount is > 0.
13b. **The map** (M1-03): optional; when given, its `tiles` and `areas` have the grid's rows and columns (`MapMismatch`), letters `.FRSW` and
    capital letters (`InvalidValue`); the start area and every `OpenLand` area are areas of the map (`UnknownReference`), no `OpenLand`
    opens the start area (`InvalidEffectTarget`); `roughTileMillis` > 0; a `site` or an `OpenLand` needs a map (`MissingValue` at `map`).
13c. **The bridge** (M1-03): an `UnlockBridge` needs a `bridge` (`MissingValue`) and a `bridge` an `UnlockBridge` (`BuildingUnreachable`);
    its tile time is above 0 and below the ground time (`RoadNotFaster`); it costs the currency only (`InvalidCurrencyUse`), like a road.

13d. **Founding** (CR-0042-T4): optional. The founder count is positive and fits the worker count bound. In the starting era the
     designated hall must be available on any building tile, cost nothing to place, and be a unique, permanent warehouse. The designated
     cottage is a house. There is one positive, nondecreasing cottage limit for each hall level in order; each limit fits the worker count
     bound. The opening, cottages and founders use these definitions as described in §3 and §8. Catalogs without `founding` retain the original opening.

13e. **Construction crews and shortages** (CR-0042-T4). The optional `constructionCrews` object defines a positive per-site base crew limit, a positive
     work scale, a rational contribution multiplier in (0, 1], and a crew shortage speed from 1 to 1000 permille. A
     `constructionCrewLimitBonus` adds a positive number of builders per site. It requires this capability. Crew catalogs use this effect
     for construction capacity. The base limit plus all bonuses fits the worker count bound. The scale must represent the largest supported
     construction duration in a signed 64-bit integer and give exact contributions and shortage rates at every crew size through the maximum.
     Each building type can specify `shortageSpeedPermille` from 0 to 1000, with the full rate by default. These definitions are read during
     content validation. T7 applies crew rules to projects and T9 applies shortage responses to work.
13f. **City upkeep** (CR-0042-T8). Optional `upkeep` requires `founding` and two distinct, known noncurrency goods for timber and bread.
     Each provides a positive number of resident-seconds. The cottage allowance and founding grace in active seconds are nonnegative.
     Each hall level has a positive pantry capacity per good, with no decrease on upgrade. A hall with upkeep may omit ordinary storage. Upkeep goods count as uses in the content graph.

The **graph rules** (M0-70) run only when every rule above passed, so they never repeat an error already reported:

14. **Goods are made and used:** every item consumed by a recipe, cost or upkeep must be produced by a recipe. The currency may come
    from the starting purse. Every other good must have a recipe, cost or upkeep use. Reports name the uses of each affected item.
15. **Levels never get worse:** with all max workers, a level's recipe makes each output of the level below at least as fast
    (`output × maxWorkers / labor`) and needs no more of any input for each such output; from level 3, an upgrade costs at least as much
    currency, and as many goods in all, as the upgrade below it (the build cost is not an upgrade).
16. **Everything can be reached, era by era:** playing from the start (the purse, the types available at the start), a type is built once
    it is unlocked, of this era or an earlier one, and its cost can be paid; it rises a level while that upgrade can be paid and the level is within its max level with the done nodes (M1-02); a recipe
    runs once a house can be built and its inputs can be had; a node of this era is done once the science building can be built, its
    prerequisites are done and its cost can be paid. Each era repeats until nothing new is reached. Every building type and level of the
    era, and every node of the era, must have been reached. Only which things can exist counts, not amounts or time; balance is BalanceSim's.
17. **The Chronicle** (M1-04, §20): optional (`chapters`, `decorations`); checked with the graph rules. Chapters are numbered 1..n
    (`ChaptersNotContiguous`), each with a goal (`ValueTooSmall`); goal and decoration ids are unique (`DuplicateId`); every building type,
    item, research node and decoration a goal names exists (`UnknownReference`); a count and a `minLevel` are > 0 (`NotPositive`), coins ≥ 0;
    and something can satisfy every goal (`GoalUnreachable`): a level ≤ the type's last level, a count ≤ its `maxPerCity`, an item some
    recipe makes, a bridge only with a `bridge`, a route only with a courier station, a type at the level for `everyTypeAtLevel`. A name,
    orders and caravans are not checked until M1-06 and M1-05 build what meets them. A `townNamed` goal needs the `townName` section
    (`GoalUnreachable`, M1-06).
19. **Town management** (M1-06): `rules.demolishRefundPermille` and `rules.cancelResearchRefundPermille` are optional, 0..1000 (absent: 0);
    a building's `demolishable` is optional (absent: true); the optional `townName` section has `minLength` > 0 (`NotPositive`),
    `maxLength` from `minLength` to 40 (`InvalidValue`), a `deny` list of lower-case words (`InvalidValue`) and a `defaultName` (required)
    that passes those rules (`InvalidValue`, checked only when the others hold).
18. **Merchant orders** (M1-05, §21): optional (`orders`); checked with the graph rules. The order building, every good, merchant and
    decoration named exists (`UnknownReference`); a good is not the currency (`InvalidCurrencyUse`); merchant ids are unique, and so are a
    tier's merchants (`DuplicateId`); a reference price is ≥ 1 (`NotPositive`); a good is in one merchant's kind only and has a price, the
    mixer and the caravan's merchant have no goods, a tier's merchants have goods, a tier's amounts are exactly its merchants' goods, and
    every level of the order building stores every good (`OrderMismatch`); 1–12 slots, `0 ≤ dayStartSecond < daySeconds`, a board small-order share of 0–1 000‰ (optional, defaults to 0), shape budget of
    1–1 000 000, at most 8 goods per merchant, tiers from chapter 1 in ascending order, kinds 1..the tier's merchants, amounts ≥ 1, markups
    1 000–100 000 ‰, at most 4 096 shapes per tier, a caravan factor of 1–1 000 and `decorationEvery` 0 or with decorations (`InvalidValue`);
    a refill wait ≥ 1 (`NotPositive`).

## 15. Display helpers (not authority)
`shared/Simulation/Runtime/Display/` holds pure estimates for the player's screens. The server never calls them, and nothing they return
is sent or stored. All values are integers, rounded down: seconds, permille (0..1000), or rates in thousandths of an item per hour.
- `PerHour(city, content, building, workers)`: the inputs and outputs per hour at a staffing, from `CeilDiv(effective labor, workers)`; 0 with no workers.
- `NetPerHour(city, content, item)`: outputs minus inputs of the buildings able to run: with workers, and producing, or idle and
  able to start (no stall reason). Frozen cycles, houses, courier stations (their workers are couriers, §19), buildings without workers, constructing or upgrading ones, and stalled ones give 0.
- `SecondsUntilFull(city, content, building, item)`: seconds until the item fills that building's store at its own net rate; null when
  the store doesn't hold the item or the rate is ≤ 0 (CR-0008: per store, part E).
- `ProgressPermille(building, clock)`, `SecondsUntilNextEvent(building, clock)`, `ResearchProgressPermille(city, clock)`: the bar and the
  countdown of a job at a clock the caller chooses (the client runs ahead of its snapshot, `09`); the countdown is null when nothing is
  scheduled, also while a project waits for goods. Walk positions for the map (part D of CR-0008-T2) come from §17's path and the walk's times.

## 16. Stores, the purse and projects (CR-0008)
- **Stores.** Every item except the currency lives in a building's **store**. Each level of a building type lists the goods its store
  holds and a **limit** per good (`storage` in content): producers (their recipe's goods) and warehouses (every good of the era). Houses,
  courier stations and the science building have no store. A store exists from placement, also on a construction site and during an
  upgrade (the current level's limits). **Effective limit** = the level's limit + Σ `StorageCapBonus` of completed research for that good.
  **Room** for a good = effective limit − stock − reserved, where reserved is the building's own running cycle's output and inputs of
  that good (the inputs since M0-C-3: an upgrade that ends the cycle gives them back, and they must fit).
- **The purse** holds the currency: in no building, uncapped. Every coin cost is paid from it at once; coins a cycle produces go into it.
  A **city total** of an item adds every store, every walker's load and, for the currency, the purse.
- **Projects.** A coin cost is paid when ordered; the goods of a cost are **needs** the building waits
  for: a **construction site**, an **upgrade waiting for goods** (the building keeps working), and the **research** at the science building.
  Legacy construction and upgrades use a builder slot while waiting for goods. When a delivery makes the needs empty at `t`,
  start a ready project at `t`. Crew construction and upgrades also require assigned builders (§8).
- **Local upgrade stock (CR-0039).** A player can supply a waiting upgrade from the same building’s store. For every needed good, spend the smaller of the remaining need and the stock on hand. If the last need is filled, start the upgrade at the settled clock when its staffing requirement is met. This action does nothing when a building has no eligible stock or no waiting upgrade.
- **Deliveries** (§6): a walker arriving at a building hands each carried good first to the building's project (the research for the
  science building), at most what it still needs, used up at once (`delivered` in the report); then into the store, at most its room
  (`moved`). Nothing ever enters a store above its limit (§10 invariant 6): a returned load goes back at most the room, and the rest stays
  with its walker (§18, §19).
  A science building that also has a project of its own (a construction site, an upgrade waiting for goods) fills that project first,
  then any needs of the active research, then the prepared research, then its store. This order applies to one-time trips and
  courier deliveries. Only active research can begin when its last good arrives (§5).
- **Hall pantry (CR-0042-T8).** A completed founding hall in an upkeep catalog accepts its two supply goods independently of its
  ordinary store. A walker fills project needs first and puts any surplus of an upkeep good in the pantry, up to the capacity of the
  hall's current completed level. Storage research affects only ordinary stores. Excess supplies follow the usual retained-load and
  return rules. Pantry goods count in city item totals, while trips, orders and local upgrade funding use ordinary stock only.
- **Upkeep clock.** A second counts once while any production, construction, upgrade, research or survey is working. Working
  seconds use the one-time founding allowance first. Then timber demand is the resident count and bread demand is the sum of
  residents above the household allowance in each completed cottage. Each pantry unit pays for the configured resident-seconds.
  The engine credits elapsed seconds before completions and deliveries at that boundary, retains paid coverage, and floors
  uncovered demand at zero. It schedules grace expiration and depletion as events, including the final partial second, so it
  can apply the next interval's population and stock without charging either twice. Shortage effects are specified separately.
- A new city has coins only (CR-0008 D2); the science building is one per city (§14 rule 10).

## 17. The map: tiles, roads and walks (CR-0008)
- A tile holds nothing, a building, a **road** (with a level) or a placed **decoration** (M1-06). Roads are built, upgraded and removed by
  mutations (§8), never on a building or a decoration. A decoration's tile counts as a building's for walks (a crossing).
- **Tile time** (milliseconds, content): a road tile its level's time; another building's tile `CeilDiv(ground × 1000, crossingSpeedPermille)`
  (25 s at 20 %, a **crossing**); every other tile, and the walk's own start and end buildings, the ground time (5 s).
  With `buildingTilesUseRoadSpeed` (Era I, CR-0024), completed buildings use the level-one road time.
  Endpoints keep their actual costs except for unfinished building sites, which use ground time. An isolated road tile still grants its road speed.
  A construction completion updates cached costs. The Unity walk display uses the shared step weights.
- A **walk** steps from tile centre to tile centre in four directions (every turn 90°), inside the grid. A step costs half of the tile it
  leaves plus half of the tile it enters. Integer form: `D = Σ (leave + enter)` over the steps; the walk takes
  `max(1, CeilDiv(ApplyPermilleReduction(D, Σ WalkSpeedBonus‰), 2000))` seconds.
- **Path rule:** among all step sequences from start to end, a walk takes one with the fewest crossings, and among those the least `D`. So it
  avoids every building whenever a way around exists, and uses roads exactly when they make it faster, even with more tiles.
  **Tie rule:** among those, the first in step order, comparing steps one by one in the order x+1, y+1, x−1, y−1 (computed by a search from
  the end, then choosing from the start the first direction that stays on a best path). Every building can be reached.
- A walk keeps the time it started with; the map only changes between advances, and a change applies from the next walk.
- **Terrain (M1-03):** with a map in the content (`29` → Map) every tile is grass, forest, rock, fertile soil or water, and belongs to an
  area. **Open land** is the start area and every area an `OpenLand` of completed research names, from its completion second (derived,
  never stored). A building stands on open grass or, for farms, open fertile soil, with its type's `site` met: `nearForest` / `nearRock` a forest / rock tile beside
  it in the four directions (that tile may lie under mist), `fertileSoil` on soil. A road stands on open grass or fertile soil. Removing it exposes the original terrain. On water it is a
  **bridge** (one level, `UnlockBridge` research, the bridge's cost and tile time). Forest and rock take `roughTileMillis` to cross; a walk
  never steps onto water without a bridge or onto land under mist. Content without a map is all grass and open.
- **No path (M1-03):** when nothing joins two buildings, a new trip, line or route is refused (`NO_PATH`, §8). A walker whose next walk has
  no path (a bridge was removed under it) is **blocked**: it waits where it is with its load and spends no stamina (§18–§19). Blocked
  walkers try again in every start pass (§7), trips by id, then couriers by station and slot; the map changes only by a mutation (followed
  by a zero-length advance) or a research completion (open land), both at a pass, so a blocked walker walks from the first second a path
  exists. A walk already under way keeps its times. An advance keeps cached walk costs until research changes the map or a construction completes on content with building road speed.

### Worker-led tile discovery (CR-0035)

The city stores its discovered tiles in coordinate order, the survey queue in player order and the worker-seconds spent on the first tile. The current head keeps its work when a queue edit leaves it first. Removing the office clears the queue. Restart also clears discovery.

A tile must adjoin open land, an existing bridge or an earlier tile in the proposed queue. Settlement checks actual access at the
head, so bridge removal pauses blocked work. The office counts its workers while the crew meets the configured minimum and the
office is active. With upkeep, the office's supply speed applies to each interval and fractional work stays with the current tile.
Completing a tile opens it at its settlement second, invalidates the path cache and makes the next tile eligible. The timer rounds
up to whole seconds and excess labor ends with the tile.

## 18. Deliveries and trips (CR-0008, amendment 1: D14–D21)
- `StartTrip` (§8) counts `Q` = the amount (§19) of the source store's stock **at the send**, at most the stock. A free resident takes
  `min(Q, tripCarryLimit)` out of the store and walks to the target. The trip remembers `Remaining = Q − taken` and gets the next trip id.
- **Legacy courier deliveries:** older servers could dispatch a manual delivery to a station. The free couriers were those without a route whose
    station is not `Constructing`; the engine picks the one with the fewest lines, then the shortest walk from its station to the source,
    then the lowest station id and slot (D17). `Q` becomes `ceil(Q / c)` **lines** in order, `c` = that station level's `carryLimit`, each of
    `c` but the last (the rest); each line gets the next line id (`NextLineId`, never reused). A courier's lines, at most
    `maxDeliveryLines`, are its queue. Existing queues continue to settle and may be cancelled.
- **A trip** (a worker's delivery) walks by §17 and never tires. At the target the load is delivered (§16). What doesn't fit ends the
  sending (M0-C-3): `Remaining` becomes 0 and the worker carries the rest back (`ToSource` with a load); at the source it puts back what
  fits (a **returned load**), and with some left it **waits** there (`Waiting`, no walk) and puts the rest back in the start pass of the
  first second the store has room (§7; it frees its worker when all is back). Otherwise, with `Remaining > 0` the worker walks back to the source
  (`ToSource`), takes `min(Remaining, stock, tripCarryLimit)` there (none: the trip ends), lowers `Remaining` and walks to the target again;
  after the last put the trip ends and the worker is free. A trip keeps its source, target and item; its load, rest, leg, departure and
  arrival change at each end of a leg. A trip can't be cancelled in M0 (D18). **Blocked (M1-03):** at the target with no walk back the
  worker waits there (`BlockedAtTarget`, with what it would carry back); at the source with something to take but no walk to the target it
  takes nothing and waits (`BlockedAtSource`; the goods stay in the store, and with nothing left to take the trip ends as usual). A
  blocked leg keeps the departure and arrival of the walk that brought it there.
- **A courier's lines** run as §19 describes; CancelDelivery (§8) removes one line or, with "all", every line and the route.

## 19. Couriers, routes and amounts (CR-0008)
- A **courier station**'s level sets `MaxWorkers` (couriers), `carryLimit` (all goods together) and `staminaSeconds`. Its workers are
  couriers in slots 1..assigned; adding workers adds couriers at the station with full stamina; removing them removes the highest slots
  (with their delivery lines; their loads go back).
- A **route** belongs to a slot: 2..`maxRouteStops` stops in order, each a building and 1..`maxStopActions` actions (take or put, a good,
  an amount). Two consecutive stops (the last and the first included) are at different buildings.
- **Routes need the `routeBuilding`** (content: the Scriptorium; none named: no gate) built, i.e. present and not `Constructing` (D15); a courier has a route or
  delivery lines, never both (D19).
- **Courier states:** `AtStation` (ready, or without work) · `Walking` to stop `i` (on lines: `1` = the first line's source, `2` = its
  target, `3` = return excess to the source) · `Returning` home · `Resting` (no stamina) · `Blocked` (M1-03): waiting at building `waitsAt` for a walk to stop `toStop`
  (0: home), with no times. A courier `AtStation` with a route or a line and stamina > 0, whose station is
  neither constructing, upgrading nor paused, leaves in step (5) of §6 for stop 1; when no walk joins them it is `Blocked` at its station.
  Any walk a courier starts (to a stop, a line's source or target, or home, tired or not) with no path makes it `Blocked` where it is
  (§17); it then walks from the second a path exists. Cancelling the line it waits to walk on stops it like a walking courier.
- **A paused station** (D24): a courier walking to a stop arrives and does that stop (a route stop's actions; on a line, a take at the
  source takes nothing, or a put at the target is done and any excess is walked back to the source before the line ends). It then walks
  home; a courier on a route gives back what it carries before walking home; a `Returning` or `Resting` courier goes on as before. Its route and lines stay; once unpaused it leaves from its station for
  stop 1 (or its first line's source). The last courier is home at `max` over its walking couriers of their arrival plus the walk from
  that stop home, and over its returning ones of their arrival (display only).
- **On lines** (D16): at the first line's source it takes `min(quantity − carried of the good, stock, free carry room)` and walks to the
  target; if it carries none of the good, the line ends there. At the target it puts all it carries of the good (§16), what doesn't fit
  stays on the courier, which walks to the source before putting the excess back (CR-0024). A full source keeps it waiting there with the
  remaining load. After unloading the remainder, the line ends. After a line ends it walks to the next line's source,
  or home when none is left (`Returning`). Arrivals spend stamina. A tired courier finishes returning any excess to the source before
  going home to rest, with other lines waiting. At an
  arrival at stop `i` it spends stamina (§2), runs the stop's actions in order, then walks to stop `i+1` (after the last: stop 1); if its
  stamina reached 0 it walks home instead (`Returning`), and on arrival rests, or stands `AtStation` if it was re-energized meanwhile.
- **Take:** from the building's store, the amount of its stock, at most the stock and the free carry room. **Put:** the amount of what the
  courier carries of that good, delivered by §16; the rest stays on the courier. A courier never waits: it does what it can and walks on.
- **Load:** every carried quantity remembers the building it came from. When a courier stops working (its worker is removed, its route is
  replaced, its running line or route is cancelled, its station starts an upgrade, it ends a stop at a paused station), each quantity goes back into the store it came from at once, at most
  its room (a returned load); the rest stays on the courier, and the courier stands `AtStation` (one without stamina, resting or walking
  home tired, rests). A courier at its station (`AtStation` or `Resting`) without a route and without lines puts what it carries back as
  room appears: first in every start pass (§7), couriers by station and slot, then waiting trips by id (M0-C-3). A courier with a route
  or lines keeps its load for that work (a resting one delivers it once re-energized).
- **Amounts:** a **preset** (content: All 100 %, Half 50 %, Quarter 25 %) is always allowed; **percent** (1..100) and **exact** (≥ 1) only
  after a research with `UnlockAmountMode` (else `AMOUNT_MODE_LOCKED`). Of a base `b` (the stock for a take or a trip, the carried quantity
  for a put): a percentage gives `max(1, b × p / 100 rounded down)` when `b ≥ 1`, else 0; an exact number gives itself; then the limits above apply.

## 20. The Chronicle (M1-04)
Content (`29` → The Chronicle): chapters by number, each with goals in the order shown; a goal has an id, an advisor (who says its line),
a condition and a reward (coins, a decoration, both or neither; every goal has a story line). Conditions (`kind`, JSON names):
`townNamed`; `buildingCount(building?, minLevel = 1, count)` (no `building`: any type); `produced(item, count)` (since the chapter opened;
the currency counts only a recipe's coins, never a reward); `researchDone(research)`; `roadTiles(road: road | bridge, count)` (tiles now);
`routesSet(count)` (courier slots with a route now); `ordersFulfilled(count)`, `caravansFulfilled(count)` (since the city began, M1-05);
`everyTypeAtLevel(minLevel)` (every type of the city's era or earlier that can reach the level has a built one there; chapter 6). A built
building is one not constructing or queued; an upgrading one counts at its current level.
**State** (`ChronicleState`): the open chapter (0 until the first advance opens chapter 1), the completed goals with their completion and
claim seconds, the produced counter per item (recipe outputs since the city began, kept only when the content has chapters), the counters
when the open chapter opened (its `produced` goals count from there), the orders and caravans fulfilled, and whether the town is named.
The counters live in the city, not in a building: upgrades, moves and demolition (M1-06) never lower them.
**Completion** (§6 step 6): after every pass of `Advance` in which something a goal reads changed (a cycle, a construction or upgrade, a
research; the first pass always, since mutations happen between advances), the open chapter's unfinished goals the city meets complete at
that second, in the chapter's order, and the report's `completedGoals` names them. When the last one completes the next chapter opens in
the same second (its baseline taken then) and its goals are checked at once; the last chapter stays open. Opening waits for completion,
not for claims (owner, M1-04). Claiming a reward is a mutation (§8): the claim second is kept with the goal, a reward is paid once, and
a reward's coins are no production (they count toward no `produced` goal). **Owned decorations** (`CityState.OwnedDecorations`, id → count)
are the city's, not the Chronicle's: M1-05's caravans and the shop also give them, and M1-06 places them.

A founding catalog can set `opensWithCharter` on its final chapter. That chapter starts evaluating at the recorded Charter second,
even while an earlier chapter has uncompleted goals or unclaimed rewards. The current regular chapter number stays available and
keeps advancing its own goals. A goal with `additionalConditions` completes when its primary condition and all the additional
conditions are met together. Its current and target values report how many conditions are met and how many it requires.

Production defaults to `scope: chapter`; `scope: city` credits goods made before opening. Orders count from founding by default.
`suppliesDelivered(item, count)` counts only accepted pantry deposits. `upkeepConsumed(item, count)` counts only whole supply units
opened for upkeep. `tilesDiscovered(area, count)` counts land surveyed in a map area outside the start. In the Charter chapter,
`ordersFulfilled`, `upkeepConsumed` and `tilesDiscovered` can set `scope: charter`. The engine captures their baselines at the
Charter, after accruing upkeep and survey work for the interval that ends there. A Charter survey target is the smaller of the
configured count and the land still undiscovered at the Charter. It is met immediately when none remained.

Supply goals add settlement boundaries at the first whole second when enough units will have been opened at the current demand.
This keeps completion seconds stable when the same absence is settled in pieces. Pantry receipts and finished survey tiles also
trigger goal checks at their settlement seconds.

## 21. Merchant orders and the caravan (M1-05)
Content (`29` → Merchant orders and the caravan, rule 18): the order building (`trading_post`), the board's slots, the caravan's day
(`daySeconds`, `dayStartSecond` of the UTC day), reference prices, merchants (a merchant's goods are its **kind**; the mixer and the
caravan's merchant have none), tiers by first chapter (merchants, kinds range, each good's amount range, markup band, refill wait), the
caravan (kinds range, amount factor, markup, a decoration every `decorationEvery` caravans in turn) and the shape budget.
**State** (`OrderBoard`): the order seed (from the city's id when the city is made), the server's Unix second at which the city clock was
0, whether the board is open, the slots (an order, or empty with its refill second), the next order number, the caravan in town (or
none), the next caravan's second and how many have arrived. An order keeps its number, merchant, goods, price, second and, for a
caravan, its decoration; it never expires (G44).
**Events** (§6 after the couriers, `OrderBoardSource`): the board opens at the second the city's first order building is finished: every
slot is due then, and the first caravan. A due slot gets board order `NextOrderNumber` (then the number moves on); when nothing can be
asked it stays empty for the tier's refill wait. A due caravan gets caravan number `CaravansArrived + 1` and replaces the one in town
(an unfulfilled one leaves without a penalty); the next is due at the first day start after it:
`t + daySeconds − FloorMod(origin + t − dayStartSecond, daySeconds)`.
**The generator** (`OrderGenerator`) makes order or caravan `n` at second `t` from the seed, `n` and the city at `t`, nothing else:
1. The tier is the last one from a chapter ≤ the open chapter (chapter 0 counts as 1). Use the highest-level finished order building
   for all the goods on a card. Storage limits never shrink with a level and completed research applies to all of the city's stores
   that hold the good. An **available** merchant has a good that a building the city may place makes (`IsUnlocked`) and whose effective
   limit in that store exceeds `storageReserve`. No finished store or no eligible goods means no card.
2. **Shapes:** for each kinds count `k` of the range (the caravan's range for a caravan), clamped to the available merchants, every set of
   `k` merchants in the tier's order and every non-empty subset of each one's goods (bit masks 1, 2, … in merchant order) is a shape;
   its merchant is the kind's own (`k` = 1), the mixer (`k` ≥ 2) or the caravan's merchant. A shape's goods are sorted by item id.
3. A shape's **price levels** `S = 1 + ApplyPermille(Vmin, max − min markup)` (`Vmin` = Σ min amount × factor × price; 1 for the
   caravan); its card space `N = S × Π (max − min + 1)`; its share `L = min(N, max(1, shapeBudget / shapes of its k))`.
4. **Place:** `M = Σ L`; `i = P(n mod M)` over `M`, then the shape whose share holds `i` and the position `p` inside it; `j = P(p)` over
   that shape's `N`. `P(x) = (a × x + b) mod size`, `a` = the first number from `1 + H(salt 0xA) mod size` coprime to the size, `b =
   H(salt 0xB) mod size`, `H = Mix(seed ⊕ hash ⊕ salt)`: the space's hash (kind 1 board / 2 caravan, the tier's first chapter, its shapes)
   or the shape's (kind, merchant, goods, ranges, band). `Mix` is SplitMix64's finalizer; an id's hash mixes its UTF-16 units one by one.
5. **Card:** `j`'s mixed-radix digits: the price level `j mod S`, then each good's amount `min + digit` in item order (× the caravan's
   factor), capped at the selected store's effective limit for that good minus `storageReserve` (0 when omitted in older content).
   This cap applies only to newly generated cards. `V` = Σ final amount × price; `lo = ApplyPermille(V, min)`,
   `hi = ApplyPermille(V, max)`; price = `lo + FloorDiv(level × (hi − lo), S − 1)` (`lo` when `S` = 1).
   When `smallOrderSharePermille` is set for the board, each shape splits into cards where all quantities fall in their lower third
   (rounded up) and the other cards. Reserve the target share of `L` for the first region, capped at its size. Keep at least one place
   for the second region when it exists, and use more of the first if the second cannot fill the remaining share. Permute inside each
   disjoint region and expand the amount rank back to the original mixed-radix digits. The total shape share and price levels stay the
   same. The caravan and a board with a zero setting use the original card permutation.
6. A caravan whose number is a multiple of `decorationEvery` brings decoration `(n / decorationEvery − 1) mod count` of the list.
Because `a` is coprime to the size, distinct numbers below `M` give distinct places, distinct places distinct cards (merchant, goods,
amounts, price): **no card repeats within `M` consecutive orders** of one tier and unlock set (owner, M1-05; an amount the store cap
lowers can meet another). The budget gives each kinds count about the same share. Fixed vectors: `OrderGeneratorTests` (the fixture's
content, seed 42); the Era I day at the fastest pace: `Era1OrdersTests`.


## CR-0024 one-off dispatch and restart

CR-0031 uses a free resident for every new one-off dispatch through the API. The server verifies the free resident count. Existing
courier lines continue through the settlement and cancellation rules in §18. Couriers can be assigned automatic routes.

A confirmed restart runs inside the existing city lock and resets the town to a starter state. The town's city and player ids,
monotone state version, building and trip id sequences, command receipts and audit history are retained. The city clock and
progression start over. The ledger records the net stock discarded or granted by the restart.
