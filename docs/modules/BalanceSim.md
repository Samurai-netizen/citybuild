# BalanceSim

**Path:** `tools/BalanceSim/` · **Kind:** .NET project (console, net10.0) · **References:** `CityBuilder.Simulation`,
`CityBuilder.Infrastructure` (its content loader only) · **Referenced by:** `BalanceSim.Tests`

Era I towns staff supplied research. The first research takes priority over producers. Subsequent research gets one worker before production and can use spare workers afterward. The scripted first session adds housing early and staffs research at the baseline so production can keep running.

For staffing comparisons, `--reserve-waiting-scribe` keeps one available scribe assigned while an ordered research awaits materials.
Couriers and the resident reserved for manual delivery keep their usual precedence. Supplied research uses the ordinary staffing policy.

## Purpose
BalanceSim plays the real content on the shared engine and reports the numbers `core-instructions/24-economy-design.md` asks for
(→ "Metrics we track", "Balance simulator"). It uses simple, documented player strategies and check-in patterns, and needs no server,
database or client. A content change runs it first (`core-instructions/19-change-recipes.md` → Content-only change). It never changes
content or code, it is never deployed, and its strategies are heuristics, not a model of real players. How to run it:
[run-balance-simulator.md](../how-to/run-balance-simulator.md).

## How a run works
1. A new city from `CityFactory.CreateStarterCity` (the content's starting city). City clock 0 is the first check-in.
2. **Check-ins** come from the pattern (`SessionPattern`). For recurring daily and interval patterns, the first lasts
   `--first-session-minutes` (30) and later ones use `--session-minutes` (5). The three first-week presets set their own hours and
   visit lengths, and repeat day seven for longer runs. The strategy can act at the start of each check-in and every `--decision-seconds`
   (10) thereafter. The player stays present for the whole check-in. Settlement steps remain at most 10 s while present, with additional
   boundaries at decisions and timeline samples.
3. **Between check-ins** the city advances in steps of at most 60 s (`RunOptions.AbsentTickSeconds`). The player counts as absent from
   the check-in's end plus `--grace-seconds` (300, the server's `Simulation:PresenceGraceSeconds`), so couriers spend stamina (`04` §2).
4. Every action goes through the engine's rules (`CityActions`), and each one that applies ends with a zero-length advance, as a server
   request does. `RunRecorder` advances the city, sums the settlement reports, and measures stall and idle-worker time at the start of
   every step.

## Strategies

### Era I (Chronicle content)
`EraTown` names the town and claims completed goals before spending and again after each decision. It orders the basic wood
chain, starts Trade Charter, waits for the first sale, then expands into stone and bread. It follows the same construction
priorities for all three players so research order can be compared. Each site must be open and meet its terrain rule. The town
lays roads and a bridge for the Chronicle, builds two wood lines so one can supply upgrades, and upgrades the Town Hall.

The strategies consider research whose input goods already have producers. `ResearchRush` chooses the cheapest eligible node.
`GreedyCoins` prefers nodes helping the coin chain, then the cheapest remaining node. `Balanced` prioritizes stone, storage,
transport and the bread chain before later upgrades. All three pursue the Charter.

Couriers serve waiting projects, the second Trading Post for orders, then recipe inputs. The first Trading Post sells planks.
The second has no workers so its planks accumulate. Adding goods in producer order keeps loaded couriers on their own goods.
At each decision, offers including the caravan compete on total payout. The player takes the highest payable offer, checks
stock again for each remaining offer, and keeps slot order on ties with the caravan last. A single finished, unpaused post
must hold the whole order. The lowest eligible building id wins. No offer is dismissed.

### Era I founding preview

