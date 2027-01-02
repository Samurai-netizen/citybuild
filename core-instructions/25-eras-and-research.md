# Eras and Research — the progression system

There are no XP points, player levels or city levels. A city progresses in three ways only:
**research** (the main one), **building levels** and **land**. Research moves the city through **eras**.

## Rules (owner's vision — fixed)
1. The game starts in the Middle Ages.
2. The player chooses a node in the era's research tree, **finances** it, and **waits** a relatively long time.
3. Research invents new building types, makes production more efficient, or extends existing systems.
4. When **every** research node of the current era is complete, the city enters the next era.
5. **New major mechanics arrive only with a new era.** Research inside an era adds only minor ones.

## Major vs minor (how to apply rule 5)

| Major mechanic — era entry only | Minor mechanic — research inside an era |
|---|---|
| A new system with its own rules **and** a new screen or a new kind of player decision | A new building, recipe, item, level cap, efficiency bonus, storage, slot or land |
| Examples: open market, guilds, population needs, expeditions, fuel, power grid, automation | Examples: unlock Sawmill, −20 % labor, +250 storage, +1 builder slot, Land Survey (unlocks the Survey Office) |

When unsure, treat it as major and put it in the next era. The game stays simple early and gets deep later.
**Logistics** (goods kept in building stores, trips, couriers, routes and roads) is a major mechanic in **Era I's base set** (owner,
CR-0008): players have it from the start. Only its minor parts come by research: amount options, walking speed, and faster roads.
The **Chronicle**, **merchant orders with the daily caravan** and **terrain** join Era I's base set the same way (owner, CR-0011, G25–G27).
Move, demolish, decorations, the town name and cancelling research are minor mechanics (G28, G39).

## Era roadmap (proposal — the owner can reorder)

| # | Era | New goods (examples) | Major mechanics added | Target length* |
|---|---|---|---|---|
| I | Early Middle Ages | logs, planks, stone, grain, flour, bread | **Base set:** grid building, production chains, workers, building levels, storage in buildings, builders, research at the science building, **logistics** (trips, couriers and routes, roads), Trading Post (NPC buyers), **the Chronicle**, **merchant orders and the caravan**, **terrain** (M1) | 5–8 days (M1) |
| II | High Middle Ages | iron ore, iron, tools, wool, cloth, ale | **Open market** (player trading) · **Guilds** (co-op groups, shared projects) | 1–2 weeks |
| III | Renaissance & Discovery | glass, paper, dyes, spices, fine clothes | **Population classes & needs** (citizens consume goods to grow) · **Expeditions** (timed voyages for exotic goods) | 2–3 weeks |
| IV | Industrial Age | coal, steel, machine parts, textiles | **Fuel & machines** (optional fuel input speeds buildings up) · **Production lines** (switchable recipes, larger 2×2 factories) | 3–5 weeks |
| V | Age of Electricity | electricity, chemicals, electronics | **Power grid** (coverage areas on the map make placement a puzzle) · **Automation** (managers re-staff buildings and run market orders by rules) | 1–2 months |
| VI | Space Age | alloys, rocket fuel, satellites | **Megaprojects** (multi-week guild/server projects such as a launch site) | endgame |

\*For an engaged player checking in 3–5 times a day. 1.0 should ship with Eras I–III; later eras are major updates.

## Design rules that follow from the vision
- **Old goods stay useful.** Later recipes keep consuming earlier goods (e.g. factories still need planks). This creates
  market demand for goods that newer players make, so they always have something to sell.
- **"Complete everything" must not become a wall.** No single node may take more than about ¼ of the era's target length.
  Total research time is roughly 60–70 % of the target; the rest is coin and material gating.
- **Each era's tree has 3–4 branches** (e.g. Production, Construction, Trade, Civic) so the player chooses an order,
  even though everything is eventually required. Era I has four: Production, Construction, Trade, Logistics (`28`).
- **Research uses assigned workers.** It happens at the **science building** (one per city). Pay the coins and deliver the required goods there. Each worker contributes at the same rate and research pauses at zero workers.
- **Durations grow by era:** I 10 min–8 h (M1, `28`) · II 1–12 h · III 4–24 h · IV 8–48 h · V+ 1–3 days.
- **Slots:** one working research slot at the start. Catalogs with research preparation allow financing and supplying one next
  project while that slot is occupied. The prepared project can depend on the active one and earns work only after it takes the
  working slot. A second working slot from research is reserved for a later era.

