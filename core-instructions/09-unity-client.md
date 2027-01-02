# Unity Client

> **Built so far:** every part this file describes for M0 is built and tested: the project, its four assemblies and the `Bootstrap` scene
> (M0-04, M0-05); the network layer, startup, store and prediction, command sender and polling (M0-37 to M0-41); the city world and views,
> build menu, placement and feedback (M0-43 to M0-48); the HUD, building status, inspector, research screen and welcome-back report
> (M0-49 to M0-53); the connection states, logging, client version and mobile layout (M0-55, M0-57 to M0-59); the Era I art (CR-0005) and
> the new UI look (CR-0007); the roads, trips, couriers, routes, deliveries and pause of the logistics rework (CR-0008); Russian-first
> localization, the AR-M1-07 medieval UI skin with Cyrillic display font, and the Settings screen (M1-07); game feel with audio,
> moments, pooled billboard FX, UI motion, haptics, ambient townsfolk/animals/birds, and water shimmer (M1-08), plus a 40-minute town lighting cycle (CR-0026-T1, CR-0031).
> Which type does what: the client module docs (`docs/modules/CityBuilder.Client.*.md`). Still to come: Era I art completion
> (M1-09) and the tutorial (M1-10). A task that builds a part updates this line.

The client renders the latest authoritative snapshot and makes waiting feel alive.
It never decides outcomes.

## Project settings (set once, Day 1 — [MANUAL] where noted)
- Unity **6.3 LTS**, project at `client/CityBuilder/`, Universal 3D template. [MANUAL: create in Unity Hub]
- Asset serialization: **Force Text**; Version control: **Visible Meta Files**. Commit every `.meta`.
- Active Input Handling: Input System (package **1.20.0**, the version the editor bundles: 1.12.0 does not compile on 6000.3, decision 023).
  Scripting backend for device builds: IL2CPP.
- Built-in modules are enabled only when the manifest or a dependency asks for them: the manifest names `com.unity.modules.unitywebrequest`
  (`ApiClient` is built on `UnityWebRequest`). No pre-release or experimental package (decision 025).
- Player → "Allow downloads over HTTP": *Allowed in Development Builds* (needed for `http://localhost`; `InsecureHttpSettingTests`). The client
  checks it too: `ApiClient` refuses an `http://` address unless `GameRoot` allows it for `Debug.isDebugBuild`, so a release build needs https (`07`, M0-60).
- `client/CityBuilder/.gitignore` (inside the Unity folder only — the root must not ignore server
  `.csproj` files): `Library/ Temp/ Logs/ obj/ Build/ Builds/ UserSettings/ *.csproj *.sln *.slnx`.

## AI-friendly Unity rules (Claude cannot use the Editor GUI)
1. **Minimal scenes.** `Bootstrap.unity` is empty: `GameBootstrap` creates the one `GameRoot` GameObject when a scene
   named `Bootstrap` loads (a `GameRoot` already in the scene is kept). Everything else is
   created from code at runtime. Avoid hand-editing scene or prefab YAML.
2. **UI Toolkit** (UXML + USS text files) for all screens and HUD — readable and diffable. The UXML, USS and
   `PanelSettings` that code loads by name live in `Assets/_Project/Resources/UI/` (decision 024).
3. **Art from the Era I models** (CR-0005): FBX files made by `art/blender/` that sit in `Assets/_Project/Art/Resources/Models/` (so a player build has them) and are loaded by name with `Resources.Load` (`Models/era<N>/<typeId>_l<level>`, decision W16), all drawn with one shared URP material. Primitives (`GameObject.CreatePrimitive`) are only the fallback for a level or a type with no model, the hover and selection markers and the tile hints. No prefabs are required for the MVP; if one is needed, create it with an editor script. The UI pictures are 256 px PNG icons in `Assets/_Project/Resources/UI/Icons/` (the only copy; `art/blender/render_ui.py` writes there), found by content id through `UiIcons` (`item_<id>`, `bld_<typeId>`, `res_<id>`, and `workers`, `builders`, `research`; CR-0005-T4); an editor script sets their import settings, and a test fails for an item, building type or research node of the content that has no icon. A view with no picture keeps its text.
4. When a step needs the Editor (creating the project, assigning a scene to Build Settings,
   pressing Play), write exact click-by-click **[MANUAL]** instructions instead of guessing.

## Assemblies (asmdef)