With the opt-in founding catalog, the strategy starts on an empty field. It builds the Hall, a cottage, the wood line and the
Scriptorium, researches Trade Charter and staffs the Trading Post. Construction crews, researchers and producers share the
same workers, with one resident reserved for manual deliveries. The opening is funded from the starting purse and sales.
The strategy skips Chronicle rewards so the opening measures the trade chain's ability to sustain itself.
`FirstSessionScenario.Run` uses that same decision policy for founding content and records the first sale as a completion.
The `--no-hand-delivery-reserve` control lets those workers take other jobs and measures how the opening responds. Timber and bread
use additional route stops at the Hall. When a route does not serve the pantry, a free resident delivers what the pantry can
take after dispatching project goods and recipe inputs. After the first sale the policy reserves the first courier station,
then adds housing, a second wood line, and the stone and bread chains. It uses merchant orders and assigns scribes before
filling producer slots. Balanced favors unlocks and transport among affordable projects, ResearchRush chooses the cheapest,
and GreedyCoins favors coin output while opening stone to unblock construction. The strategy prepares one next research
when it can pay for it and deliver its materials. A research delivery to the Scriptorium can fill either slot.
Loaded couriers keep their posts, and new courier staffing leaves room for at least one resident per producer when the current
crews and research permit. During visits a resident can deliver outstanding project goods and replenish a producer that lacks its next input batch even when a route serves it.