## Effect types
| Effect | Example | In M0 |
|---|---|---|
| `UnlockBuilding(type)` | Trade Charter → Trading Post | yes |
| `LaborReduction(type, ‰)` | Sharpened Axes → Woodcutter −200 ‰ | yes |
| `StorageCapBonus(item, +n)` | Storehouses → a higher limit for logs and planks in every building's store | yes |
| `UnlockAmountMode(mode)` | Tally Sticks → any percentage in courier actions (Era I); an Era II node → exact numbers | yes (CR-0008-T1) |
| `WalkSpeedBonus(‰)` | Sturdy Boots → walkers 20 % faster | yes (CR-0008-T1) |
| `MaxLevelBonus(type, +n)` | Timber Framing → Cottage max level 3 | M1 (built in M1-02; JSON `maxLevelBonus`, a type's `baseMaxLevel`) |
| `OpenLand(area)` | Legacy area-based maps open a whole area. Era I uses `UnlockBuilding(survey_station)` for worker-led discovery. | M1 (M1-03, CR-0035) |
| `BuilderSlots(+n)` | Guild of Masons → +1 builder | M1 (built in M1-02; JSON `builderSlotBonus`) |
| `ConstructionCrewLimitBonus(+n)` | Guild of Masons → one more builder per construction site when the catalog enables crews | M1 (defined in CR-0042-T4; applied in T7) |
| `ResearchSlots(+n)` | a later era only (Slots rule above) | later |
| `UnlockRoadKind(kind)` | Bridge Building → bridges over water | M1 (M1-03) |
| `GrantCharter` | Town Charter → Era I is complete | M1 (built in M1-02; JSON `grantCharter`, the snapshot's `chartered`) |
| `UnlockRecipe(type, recipe)` | used once Era IV production lines exist | later |

## Logistics through the eras
Each era moves goods the same way, with more capacity and speed: the same routes, stops and actions, and stamina per vehicle.

| Era | Carriers | Roads | Amounts |
|---|---|---|---|
| I | Couriers on foot (Courier Station); one-time trips by free workers | Dirt path, log road | All, Half, Quarter; any percentage by research |
| II | Carts (planned) | Stone road (planned) | Exact numbers by research |
| III–IV | Wagons (planned) | Paved roads (planned) | — |
| V–VI | Cargo trucks (planned) | — | — |

The courier's stamina replaces a fixed offline production cap (`22`, `24`); later carriers bring their own stamina.

## The end of Era I: the Town Charter (M1)
- **Town Charter** is the last node of Era I's tree: it needs every other node. Its completion ends the Chronicle's last chapter and
  marks the city "chartered" (deterministic, inside `Advance`).
- In a founding catalog, the engine records the Charter's completion second and the player can choose the permanent Town Hall form.
  The same building stays in place. The choice is free and can wait through any upgrade already ordered.
- Until Era II exists, the town keeps running, orders and the caravan go on, and decorations and upgrades stay. The legacy closing
  chapter says Era II is coming (G38). When Era II ships, a chartered city enters it by the transition below.

## Era transition (built when Era II exists)
- It triggers at the exact clock time the era's last research completes (inside `Advance`, so it is deterministic).
- `city.Era` increments, the next tree becomes available, and the era's major mechanics unlock with a short guided intro.
- Existing buildings keep working. New buildings use the new era's look. There are no resets or prestige.
- **Nothing of a later era is usable early** (owner, OD-10): a building type of a later era can't be placed, research of another era can't
  start, and content may use an item only in its own era or a later one. Every new era-related feature gets the same check.
- The player gets a one-time "era charter" grant of goods for the new era, so the first new building isn't a wait. Goods live in
  buildings, so where the grant lands is decided with Era II, like market deliveries (`26`).

## Research UX (see `21-game-vision.md`)
A tree view per era: nodes show cost, duration, effect and status (Locked / Available / In progress / Done).
There is a progress ring in the HUD, and the welcome-back report lists the research that completed, with what it does (built in M0-53).
Built in M0 (M0-52, one row of cards since CR-0007; a branched tree comes with later eras): nodes in prerequisite order, a **Finance** button that is off with its reason, and the rule "complete all to advance" greyed out while no later era exists (`09`, Research screen).
**Cancelling research** (M1, G39): a running research can be cancelled with a confirmation; half its coins come back (rounded down,
through the ledger), and delivered goods stay consumed. A funded prepared project can be cancelled separately. Cancelling its
prerequisite requires confirming both projects and refunds each separately. An independent prepared project takes the slot
at once and keeps its delivered goods.