| Assembly | Folder | References |
|---|---|---|
| `CityBuilder.Simulation` | `shared/Simulation/Runtime` (local package, `noEngineReferences: true`) | — |
| `CityBuilder.Client.Core` | `Assets/_Project/Core` | Simulation |
| `CityBuilder.Client.Net` | `Assets/_Project/Net` | Core, Simulation, Newtonsoft |
| `CityBuilder.Client.Presentation` | `Assets/_Project/Presentation` | Core, Net, Simulation, Input System, `Unity.Notifications.Android` (decision 058), `Unity.RenderPipelines.Universal.Runtime` for the sun cookie. UI Toolkit is an engine module and needs no reference. |
| `CityBuilder.Client.Editor` | `Assets/_Project/Editor` (Editor only; the art's import, CR-0005-T2) | — |
| `CityBuilder.Client.Tests.EditMode` / `.PlayMode` | `Assets/_Project/Tests/…` | Core, Net, Presentation, Simulation and the Unity Test Runner. PlayMode also references the Input System, its test framework and `Unity.RenderPipelines.Universal.Runtime` for Mobile URP rendering tests. |

Local package line in `Packages/manifest.json`:
`"com.citybuilder.simulation": "file:../../../shared/Simulation"`

## Runtime structure
- **Composition root:** `GameRoot` builds services by hand (no DI framework, no singletons, no static mutable state) and draws nothing itself: a screen is a component of its own (`ConnectionStatusView`, `BuildMenu`, `PlacementBar`, `ToastHost`).
  `GameBootstrap` (a `sceneLoaded` handler registered before the first scene) creates it when the `Bootstrap` scene loads.
- **Core:** `ClientCityStore` holds the last snapshot + receive time; raises `SnapshotChanged`.
  Ignores snapshots whose `stateVersion` is lower than the current one (out-of-order responses), and the same version with the same or an
  earlier clock (the same city, for example a late replay: taking it would move the display clock back). The snapshot's city never leaves it
  uncopied: readers get `CopyCity()`. `SnapshotMapper.Apply` (Net) is the way from an answer to the store; a refused command never changes it.
- **Display prediction:** `DisplayClock` = `snapshot.clock + whole secondsSinceReceived × rules.timeScale`
  (`timeScale` is 1 except on Development servers using `DevTimeScale`). For counters and
  progress bars, `DisplayCity` runs `Simulator.Advance` on a **copy** of the snapshot, at most once per second and always from the snapshot, so it
  equals one advance of the whole time, as on the server (present, so no stamina is spent). A new snapshot replaces it at once. Views use the `Simulation.Display` helpers (`04` §15) for rates,
  bars and countdowns. Never send predicted values anywhere. In the Editor and development builds, `PredictionWatch` (M0-54) logs a warning at a new snapshot when the display's clock went back or the snapshot differs from the engine run on the one before it (no command on its way), with the cities as JSON (`docs/testing/LOCAL-E2E.md`).
- **Logging (M0-57):** code logs through `ClientLog` (`Core`), never `Debug.Log*` (`LoggingPolicyTests`). `ClientLog.Default` is a `ClientLogger` with the level of
  the build (Debug in the Editor and development builds, Warning in release) over the Unity console; its level and sink cannot be changed, so it
  is not mutable state. A class whose log a test reads (`ApiClient`, `CommandFeedback`) takes an optional `ClientLogger`. `ApiClient` writes one Debug
  line per request (method, path, status, milliseconds), and a Warning with the error code and the server's `traceId` for a request that failed. No line
  holds a token or a request or response body, in any build.
- **Net:** `ApiClient` (`UnityWebRequest` wrapped in a `Task` that continues on the main thread; base URL and timeout from the
  `ApiClientSettings` asset), one method per endpoint of `05`, each returning an `ApiResult<T>`: the DTO or an
  `ApiError { Code, Status, Detail, TraceId, RequestId, RetryAfterSeconds }` parsed from Problem Details. A rule's refusal, a lost
  connection (`CLIENT_NETWORK_ERROR`), a timeout (`CLIENT_TIMEOUT`) and a body that is not the contract's, such as a proxy's 502 page
  (`CLIENT_INVALID_RESPONSE`), are results; only a cancelled token throws (cancel with `destroyCancellationToken`).
- **Start (M0-38):** `GameRoot.Start` runs `StartupFlow`: `AuthService` takes a kept token for the configured dev player or calls the dev
  login, `ContentService` turns `GET /content` into `GameContent` through `GameContentFactory` (so the client trusts no content its own
  engine would refuse), then `GET /city`, whose snapshot goes into the store (`GameRoot` then builds `DisplayCity` and refreshes it in `Update`). The token is in memory; the Editor and development players also keep it in `PlayerPrefs`
  (keys `CityBuilder.DevLogin.*`), never a snapshot or a balance. A kept token the server refuses (`AUTHENTICATION_REQUIRED`) is dropped
  and the flow logs in once more. The illustrated loading screen advances as authentication, content loading and the first snapshot complete. The town becomes visible after setup. Invalid content shows the fatal error screen (`UI/FatalError`). Recoverable failures offer Reconnect on the same illustrated screen. The dev player's name is `devDisplayName` in `ApiClientSettings`.
- **Commands (M0-40):** `CommandSender` (Net) creates the `requestId` once per player intent (`CommandIntent`) and reuses it on every attempt.
  Retries only on network errors, timeouts, 5xx and `CONCURRENCY_CONFLICT`: at most 3 requests, waits 0.5 s then 1 s (`CommandPolicy.Default`
  holds 0.5/1/2; the 2 s would precede a 4th request). Any other 4xx (also `RATE_LIMITED`) is final. On success the snapshot goes to the store
  through `SnapshotMapper.Apply`. A command refused with `AUTHENTICATION_REQUIRED` makes `GameRoot` ask the monitor for a poll at once, whose new login serves the player's next try (M0-54). `Pending` lists the intents on their way (`Waiting`, `Sending`, `Retrying`) for ghosts and disabled buttons;
  a repeat of a pending intent shares its result. `AssignWorkers` targets are coalesced per building: a new target replaces a not-yet-sent one,
  is sent after a 400 ms pause with no newer one, and waits for the building's earlier target to end. `GameRoot` builds the sender once connected.
- **Polling (M0-41):** `GET /city` on start (the start flow's own), on `OnApplicationPause(false)`, after the device's network comes back, and every 120 s in the
  foreground; nothing while paused, one poll at a time (`PollScheduler`). `ConnectionMonitor` (Net) puts each snapshot in the store and holds the
  `ConnectionState` (`Connecting`, `Connected`, `Offline`, `Unauthorized`, `ServerError`, `IncompatibleVersion`): a refused token gets one new login and one
  repeat, then `Unauthorized`, and the answer to that repeat replaces the city whatever its version (it may be a new city, CR-0004); a snapshot of another content version is not applied until `ContentSync` (Net, M0-58) has fetched `GET /content` and found it to be that version: the order is fetch, `ContentReplacing` (`GameRoot` lets go of everything made of the old content), the snapshot goes to the store, `ContentReplaced` (`GameRoot` builds it again on the new content). It is `IncompatibleVersion` only when the content cannot be had or is another version, and so is `UNSUPPORTED_CLIENT_VERSION` (426, `05`); a later poll tries again. The sender's answers go through the same `ContentSync`. Every request sends `X-Client-Version` (`AppInfo.Version`). `GameRoot` ticks it in `Update` and shows the state. A command that ends with no answer or a 5xx (the sender gave up after its repeats) also asks for a poll, so the state turns `Offline` or `ServerError` at once (M0-55). `PollFinished` says when a poll ended.
- **City view (M0-43):** `GameRoot.Awake` creates `CityWorld` first: the one `City Camera` (tag `MainCamera`, solid background, perspective, yaw 45° and pitch 50°) and two directional lights, so the screen is cleared from the first frame. Once connected, `ShowGrid(new CityGrid(rules.GridWidth, rules.GridHeight))` builds the ground (an instance of the `tile_grass` model on every tile, CR-0005-T3) and the controls.
  Grid x is world x, grid y is world z, a tile is 1 unit, the ground is y = 0. A drag (one finger or the left mouse button) pans so the ground point under the pointer stays under it, clamped to the grid; a pinch or the mouse wheel zooms between 3 units and the distance where the whole grid fits; a tap selects the tile (again, or off the grid, clears it); the mouse pointer marks its tile. `TileSelection` is display state only: tile checks are UX hints, the server decides (`UX rules`).
- **The map (M1-03):** `GameRoot` passes the content's map to `ShowGrid(grid, content.Map)`. `GroundTiles` builds each tile from its terrain (`GroundLooks`: grass keeps the 8 weighted variants; forest, rock and soil pick 1 of 3 models and water 1 of 2 by the tile's fixed hash; soil and water turn only by half turns); without models, a flat tile in the terrain's tint. A bridge (road kind `bridge`, on water) is the `road_bridge` model as the water tile's `Bridge` child, turned across the river. `MistView` checks the open mask from `CityQueries.IsLandOpen` on each snapshot (CR-0018-T1).
  Survey stakes mark adjacent closed tiles. Three translucent veils and irregular bank positions thicken over distance.
  From the fourth row `GroundTiles` hides terrain. `CloudHorizon` repeats a combined mesh outside the map without adding playable tiles. An opaque base keeps the ground covered while the low banks overlap more with distance. Some crowns breathe and
  loose wisps drift. Ordinary snapshots keep their phase. The old frontier starts a 1.5 s reveal wave on discovery. Only a new
  mask updates `CityCameraModel.SetLimits(CameraLimits.Of(city, content))`. The first city frames the land and later surveys widen limits.
  The ground keeps its natural colour under the veil. Closed plots give only a survey message in placement and road previews.
  Open land uses site, terrain, occupancy and bridge rules as before. Bridges have one level. Stuck walkers stand where they wait (courier `Blocked`, trip legs `BlockedAtSource`/`BlockedAtTarget`), and the inspector says "Stuck: no path". Visual checks are in `client/README.md` under Look at the map.
- **Building views (M0-44, CR-0005-T3):** `CityView` (under `CityWorld`) reconciles one `BuildingView` per building of `DisplayCity.Current` by building id: a new id gets a view, a changed one is updated in place, a missing one is destroyed; `GameRoot` calls `CityWorld.ShowCity` on every `DisplayCity.Changed` (once a second), and a call where nothing changed allocates nothing. The look comes from `BuildingLooks` by `(typeId, city era, level)`: the model `Models/era<N>/<typeId>_l<level>` (a later era without art of its own keeps the latest earlier era's model); while the building is `Constructing` or `Upgrading` the `construction_site` model of the era instead, so nothing finished shows before the server says so (an upgrade shows the site, then the next level). A level with no model falls back to the type's primitive look of M0-44 (20 % taller per level; a low foundation while constructing, only if there is no site model), and a type nobody knows is a grey box, never an exception. A model is never stretched; models share the art's one material (no copy per building; the stalled look is a per-renderer property block, M0-50). The view finds `Anchor_Status`, `Anchor_Door`, `Anchor_Smoke`, `Anchor_Stockpile` and `Wheel` by name once when it builds the body (null when a model has none); only `Anchor_Status` is used so far (the status below) and nothing turns the wheel. A unit test fails when a building type of the content has no model for a level it can reach or a model lacks `Anchor_Status` / `Anchor_Door`. Views have no colliders and never call the server.
- **Building status (M0-50):** given the content, `CityView.Show` also draws each building's status. `BuildingStatusModel.Describe` works out a `BuildingStatus` from the displayed city with the engine's helpers: the ring is `Constructing`, `Upgrading` or `Producing` with `ProgressDisplay.ProgressPermille` at `city.Clock` (the `DisplayClock`'s second, since `DisplayCity` advanced the city to it); the bubble is `NoWorkers`, `MissingInput` or `StorageFull` with its item, from `StallReason` (a cottage's `NoRecipe` is no bubble, and a type the content does not know has none); the pips are the assigned workers, at most 6 (`BuildingStatus.MaxPips`, a layout limit, not a game number). `BuildingStatusView` (a child object `Status` of the building's view, made the first time there is something to show, so a cottage has none) draws it at the model's `Anchor_Status` and turns it to the camera: a ring of 32 steps (a shared mesh per step, so a new progress swaps a reference; a dark track, filled clockwise from the top: yellow while built, blue while upgraded, green while producing), a bubble (a rim of amber, red or blue, the picture of the workers or of the item from `UiIcons`, and a strike across the picture of a missing input) and a centred row of pips below. It draws only what differs from the last call, once a second with `DisplayCity.Changed`, and allocates nothing then (`StallReason` makes one small object per stalled building per second inside the engine). The pictures are made once by `StatusArt` and drawn with the pipeline's default sprite material (no shader is looked up by name). A stalled building (one with a bubble) also looks slightly washed out: `StalledTint` writes a property block on each renderer of its body (the base colour times 0.65 and a grey emission, a lerp toward grey), and removes it when the building runs again; the art's shared material is not copied, and has `_EMISSION` on with an invisible emission for this. The scaffold while constructing is the construction-site model (above). Display only: nothing here decides or sends anything.
- **Building inspector (M0-51):** a tap on a tile with a building opens the inspector (`BuildingInspector`, its own `UIDocument`, sort order 0.8; layout `UI/Inspector`) at the right under the HUD, while the placement flow is `Idle` (a card picked in the menu keeps the ground to the placement). `BuildingInspectorModel.Create` words the building from the content and the displayed city once a second: name, `Level 1 of 2`, the status (the engine's `StallReason` in words: `Waiting for Logs`, `Producing`, `No workers assigned`, …), the time to the next event (`ProgressDisplay.SecondsUntilNextEvent`), the recipe and the per-hour rates at the assigned workers (`ProductionDisplay.PerHour`, research included), the **worker stepper** and the upgrade section. The stepper shows `3 / 3`, − is off at 0, + is off at the level's maximum and when the free workers do not cover one more (the target already on its way counts against them), each with a note; the rates at the pending value show as `With 2 workers: …`. Upgrade shows the next level's cost, time and gain (`Max workers 3 → 6`) and, when it is off, the first reason in the server's order (busy, highest level, no free builder, `Not enough <items>`). **The pending state is the sender's:** `InspectorPending.From` reads the newest `AssignWorkers` target and any `UpgradeBuilding` of the building from `CommandSender.Pending`, so the stepper shows the target at once, the model switches a button off while its intent is on its way (a double tap cannot submit twice) and the value falls back to the server's by itself when the command ends. `InspectorFlow` sends `AssignWorkers(id, shown target ± 1)` (an absolute target; the sender coalesces rapid taps and sends after 400 ms) and `UpgradeBuilding(id)`; the answer is the snapshot in the store and a toast from `CommandFeedback`. Nothing is subtracted or changed before the server answers; every disabled state is a hint and the server checks again. A press over the panel is the UI's (`IsOverUi`). The inspector is a member of the menu group: opening the build menu's sheet closes it, and opening it (tapping a building) closes the sheet. Display only.
- **Research screen (M0-52):** the research block in the HUD masthead opens `ResearchScreen` (its own `UIDocument`, sort order 0.9; layouts `UI/Research` and `UI/ResearchNode`), a panel over the city with the era header (`Early Middle Ages — 1 / 4 researched`, the nodes researched out of all nodes of the city's era), the rule `Complete all to advance` (greyed out while the content has no later era, as in M0) and the era's nodes as **one row of cards** (for the MVP; `ResearchScreen`, CR-0007) that scrolls sideways only; a panel lower than a card scales the row down until it fits (`ScaleToFit`, OD-17, M0-59): each card, from the top, has the name, the big picture (about 56 % of the card), the text lines (the effect, the status, the reason the node cannot be financed) and, as two chips over the picture, the time (top left) and the cost (bottom). **The whole card is the Finance button**: the `research-node-finance` Button is laid over it, invisible, so the card is the touch target; a card that can be financed has a green border and is off, with its reason in the note, when it cannot. The header's X is hidden; the Close button under the panel closes it. The model still gives each node a depth (`ResearchNodeModel.Column`: 0 for no prerequisite in the era, else one more than its deepest prerequisite), so the list has prerequisites first and a later tree of branches can use it (`ResearchScreenModel`, in the content's order inside a column). Each node (`ResearchNodeModel`) shows its picture (`UiIcons.ForResearch`), name, effect in words from the effect type and the content's names (`Unlocks Trading Post`, `Woodcutter's Hut: −20% labor`, `+250 Logs storage`), cost (`Cost: 300 Coins, 50 Logs`), duration (`Takes 45m`) and its status derived from the displayed city: **Locked** (`Requires: Sharpened Axes`, the missing prerequisites), **Available** (`Ready to research`), **In progress** (a ring from `ProgressDisplay.ResearchProgressPermille` and `In progress · 22m 30s left`) or **Done** (`Researched`). **Finance** is shown on a locked or available node and is off with one reason in the server's order (`CityRules.StartResearch`): `Another research is running`, then `Requires: …`, then `Not enough Coins`; it is a hint, the server checks again. Pressing it gives the sender `StartResearch(id)` (`ResearchFlow`); a start on its way (`ResearchPending`, read from `CommandSender.Pending`) shows `Starting research…` on that node and switches every button off, so a double tap cannot submit twice; nothing is subtracted before the server answers, and the result is a toast from `CommandFeedback`. The screen is a member of the menu group. Display only.
- **Scriptorium staffing (CR-0038):** the inspector uses the existing worker stepper and upgrade panel. The research screen and HUD
  show worker-based progress with a current completion estimate. At zero workers, they retain the progress and show that the
  research needs workers. The Trade Charter tutorial points to the Scriptorium inspector when that research is paused.
- **Welcome-back report (M0-53):** every snapshot the city store takes is looked at once (`WelcomeBackFlow`: the poll's, a command's and the first `GET /city`'s, which the startup stored before any view existed). When its `settlement` (`SettlementSummary` on the `CitySnapshot`, mapped by `SnapshotMapper`) covers **300 real seconds or more** (`WelcomeBackModel.ThresholdSeconds` × `rules.timeScale`, because a settlement counts city seconds, M0-54; a routine poll settles about 120 s, so it never qualifies), a modal panel (`WelcomeBackPanel`, its own `UIDocument`, sort order 2.5, layout `UI/WelcomeBack`: a full-screen scrim that takes the pointer and a card) shows `While you were away (7 h 12 m)` and, for what is not empty: **Produced** and **Used** with one line per item (`960 Logs`), **Buildings** (`Sawmill built`, `Woodcutter's Hut upgraded to level 2`, the same sentence counted: `Cottage built ×3`; a construction completes at level 1 and an upgrade at level 2 or more, which the snapshot's city shows) and **Research** (`Sharpened Axes — Woodcutter's Hut: −20% labor`, the effect words shared with the research screen: `ResearchEffectText`). (The production-cap note went with the cap, CR-0008-T1 part H; the couriers' lines are T2 part E's.) When nothing happened the card says `Nothing was produced or finished.`. **Return to town** sends the courier re-energize command and dismisses the report after server confirmation. Opening the report closes existing town menus. The modal stays open during a failed attempt and offers the same action for retry.
- **Build menu (M0-45):** `BuildMenu` (a `UIDocument` of its own, made by `GameRoot` once connected; layouts `UI/BuildMenu` and `UI/BuildCard`) shows one card per building type of the content, with the type's icon (`bld_<typeId>`, set once when the card is made). `BuildCardModel` holds a card's words: name, `Cost: 150 Coins, 30 Logs`, `Build time: 2m` (`DurationText`), `Max workers: 3`, the recipe `2 Logs → 1 Planks · 60/h at 3 workers` (the rate is `ProductionDisplay.PerHour`, so research shows in it), the lock `Requires: Trade Charter` (a locked card is disabled and cannot be selected) and one hint (`All builders are busy`, then `Not enough <items>`; the server's order). `BuildMenuModel.Update` follows `DisplayCity.Current` once a second; hints never stop a selection, the server decides. `TryToggle` selects a card (a second tap clears it); placing is M0-46. A press over the menu belongs to the UI: `CityWorld.IsPointerOverUi` (set to `BuildMenu.IsOverUi`, which asks the panel) keeps it from panning, tapping or hovering the ground. The menu's root is padded by `Screen.safeArea` (`SafeAreaInsets`). How to add a screen: `docs/how-to/add-ui-screen.md`.
- **Feedback (M0-47):** every command result is shown as a toast, from one place. `CommandSender.Completed` fires once for each intent that ended with the server's answer or an error (not for a replaced worker target); `CommandFeedback` listens to it and adds a toast to the `ToastQueue`, which `ToastHost` draws stacked at the bottom left, above the status label and the buttons (its own `UIDocument`, sort order 3, no label takes the pointer). A success says what started ("Construction started", "Upgrade started", "Workers updated", "Research started"); a failure says the sentence `FeedbackMessages` has for its error code ("All builders are busy", "Research needed first", "Not enough free workers. Build more housing"), a lost connection or a timeout says to check the network and try again, a rate limit names the wait the server gave. **A test fails when a code of `ApiErrorCodes` has no sentence** (it lists the constants by reflection), and `ClientErrorCodesTests` holds `ApiErrorCodes` to the table of `05`. No sentence holds a game number or a content name. The code, status and trace id of a failure go to the log as a warning, never to the screen; a stack never does. At most three toasts show at once, an error stays 5 s, a success 2.5 s, and the same words shown again renew the toast instead of stacking. A screen that sends a command needs no toast code of its own; one that needs a sentence for a new command adds it to `FeedbackMessages.ForSuccess`.
- **HUD (M0-49):** `HudView` (its own `UIDocument`, sort order 0.5, so the menu, the bar and the toasts draw over it; layouts `UI/Hud` and `UI/HudChip`) shows the top of the screen from `HudModel`, which follows `DisplayCity.Current` and the monitor's `ConnectionState` once a second and raises `Changed` only when a value differs. One `ItemChipModel` per item of the city's era or an earlier one, in the content's order: the item's icon (`UiIcons.ForItem`; the item's first letter only when there is no picture), the city's total (`CityQueries.Total`: every store, every load, the purse for coins; CR-0008-T1 part E; limits are per store since
CR-0008, so the chip shows no cap and is never full until CR-0008-T2 shows the stores) and the net rate per hour from `ProductionDisplay.NetPerHour` worded by `PerHourText` (`+60/h`, `−30/h`, `0/h`; one tenth when not whole, rounded toward zero). The masthead shows the town, the passive next-event strip (`hud-next`, CR-0021-T1, hidden when empty), workers free / provided, builders busy / slots, resting couriers and current research with its timer and progress bar. About this town shows the era, connection and full town details. The HUD ignores pointers. The controls beside it live in a separate document.
- **Notifications and HUD "next" strip (M1-11):** `Presentation/Notifications/` predicts upcoming events (`ResearchDone`, `ConstructionDone`, `CouriersResting`, `CaravanArrived`, first-time `StoreFull`) purely from the authoritative snapshot (`NotificationPlanner`, `NotificationScheduleState`), merges events within the merge window at the latest event's time, defers quiet-hours events to `QuietEndHour:00`, enforces the daily cap, and filters by `SettingsModel` toggles. `NotificationCoordinator` schedules on `OnApplicationPause(true)` and clears + routes tapped intent payloads (`Research`, `Building`, `Couriers`, `Orders`) on `OnApplicationPause(false)` and cold start through `ILocalNotificationPlatform` (`AndroidLocalNotificationPlatform` backed by `com.unity.mobile.notifications` `2.5.0` with three channels and Android 13 `POST_NOTIFICATIONS` permission; `NullLocalNotificationPlatform` in Editor/non-Android). `NextEventStripModel` formats the earliest upcoming event from the same planner into `HudModel.NextEventText` (`hud-next`, passive, hidden when empty), updating with `DisplayCity`.
- **Connection states (M0-55, CR-0030):** `ConnectionBanner` uses one full-screen illustration for loading, `Offline`, `ServerError` and `Unauthorized`. It crops the delivered artwork to the viewport and places the status, progress and recovery action in the upper-left safe area with a small left gutter. «Погост» is centered above the action, which stays in place while pressed. The app version sits at the lower-left safe-area edge. Reconnect (or Sign in again after a refused login) uses the existing startup or monitor retry, shows progress in the fixed-size recovery panel while pending. The action stays in place and is disabled until a failed attempt makes it available again. A successful monitor poll applies the server snapshot before bringing back the town. Device-reported network loss opens the screen immediately. A restored network requests an authoritative poll. `IncompatibleVersion` keeps its full-screen update dialog and store action.
  The screen takes every pointer. The world cancels active presses and suppresses town gestures until the monitor is connected. `CommandAvailability.For(state)` gates game actions in the views. The command sender also refuses new gameplay intents before queuing them while disconnected. Display prediction works on a copy of the last snapshot. The server remains the authority for city changes, and commands already in flight keep their request IDs on retry.
- **Placement (M0-46):** a card picked in the menu starts `PlacementFlow` (`PlacementFlowModel`: `Idle` → `PickingTile` → `Confirming` → `Sending`) and closes the sheet; the ground paints every tile green (free) or red (occupied) from the displayed city (M1-03: grey where the type can never stand, and closed land under its mist; see The map) (`GroundTiles.ShowHints`; a red tile can be tapped, and the bar says "This tile is occupied", but **Place** stays dimmed and nothing is sent for it; the server still checks every command); a tap picks the tile, and the `PlacementBar` (bottom right, its own `UIDocument`) asks "Build Cottage at (3, 4)?" with **Place** and **Cancel**. **Place** gives `CommandSender.SendAsync` a `PlaceBuilding` intent; while the request is open (retries included) `PlacementGhosts` draws a translucent copy of the type on the tile for every `PlaceBuilding` in `CommandSender.Pending`, and nothing else changes: no coins subtracted, no building. A success puts the real building on screen from the new snapshot, removes the ghost in the same call and ends the flow; a refusal removes the ghost, shows its human message (`FeedbackMessages`, M0-47; never the code) in the bar, keeps the card and drops the tile. **Cancel**, or tapping the card again, ends the flow at any step before **Place**; a sent command cannot be cancelled. While one is on its way the picks are frozen.
- **The start (`StartupFlow`):** a kept token refused by `GET /content` or by `GET /city` gets one new login and one repeat; a refusal after a fresh login is a failure.
- **The wire:** no redirect is followed, because the API never sends one and the bearer token must go to no one else (CR-0004).

Tile markers, placement hints and cloud floors use the packaged `Resources/CityOverlay.shader` pass.
The cloud fringe blends with the land without writing depth. Solid markers and deep cover write depth.

## Town book (CR-0015 and CR-0016)

The leather extends to all three screen edges. Both rows stay inside the safe area with extra corner padding.
Mobile panels recheck the safe area after a half-turn even when the dimensions stay the same.
About and Settings share the research row. The masthead and inventory use 21.6-unit icon boxes in both layouts. Each resource shows the amount above its smaller hourly rate. Long values scale to fit their own line (CR-0029).
The HUD occupies 64 units, or 96 below 680 usable units of width, with a further 12 units before a menu.
All eight goods stay in one row. The UI uses PT Serif Regular for copy and Bold for emphasis and figures.
The i button left of Settings opens About this town. It shares the Settings menu slot and follows the same
displayed city as the HUD. Successful connections clear the startup label, including after reconnect.
Every menu has an X outside the scroll area. For tools it cancels. Required recovery screens keep their
recovery controls. Orders hides all three dock buttons while open. The kit draws the sewn cover, worn paper
and grain on the coloured controls at runtime.

Build, Research and Orders use two vertical panes. The catalogue sits above the detail in portrait and beside it
in landscape. Browsing changes only the selected entry. Placement, funding and fulfilment each have a separate
button. The shared kit uses square controls, ruled paper and a brass corner on the current line. The original
skin sprites remain in the project. See `docs/how-to/ui-kit.md` for the register pattern.

## M0 screens (UI Toolkit)
HUD (item chips with city total/net rate per hour, workers free/total, builders, research with its gold progress bar (a ring until CR-0014-T2), era in About this town, built, M0-49) ·
build menu (locked cards name the research that unlocks them; built, M0-45) · building inspector (recipe card, **worker
stepper − / +** with a live rate preview, upgrade section; built, M0-51) · research screen (Era I tree: nodes with cost,
time, effect, status; finance button; built, M0-52) · welcome-back report (built, M0-53) · toasts (built, M0-47). Market and guild screens come in M2.

## Logistics screens and flows (CR-0008, built in CR-0008-T2 and T3)
CR-0008-T1 part E kept the client compiling and its tests green on the new answers: the DTOs and mappers read the purse, totals, stores,
needs, projects, a waiting research and trips into the engine's city; the HUD chips show city totals; the build card, the inspector's
upgrade and the research node judge only the coins (goods are delivered later); a waiting research reads "Waiting for goods"; the six new
error codes have their messages; and the courier station, the scriptorium and the warehouse have models and icons. The screens below are
T2's.
Every screen follows the rules below (one scroll direction at most, the rest scaled to fit, OD-17; phones from the iPhone XR on, OD-18), and
a menu joins the `MenuGroup` (OD-16). Display only: the client runs the shared engine on its copy (`DisplayCity`, with no absence start: an
open game is present) and sends intent; the server decides.
- **HUD and inspector (T2 part A, built):** the HUD chips show each item's **city total** (`totals`) and the purse; the inspector shows the
  building's **store** (each good as amount / limit) next to its stall reason, and what a construction site, a waiting upgrade or the science
  building with a waiting research still needs. The research screen shows a research waiting for goods at the science building, and its start
  button is off with its reason (`Requires: Scriptorium`) until a science building stands.
- **Local upgrade stock (CR-0039):** the inspector shows **Use local stock** beside the remaining requirements when the building has at least one of the goods its upgrade is waiting for. The server response refreshes the store and either the remaining requirements or the upgrade timer.
- **Trip flow (T2 part A, built):** from the inspector (`Send trip`), pick the target on the map (a building or a project), the good and All,
  Half or Quarter (a percentage once researched); the path is drawn by the shared engine (`04` §17, `GroundTiles.ShowPath`); the button is off
  with its reason (no free resident, nothing to carry, nothing needed there). A resident shuttles the selected quantity in the shown loads.
  The source shows the active leg and countdown. The destination shows total incoming units by source and item, including outstanding
  resident loads, saved courier jobs and cargo committed to a courier's next route stop.
- **Placement marks (CR-0031):** corner strokes mark free tiles and crosses mark blocked or occupied tiles. The original ground materials
  remain visible. Closed terrain and the fog fringe hide placement strokes. Tapping a blocked tile keeps the localized refusal in the bar.
- **Road mode (T2 part B, built):** from the build menu (`build-roads`) or by tapping a road tile, select empty tiles to place roads (`place-roads`) or existing road tiles to upgrade (`upgrade-roads`) or remove (`remove-roads`), with total coin cost, speed (`2.5s / tile` → `1.5s / tile`) and the disable reason in `RoadRules` order (`RoadFlowModel`, `RoadBar`, `RoadFlow`). The ground draws roads by level using `RoadArms` (`GroundTiles.ShowRoads`), and `PlacementFlowModel` marks road tiles occupied. Picked new roads show as the real level 1 road at 75 % transparency, over the grass (`GroundTiles.ShowRoadPreview`, CR-0008-T3).
- **Courier station and route editor (T2 part C, built; T3):** the station's inspector lists its couriers (the worker stepper sets how many),
  each one's state, stamina, route summary and current cargo, its delivery lines with **Cancel** and **Cancel all** (T3), and an **Edit routes** button, off
  with a note until a Scriptorium is built (T3, amendment 1). The route editor (a menu; a compact panel at the lower left in landscape, at
  most 50 % wide, and a sheet at most 55 % high in portrait, so the map stays tappable; its stops a vertical list with Up and Down) adds stops by tapping buildings, gives each stop take
  and put actions (good and amount: presets; a percentage once researched; exact shown locked with the research that unlocks it), reorders
  and removes stops, draws the path and each walk's time, and sends `set-route`. A long route scrolls in one direction only.
- **Building menu (T3):** the inspector is centred and larger (94 % wide, at most 1080, work, stock, couriers and investment as applicable in landscape, one in portrait, its body
  a vertical scroll), and the dock's Build button is hidden while it or the route editor is open (`UiRoot.HideInDock`). A
  producer or a courier station has **Pause** / **Resume** (`set-paused`, amendment 2) with a note: `Stops after this batch`, or for a
  station `Couriers home in 0:42` until `All couriers are home`; a paused building shows the grey `Paused` bubble.
- **Store gauge (T3):** while a building is idle or producing and its fullest good is above 75 % of its limit, the work strip gives way to a
  segmented gauge (10 marks, amber, red at the limit, with the item beside the strip).
- **Walkers (T2 part D):** couriers and trip workers walk tile centre to tile centre with 90° turns, using the shared step weights, from the
  snapshot's walk (`departedAt`, `arrivesAt`) and the path the shared engine computes on the current map (a map change after the walk
  started may draw a different path that still ends on time). When a reload cannot reconstruct a path after a bridge removal, the display
  holds the walker at the recorded departure until the server updates the leg. Resting couriers stand at their station; a load shows on the walker's back.
  Pooled views, no allocations per frame when nothing changes. **Built (CP-D):** `CityWalkers` / `WalkerView` / `WalkPath` / `WalkPlanner`
  under `CityWorld`; the display time is `DisplayClock.PreciseNow`.
- **Welcome back (T2 part E):** the report shows time away, courier working time and fatigue, moved and delivered goods, production,
  consumption, and completed buildings and research. **Return to town** uses `reenergize-couriers` for every report. The HUD and
  station inspector still show resting couriers during play, and the station retains its manual re-energize action.

## The Chronicle (M1-04)
The goal tracker under the HUD (the first unfinished goal of the open chapter, its progress, a badge with the rewards ready) is the button that
opens the Chronicle. The tracker matches the Build button's width and height in each layout (CR-0029). The Chronicle is a sheet of the chapters (locked ones greyed) with one card per goal and **Claim** on a completed goal whose reward waits.
If the predicted city reaches an open construction, research or production goal, the foreground client requests a city refresh. One request covers all goals detected from that snapshot. It shows the server's numbers as sent (`ChronicleSnapshot`, never predicted), is one more member of the menu group, and scrolls vertically
only. The claim moment (effect, sound) runs once per goal the server shows claimed, through hooks that are placeholders until M1-08. The
welcome-back report lists the goals completed while away. Placeholder look (flat cards) until AR-M1-04.

## Order board (M1-05)
The **Orders** button at the bottom right (a badge counts the cards a Trading Post can pay now) and a finished Trading Post's **Order board**
button open one sheet: a card per slot (merchant portrait or initials, goods `held / asked`, price, decoration) with **Fulfil** and
**Dismiss**, an empty slot's countdown, and the caravan's card (no Dismiss) with the next caravan's countdown. Opened from the inspector, the
cards are compared with that Trading Post. A short good has **Send**, which opens the trip flow from the building holding the most of it,
ready to confirm. The board shows the server's orders as sent; the client never generates one. While a caravan is in town its two wagons
(AR-M1-05) stand beside the Trading Post. One more member of the menu group. The register pairs each merchant with price or refill time. The badge counts ready orders. A note of a command on its way is grey, a warning red.

The Trading Post inspector places the **Sell immediately** and **Stockpile** choices beside its stock (CR-0028). It shows the
server-confirmed mode, disables the choices while a change is pending, and explains that every ordinary sale in Stockpile mode
needs full plank stock. The input stock is shown against the effective capacity. The order board offers manual fulfilment while the post is paused. When the display clock reaches a known refill deadline, the client requests the new board.

## Discovery queue (CR-0035)

The Survey Office inspector shows staffing, queue capacity, active tile progress and the queued order. Edit mode pins the office while taps on the city map add tiles. The player can move tiles earlier, remove them or discard the draft. The server accepts a complete ordered queue. Individual discoveries use the existing mist and path refresh.

## Town management (M1-06)
The inspector offers **Move** for finished buildings and **Demolish** for buildings and construction sites. Move closes the inspector
and starts the placement bar in move mode: the allowed tiles from the engine's rules, the cost line **Free**, **Move here**. Demolish opens
the town dialog with the refund (content `demolishRefundPermille`) and the goods that would be lost, or why it can't go (the Town Hall is
`demolishable: false`). The build sheet's **Decorations** swaps the cards for one card per decoration the town has (to place against
placed, AR-M1-06 pictures); a card starts the placement's decoration mode, and a tap on a placed decoration offers to put it away. The
HUD shows the town's name (else the content's default); the build sheet's **Rename town** opens the name field, whose note gives the
broken rule as the player types (the shared `TownNameRules`). The research screen has **Cancel research** with its refund. Placed
decorations stand on the map as the AR-M1-06 models. All texts come from view-models over the displayed city; nothing is predicted.

## Game feel (M1-08)
- **Audio (`Presentation/Audio/`):** `com.unity.modules.audio` (`1.0.0`, decision 056) powers `AudioService` (music, ambience, pooled SFX capped at `AudioConfig.MaxVoices`), driven by `AudioController`, `SoundMap`, `AudioEventBridge`, `UiAudioHooks`, `AudioClaimHooks`, and `ProductionAudioEmitter`. Music switches across `day` / `evening` / `night` using local device time without restarting when opening menus. Settings adds Music/Sound mute toggles. All 52 `AR-M1-08` clips are accepted (`Era_I_Unity_Audio_v2.zip`, 26.17 MB disk ≤ 30 MB per decision 057, 9.25 MB SFX PCM16 RAM ≤ 16 MB; missing clips log once and play silence).
- **Moments and effects (`Presentation/Moments/`):** `MomentQueue` and `MomentDetector` queue one non-overlapping moment per finished event (collapsing welcome-back settlements with multiple completions into one summary) with an input-block cap from `MomentConfig`. Includes `MomentBannerView`, `FlyToHudView`, `CounterTicker` (enabled in `GameRoot` behind `HudView.AnimateCounters`), `ConstructionRiseMotion`, zero-alloc pooled `BillboardFxPool` over the 6 accepted `Fx/*.png` textures (no `com.unity.modules.particlesystem`), `UiMotionHooks` + `Common.uss` press/open transitions, and `HapticsController` behind the Settings haptics toggle, which starts off for a fresh preference store. Android uses the device vibrator service, with the older API and Unity fallback where needed.
- **Life (`Presentation/Life/`):** `AmbientLifeView` spawns pooled townsfolk, animals (the 5 accepted `AR-M1-08` FBX models in `Models/common/` with `MotionRig` walk cycles, ≤ 600 tris each), and lightweight circling birds, strictly capped by `LifeConfig.MaxAmbientFigures` and `FrameBudgetGovernor` (30 fps hysteresis). `WaterAndBreezeLifeView` animates pooled river glints and periodic drifting leaves; `SmokePuffs` adds gentle breeze sway.

- **Town lighting (CR-0026-T1):** `DayNightLightCycle` starts the view at midday, evaluates `DayNightLightModel` from Unity's elapsed real time, and applies 28 minutes of daylight and 12 minutes of night per 40-minute rotation. Warm sun and cool moon travel on opposing paths with gradual horizon fades and a three-color ambient fill. The above-horizon source holds URP's main shadow map. Both render profiles support per-pixel local lights and render main-light shadows out to 96 world units. The cycle lives in Presentation (`LifeArchitectureTests`).

- **Drifting cloud shadows (CR-0027-T1).** `DayNightLightCycle` updates a world-space mask for the sun across the full grid on the existing lighting tick. The directional cookie shades sunlit terrain and roofs. It fades with sun elevation and leaves moonlight, ambient fill, local lights and the border mist independent.

- **Continuous town animation (M1-08a):** When the displayed city refreshes, matching placements keep their motion and orbit. A lower frame budget pauses excess figures for reuse. Ground figures turn before walking and ease into stops. Birds alternate flapping and gliding on overlapping ellipses across the map. Opposite quarters fill first. Each path scales to the nearest edges and retains its phase across updates. River highlights vary smoothly, leaves drift longer, and smoke shrinks before each cycle restarts.

## Tutorial and the first session (M1-10)

The first-run card highlights Next, then the name field until a valid new name enables confirmation.
The first-run name field owns one draft per session. A city refresh keeps the current text and validation,
including a deliberately cleared field. Only a valid, changed name can be submitted from the naming card.
- **Guide (M1-10, CR-0041-T1):** `TutorialGuideModel` selects the goal from the accepted city and Chronicle snapshot and `SettingsModel.TutorialSkipped`. There is no separate saved step. The final claim remains available after Chapter 2 opens, until all ready Chapter 1 rewards are claimed. `GameRoot.Tutorial` pairs the goal with existing controls or a visible map tile. `TutorialOverlay` shows a pass-through outline on phone and desktop and a desktop glove for town and map targets when space permits. Compact controls use the outline alone so the glove cannot cover adjacent labels. Waits, covered controls and targets outside the viewport use text. The popup dismisses the current instruction and uses the [character authoring workflow](../docs/how-to/add-character-guide.md).
- **Stall explainer and empty states:** `StallExplainerModel` explains every `StallKind` inside `BuildingInspector` with a one-tap fix button (assign worker, open Build menu, send delivery, or resume). `EmptyStates` supplies localized empty-state sentences across screens. Settings adds a persistent "Skip tutorial" toggle.
- **First run and welcome-back:** `FirstRunFlowModel` + `FirstRunOverlay` present the 3 opening premise cards (`premise_1..3`) and name-your-town dialog for fresh Era I towns only (returning accounts never see it), plus a one-time notification-permission pre-prompt (`NotificationPromptModel`, `INotificationPermissionPrompt`) when the first long research (> 15 min) starts (native OS permission wired in M1-11). `WelcomeBackPanel` adds Brother Ambrose's portrait and summary line on the UI kit parchment look.

## UX rules
- **Primary phone reference (decision 060).** Start mobile UI layout and visual checks with a 20:9 phone in landscape (2400 × 1080 reference). Verify both landscape rotations and retain the existing 19.5:9 and portrait checks where applicable.
- **Equal bounds across languages (CR-0031).** Main sheets take the space available inside the safe area. The town decision and return
  dialogs use a shared height and scroll their content. Longer labels wrap inside the same card.
- **Town sheets (CR-0034).** Info, Settings, Research, Chronicle, Build, Orders and building inspectors fill the safe area below the
  resource panel with an eight-unit gutter. Construction and merchant shortcuts hide while a town menu is open. Route editing
  retains its side panel so the player can pick stops on the map. The connection screen covers the information and settings controls.
- **One menu at a time (owner directive OD-16, `15`).** The screens the player opens and closes (the build menu's sheet, the building inspector, the research screen, the Chronicle, the order board, settings, and every later one) are one `MenuGroup`: when one opens, the others close. A menu joins the group in `GameRoot` with the action that closes it, and tells the group when it goes from closed to open (an `Opened` event). Its close action must be safe when the menu is already closed, and must not drop state that belongs to another flow (the inspector closes by dropping the tile only while it is shown, because the placement flow owns the tile while it runs). The placement bar and the toasts are not menus: they belong to a flow or to a result.
- No optimistic economy: never subtract resources, change worker counts or spawn a finished building
  before the server confirms. A "pending" ghost or a pending stepper value is fine.
- The worker stepper sends the **absolute** target count after a short debounce (~400 ms), so rapid taps
  become one command.
- Client-side checks (tile occupied, obviously unaffordable, no free workers, research locked) are
  **UX hints only**; the server re-checks.
- Every error code maps to a human message (`FeedbackMessages`, M0-47; a test fails for a code without one). Nothing is shown only in logs, and no code, server text or stack is shown to the player.
- **Touch targets (CR-0014): 40 dp for a standard button (`--touch`), 32 dp for a compact one inside a card or a row (`--touch-sm`, `btn--sm`, `btn--round`), 48 dp for the one main action of a dialog or a screen (`--touch-lg`, `btn--lg`); nothing tappable is smaller than 32, and two sit at least 8 apart** (decision 055, which replaced the 48 of decision 048). Every screen pads its UI root by `Screen.safeArea` (`UiRoot.PadBySafeArea`). **One panel unit is about one dp on a phone:** `UI/PanelSettings` scales with the screen in Expand mode from 400 × 400 (M0-59; CR-0007 matched the height at 880 × 400, landscape only), so the short side is 400 units in either turn, a phone from the iPhone XR on (19.5:9 to 20:9; older phones are not designed for, OD-18) is 866 to 889 units on its long side, and a button that is 40 units high is a 40 dp touch target. The sizes stay the same in units on every phone, also where the short side is under
400 dp (40 is about 36 dp on a 360 dp Galaxy S): the owner's choice in M0-59 (decision 048). (It was `ConstantPhysicalSize` before, one unit a 96th of an inch on the device's own density, which made every screen physically huge on a phone.)
- **Temporary landscape lock (CR-0023).** Player Settings allow both landscape rotations and disable both portrait
  rotations. Keep portrait styles and simulator tests for when the lock is removed. `PadBySafeArea` puts the class `portrait` on a root that is taller than wide; a screen's stylesheet uses it to rearrange for the 400 unit width (only the masthead stacks and `--hud-height` follows; the placement bar and the toasts move above the dock). A panel fixed wider than 300 units has `max-width: 100%`. A scroll view scrolls one way only, and what does not fit is scaled down as a whole until it fits (`ScaleToFit`, OD-17; where the content cannot reflow), never cut off . `MobileLayoutTests` holds these rules; how they look is a [MANUAL] Device Simulator check (`client/README.md`).
- **Line spacing (CR-0023).** Halve the extra space above one em for wrapped lines and explicit breaks on both PT Serif faces.
  Use the shared `--text-space` tokens between separate text rows. Keep the existing type sizes and control heights.
- **Town controls (CR-0043).** Keep press feedback inside the target. Use timber for headings, recessed counters for values and brass for selection. See `docs/how-to/ui-kit.md` for the migration checklist.

- **One look (CR-0007).** Every layout imports `UI/Common.uss`: the tokens (wood and parchment colours from the Era I palette, five font sizes, a spacing scale, the square edges, `--touch` 40, `--touch-sm` 32 and `--touch-lg` 48, the kit's sizes, `--hud-height`, `--dock-width`) and the shared classes (`t-*` text, `panel-wood`, `panel-parchment`, `scrim`, `btn` with `btn--primary`, `btn--danger` and `btn--quiet`, `themed-scroll`). A screen's own stylesheet only says where things sit, and writes no colour and no font size (`SharedLookTests` fails for one, for a button without `btn`, for a layout without the import and for an undefined token). **The UI kit (CR-0014):** every screen is built from kit pieces only, the classes of `Common.uss` (buttons in five roles and three sizes (small `btn--sm` 32, medium 40, large `btn--lg` 48), text, surfaces, `card`, `stepper`, `progress`, `badge`, `pill`, `goods-row`, `action-bar`, `dialog`, `empty-state`, `dot`, `toast`, `hidden`) and the templates of `UI/Kit/` (`UiKit` names them); a screen's own stylesheet places things and writes no pixel size of its own (none at all since CR-0014-T2, but the three HUD row heights `SharedLookTests.SizeLiteralsAllowed` names), and a piece the kit lacks is added to the kit, its page and its gallery in the same task. What to use for what: `docs/how-to/ui-kit.md`; to see it, the Editor menu CityBuilder → UI kit gallery. Wood is the HUD and the build tray, parchment is every panel the player reads; green is go, amber a warning, red stop. The screens under the HUD start at `--hud-height`. No screen paints in C# any more (the HUD's and research's rings became the kit's gold `progress` in CR-0014-T2); a painter would take its colours from the palette by hand, because it cannot read a token.
- Art and labels are era-aware from the start: look up building visuals by `(typeId, era, level)` (`BuildingLooks`), even though M0 has only Era I.

## Shared-code constraints (C# 9, netstandard2.1)
No file-scoped namespaces, no global usings, no `required`, no records or `init` without an
`IsExternalInit` shim. Put `#nullable enable` at the top of shared files.

## Running tests from the CLI
`Unity -batchmode -projectPath client/CityBuilder -runTests -testPlatform EditMode -testResults <file>`
The Editor must be closed for that project (project lock). `scripts/dev/test-unity.sh` (and `.ps1`) wraps this for EditMode then PlayMode: it reads the
Unity program from `UNITY_EDITOR`, prints a summary and exits non-zero on a failure or when no test ran (`client/README.md` → Run the tests).

## Device testing
Steps: `docs/BUILD.md` (M0-82). Players are **development builds** (`DevBuild`, `scripts/dev/build-client.sh`): only they allow plain http
and keep the dev token. Build scenes: `Bootstrap` only. Android and iOS use IL2CPP; `Assets/_Project/Net/link.xml` keeps the whole
`CityBuilder.Client.Net` assembly (the DTOs Newtonsoft reads through reflection) from stripping (`BuildSettingsTests`).
The server address is the settings asset's, or the player's `-server-url <address>` option (`ServerAddress`): one build, any server.
Android device → server on your PC: `adb reverse tcp:8080 tcp:8080` (then `localhost` works), or the PC's LAN IP in the asset with the
server on `--urls http://0.0.0.0:8080`.

## Android release build and performance budgets (M1-14)
- **Signed release build:** `scripts/dev/build-android-release.sh` invokes `CityBuilder.Client.Editor.ReleaseBuild` (IL2CPP, ARM64,
  `BuildOptions.None`, no dev login via `#if UNITY_EDITOR || DEVELOPMENT_BUILD`, HTTPS-only `PROD_SERVER_URL`, external keystore from env
  vars never committed to git). Version, Android `versionCode`, application identifier (`com.pogost.citybuilder`), SDK levels
  (`minSdkVersion: 26` for Android 8.0+ per decision G32; `targetSdkVersion: 35` for RuStore, re-checked in M1-17), and the APK size ceiling
  live in one place: `client/CityBuilder/release-config.json`. `scripts/dev/check-release-build.sh` verifies both static repo guards and the
  built `release-manifest.json`.
- **Budgets** (`CityBuilder.Client.Core.PerformanceBudgets`, enforced by `TownPerformanceBudgetTests` in PlayMode and `PollSchedulerTests`
  in EditMode; reference phone **Google Pixel 5**, Android 8.0+, decision G32):
  - **APK size:** `<= 80 MB`.
  - **Frame rate & battery:** `Application.targetFrameRate = 30` (`QualitySettings.vSyncCount = 0`), `Application.runInBackground = false`,
    `GameRoot.Update` and `CityWorld` suspended while paused (`OnApplicationPause(true)`), and foreground polling slowed from **120 s**
    (Wi-Fi) to **300 s** on mobile cellular data (`ReachableViaCarrierDataNetwork`).
  - **Idle town allocations (PlayMode):** `<= 4096 B/frame` steady state.
  - **Largest finished Era I town geometry (PlayMode, 36 × 28 map + 48 max-level buildings):** `<= 1 000 000` full-map triangles (measured
    `927 513` total, ~250k in frustum), `<= 3 000` active renderers before frustum culling/SRP batching, `<= 32` unique materials.
  - **Reference phone (Pixel 5) targets (manual smoke in `docs/testing/RELEASE-SMOKE.md`):** frame time `<= 33.3 ms` p95, memory PSS
    `<= 350 MB`, cold start to interactive town `<= 4.0 s`.
- **Rough edges:** startup failures (offline, timeout, 502/503 server update in progress, 426 outdated client) show `ConnectionBanner` with
  a working retry button (and for 426, the Russian update gate with an **Открыть магазин** store button when `ApiClientSettings.StoreUrl` is
  configured). Release builds authenticate exclusively through `GuestAuthService` (including 401 token refresh in `ConnectionMonitor`).

## Era I playtest presentation (CR-0024)

Tap the HUD research region to open the research sheet. Only that region of the HUD takes pointer input. Build and Orders
remain on the dock. Placement, route destination and delivery tools use compact panels at the safe lower-left edge.
The HUD uses eight equal-width inventory cells. The map fills the grass seams and uses a framed
selection tint with the packaged overlay shader. Building work and storage bars have a contrasting border.

The trip tool offers an explicit resident choice once a station is built. Cargo choices and building stock list revealed goods,
while courier station rows report actual cargo. Tally Sticks adds percentages 100 to 10 in steps of ten. Both amount pickers
describe still-locked features. The welcome-back report offers one Return to town action and waits for the server to re-energize the couriers. The Settings restart confirms permanent loss and reloads the scene only after the new town is saved by the server.