### M0 slice
Every step runs research, builds and upgrades, workers and logistics in order.
- **Content, not ids** (`ContentChain`): the coin chain is the producers whose recipe makes the currency, then the producers of their
  inputs, raw first (M0: Woodcutter's Hut, Sawmill, Trading Post). Houses, the science building and courier stations are found by kind.
- **Basic city** (`Construction.NextBasic`): the science building (if research is wanted), one of every chain type, then a courier
  station. A house comes first whenever the workers would not cover the next building's slots. The coins for chain types still missing
  (the basic reserve, locked types included) are kept back from growth, upgrades and research, except research that unlocks one of them.
- **Growth** (`Construction.NextExpansion`, `NextUpgrade`, `NextStationUpgrade`): more couriers when the routes can't hold another chain
  building; otherwise the producer of the first good whose demand at full staffing exceeds its supply, else another coin producer.
  Buildings go on the first free tile in row-major order. Only one project waits for goods at a time, and an upgrade with goods is only ordered
  once every chain type stands and when its goods can reach it without the building itself: other buildings hold them, or make them
  from inputs that can reach them the same way (M0-A: the only hut's upgrade waited for planks made from its own logs).
- **Workers** (`Workforce`): courier stations first, then producers one worker at a time in chain order. Upgrading buildings get none.
  One resident stays free for hand deliveries.
- **Logistics** (`Logistics`, `Routes`): one route per good (its producers take, its waiting projects and consumers put, all), split into
  balanced slices beyond the route limit. Neighbouring routes are joined when couriers are short. Couriers re-energize at each check-in.
  Projects and producers that routes cannot serve get resident deliveries from the building with the most stock, using `DeliveryAmount`.
  No roads are built.

| Strategy | Research | Builds |
|---|---|---|
| `GreedyCoins` | Only nodes that unlock or speed up a chain type, cheapest first | Grows the chain with every coin; upgrades only when the grid is full |
| `ResearchRush` | Keeps the slot busy: the cheapest available node first | Grows only with the coins above the next node's cost; no upgrades until all research is done, then plays like `Balanced` |
| `Balanced` | Every node, cheapest first | Alternates new buildings and upgrades; keeps the cheapest node's coins back while the research slot is free |

## Output
`--out` (default `artifacts/balance-sim/`, ignored by git) gets one folder per strategy × pattern, `<strategy>-<pattern slug>/`, and
`index.md` comparing the runs.
- `summary.md`: the settings; milestones (first research, first coins, each research started and done, all research, each building type
  first built and first at its max level, every type at max level); coins produced (per hour and per day) and spent (placements,
  upgrades, research); goods produced, used, delivered and moved; workers (average, idle share); producer time by state (running,
  upgrading, each stall reason of `04` §4); logistics; merchant orders (board orders and caravans fulfilled, coins from them); the city at
  the end; rejected actions (none expected).
- Chapter start times come from the last required goal of the preceding chapter. The Charter time comes from the exact research
  completion second, even when the last delivery also happened inside that step. Order share divides board and caravan income by
  sales, orders and claimed goal coins combined.
- **Research time** attributes each second through the Charter, or through the run end if it is still ahead. The five rows cover time
  before the first order, between orders, awaiting delivery, awaiting scribes and working. A missing delivery takes priority over
  missing scribes. Supply coverage divides the time an active order had all its goods by its total ordered time. Actual scribe time
  sums assigned workers multiplied by working seconds. A fixed timer contributes elapsed working time and zero scribe time.
- **Nothing affordable** counts time when the purse cannot cover any unlocked building, eligible upgrade or available research.
  It measures coin pressure only. Goods can arrive later. Land and builder availability are outside this measure.
  **Check-ins without decisions** count visits without a successful build, upgrade, road, worker change, research, order,
  naming or goal claim. Routine deliveries, route maintenance and re-energizing alone leave a visit empty.
- `timeline.csv`: a row every `--sample-minutes` (15), at every check-in start and at the end: time, presence, purse, plain sales and
  per hour, stock per good, count and levels per building type, builders, workers provided / assigned / free, couriers, research, and
  how many producers run or stall per reason. Item and building columns follow the content, so content changes need no code change.

## Rules and invariants
- **Deterministic:** the same arguments write the same bytes (tested). There is no clock and no randomness, everything is sorted
  ordinally or kept in content order, numbers are integers in the invariant culture, and lines end in `\n`.
- **Rules only through the engine:** `CityActions` calls the engine rules. Every time step is `Simulator.Advance`.
- **No game numbers in the tool** (`02` rule 8): costs, rates and limits come from the content. The tool's own settings (steps,
  check-in lengths, the grace) are run settings, listed in each summary.

## How to extend
- A new strategy: a `Strategy` subclass (`ChooseResearch`, `Build`), a `StrategyKind` value, a case in `Strategy.Create`, a row in the
  table above, and the strategy theory in `SimulationRunTests` picks it up.
- A new metric: measure it in `RunRecorder`, write it in `SummaryMarkdown` or `Timeline`, and describe it under Output.
- From M2 on, simple market agents (`24` → Balance simulator) *(planned, M2)*.

The scripted Era I tutorial places its first cottage near the starter plot’s southeast corner so the expanded map preserves the opening delivery distances.

## Tests
`tools/BalanceSim.Tests` is in the server's solution, so the fast suite runs it:
`dotnet test server/CityBuilder.slnx --filter "Category!=Integration"`. It covers the check-in patterns, the check-in list, the
timeline rows, every strategy with every default pattern (research starts and coins arrive in the first check-in, the engine rejects no
action), ResearchRush finishing all research, Balanced with a larger purse still earning coins in the first check-in (`ConstructionTests`), the chain read from the real content, merchant orders fulfilled when a Trading Post holds the goods (`OrdersTests`), the command line and its errors, and byte-identical
output for the same arguments, and the scripted first-session scenario (`FirstSessionScenario`, M1-10: `FirstSessionScenarioTests` verifies first reward within 60 s, completion cadence ≤ 90 s in the first 10 minutes, Chapter 1 + first coins within 15 minutes, first Courier Station in early Chapter 2, and a > 15 min research underway at session end).

## Known limitations
- A bottleneck can come from strategy choices such as route lengths. Each run uses the starter city's fixed order seed.
- First coins are measured at the step resolution (10 s while checked in, 60 s away). Research uses exact event seconds. Building
  completions use the timer known at the start of the step, or the end of the step if the timer started during it.
- The Era I plan uses specific building and research ids. It stops expanding after its target upgrades. Later surplus and
  idle workers reflect that choice. It does not model discretionary decorations, alternate layouts or the value of a visit to a player.
- `RepositoryRoot` repeats DocTools' ten lines: the tools share no project.

CR-0024 keeps Trade Charter first for all strategies. The first-session scenario opens its station before committing to longer research, then grows housing and log production.

The logistics strategy plans resident-only manual dispatch and can assign routes to all available couriers.

Last updated: CR-0042-T13

## Tile discovery (CR-0035)

Era I strategies staff the survey office and open farmland from a bridge landing.
