# Testing — how to run the tests

How to run each test suite and how the PostgreSQL integration tests work. What each layer must prove is in
`core-instructions/08-testing-strategy.md`; the rules for writing tests are in `.claude/rules/tests.md`.

## The two server suites
| Suite | Command | Needs |
|---|---|---|
| Fast (everything not in the `Integration` category) | `dotnet test server/CityBuilder.slnx --filter "Category!=Integration"` | the .NET SDK |
| Integration (real PostgreSQL) | `dotnet test server/CityBuilder.slnx --filter "Category=Integration"` | the .NET SDK and **Docker running** |

When server checks are required, CI runs the two suites in parallel on separate runners (`.github/workflows/ci.yml`). Unity's tests: `client/README.md`. The Unity client's placement flow (M0-46) is tested in `Tests/EditMode/Presentation/Build/PlacementFlowModelTests` and `Tests/PlayMode/PlacementFlowTests`, `PlacementVisualsTests` (with `ControllableTransport`, a transport that answers when the test says). The Unity client's art (CR-0005-T3) is tested in `Tests/EditMode/Art/` (`ArtImportTests`: the import settings; `ArtModelsTests`: **fails for a building type of the content with no model for a level it can reach**, or a model without `Anchor_Status` / `Anchor_Door`); the one with a render, `PlacementVisualsTests.TheGhost_IsDrawnBetweenTheBareTileAndTheFinishedBuilding`, is skipped on a machine with no graphics device, so run Unity's PlayMode tests without `-nographics` at least before a PR that changes how the city is drawn. The Unity client's feedback (M0-47) is tested in `Tests/EditMode/Presentation/Feedback/` (`FeedbackMessagesTests` fails for an error code without a message, `ToastQueueTests`, `CommandFeedbackTests` over a real `CommandSender` with a fake wire, `ToastsLayoutTests`) and `Tests/PlayMode/ToastHostTests`. The Unity client's API tests (`Tests/EditMode/Net/`, M0-37) read real answers of the development server from `Tests/Fixtures/` (how they were captured: `docs/modules/CityBuilder.Client.Net.md` → Tests); `ClientErrorCodesTests` (a fast .NET test) holds the client's error code list to the table of `05`. The client's login, content and startup tests (`Tests/EditMode/Net/`, `Tests/EditMode/Presentation/`, M0-38) use a fake wire and the same fixtures. The city store and prediction tests (`Tests/EditMode/Core/`, `Tests/EditMode/Net/SnapshotMapperTests`, M0-39) run the engine on those real snapshots. The command sender tests (`Tests/EditMode/Net/CommandSenderTests`, M0-40) run the real `ApiClient` over a fake wire with fake waits, so retries and the stepper debounce take no real time. The polling tests (`Tests/EditMode/Core/PollSchedulerTests`, `Tests/EditMode/Net/ConnectionMonitorTests`, M0-41) move a fake clock by hand and answer through the fake wire, so a 120 s interval or a pause takes no real time. The city view's tests (M0-43) are in `Tests/EditMode/Presentation/City/` (`BuildingLooksTests`, `BuildingViewFactoryTests`, M0-44; grid conversions, camera maths, gestures, selection, ground tiles) and `Tests/PlayMode/` (`CityWorldTests` with a real camera, `CityViewTests` (M0-44: the building views follow a sample city and a second one), `CityInputReaderTests` with the Input System's fake mouse and touch screen). The build menu's tests (M0-45) are in `Tests/EditMode/Presentation/Build/` (`DurationTextTests`, `BuildCardModelTests`, `BuildMenuModelTests`, over the real content of the fixtures), `Tests/EditMode/Presentation/BuildMenuLayoutTests` and `Ui/SafeAreaInsetsTests`, and `Tests/PlayMode/BuildMenuTests` (the real layout in a scene); `CityInputReaderTests` also covers a press over the UI. The shared look's rules (CR-0007) are in `Tests/EditMode/Presentation/SharedLookTests` (read the stylesheets and layouts as text: `Common.uss` imported everywhere, no colour, font-size or pixel-size literal in a screen's stylesheet (but the three HUD row heights `SizeLiteralsAllowed` names, CR-0014-T2), every button shared, the touch targets 40 and 32, every kit class defined, the panel scale; `UiKitTests` and `KitGalleryTests`: the kit, CR-0014). The connection states' tests (M0-55) are in `Tests/EditMode/Presentation/Ui/` (`CommandAvailabilityTests`, `CommandButtonRulesTests`: the enable rule of every command button in every connection state), `Tests/EditMode/Presentation/Connection/` (`SyncAgeTextTests`, `ConnectionBannerModelTests`), `Tests/EditMode/Presentation/ConnectionBannerLayoutTests` and `Tests/PlayMode/` (`ConnectionBannerTests`, `ConnectionFlowTests` with `ControllableTransport`). The PlayMode scene test starts the real `GameRoot`, which connects to the server in `ApiClientSettings`: with a dev API running on `localhost:8080` it logs in as the settings' dev player (`dev1`, created on first use), without one it logs a warning and shows "Not connected". Android release build checks (`scripts/dev/check-release-build.sh` + `test-check-release-build.sh`), PlayMode performance budget tests (`TownPerformanceBudgetTests`), and the multi-phone manual release smoke checklist (`docs/testing/RELEASE-SMOKE.md`) were added in M1-14. Localization, UI skin, and Settings (M1-07) are tested in `Tests/EditMode/Presentation/Localization/` (`PluralRulesTests`, `LocalizationTests`, `LocalizationScanTests`), `Tests/EditMode/Presentation/SkinAndFontsTests` (TrueType `cmap` Cyrillic glyph coverage scan and AR-M1-07 skin/glyph checks), `Tests/EditMode/Presentation/Settings/SettingsModelTests`, `SettingsLayoutTests`, and PlayMode `SettingsScreenTests` + `OrdersFlowTests` (Russian card bounds); the owner's `[MANUAL]` Russian read-through list is `docs/testing/strings-ru.md`.

## Integration tests (Docker required)
1. Start Docker (Docker Desktop on macOS and Windows). `docker version` must show a server.
2. Run `dotnet test server/CityBuilder.slnx --filter "Category=Integration"`.
   The first run pulls the image `postgres:18.6`; later runs start in a few seconds.
3. Nothing to clean up: the container is removed when the run ends.

You don't need the compose database (`docker compose up -d postgres`) for the tests, and the tests never touch it.
`bash scripts/dev/quality.sh` runs the whole CI set and skips this step with a message when `docker info` fails.
Without Docker, every integration test fails with Testcontainers' `DockerUnavailableException` ("Docker is either not running or
misconfigured"); the fast suite doesn't need Docker. One test class: add `--filter "FullyQualifiedName~CityRepositoryDatabaseTests"`
(a class name) instead of the category filter.

## How the PostgreSQL fixture works
The code is in `server/tests/CityBuilder.IntegrationTests/Postgres/`.

| Part | What it does |
|---|---|
| `PostgresServer` | xUnit's assembly fixture: **one** `postgres:18.6` container per test run (Testcontainers). It starts when the first test asks for a database, so a run of only fast tests never starts Docker. It applies the committed migrations once, to a template database. |
| `TestDatabase` | **A fresh database per test:** a copy of the migrated template (`CREATE DATABASE … TEMPLATE`), or an empty one for the migration tests. Disposing it drops it. Tests never share rows and can run in parallel. |
| `PostgresApiFactory` | The in-memory server (`WebApplicationFactory`) on one test database: the server's own registrations, no migration at startup, the tests' signing key, every rate limit at its highest value (`RateLimits/TestRateLimits`), and a `FakeTimeProvider` as the server clock (`Clock`). |
| `PostgresTest` | The base class of a test class that needs PostgreSQL: creates `Database` before each test, offers `Factory`, and drops both afterwards. |

```mermaid
flowchart LR
  run[test run] --> server[PostgresServer: one container]
  server --> template[(citybuilder_template: migrated once)]
  template -->|CREATE DATABASE … TEMPLATE| db1[(test_… one per test)]
  db1 --> factory[PostgresApiFactory: in-memory server]
  db1 --> context[a context of the test's own]
```

## Writing an integration test
- Derive the class from `PostgresTest` and mark it `[Trait("Category", "Integration")]`; take `PostgresServer` in the constructor.
- Go through the server where the behaviour lives there: `Factory.Services.CreateAsyncScope()` is one request's scope (its own context,
  repositories and unit of work). Read back with a new scope or with `Database.CreateContext()`, never with the context that wrote.
- Assert database rows and ledger entries, not only results (`08`). Time only through `Factory.Clock`.
- Pass `migrated: false` to the base class for a test that migrates an empty database itself.
- A city is loaded for update only inside a transaction: go through `ICityTransactionRunner` from the scope (it is what the use cases
  use), or begin one with `IUnitOfWork.BeginTransactionAsync` when the test is about the repository itself.
- Concurrency: run two scopes as two requests. To know the second really waits for the lock, wait until PostgreSQL shows a session waiting
  for one (`pg_stat_activity`, `wait_event_type = 'Lock'`), never for a fixed time; hold the first with a `TaskCompletionSource` the
  test releases. For a lock timeout, derive a server with a short `Database:LockTimeoutMilliseconds` (`Factory.WithWebHostBuilder`).
  `Persistence/DatabaseLocks` has all three (`WithLockTimeout`, `HoldAsync`, `WaitUntilWaitingAsync`).
- Rate limits: both factories set every limit to its highest value (`RateLimits/TestRateLimits`), because a test sends requests far faster than
  a player. A test about the limits derives a server with small numbers, `UseSetting("RateLimits:City:Limit", "3")`, and a 60-second window so
  the window can't end inside the test (`RateLimits/RateLimitTests`); the real defaults are `RateLimits/DefaultRateLimitsApiFactory`. The test
  server has no remote address: `RateLimits/RemoteAddressFilter` gives a request the one its `X-Test-Address` header names.
- Log lines: add a `Logging/CapturingLogger` to the server (`logs.AddTo(server)`) and read `logs.Events(id)`: each entry has the level, the
  event id, the named values, the scope values (`Scope("TraceId")`) and the exception; `Logging:LogLevel` still applies, so a Debug line
  needs `UseSetting("Logging:LogLevel:CityBuilder", "Debug")`. `RequestLogTests.AssertNowhere` checks that a text (a token, a name) is in
  no line. The events: `docs/api/logs-and-correlation.md`.
- The dev time scale: the factories replace the clock with a `FakeTimeProvider`, so a scale set with `UseSetting("Simulation:DevTimeScale", …)`
  shows only where the server builds its own clock (`Time/DevTimeScaleTests`); the scaled clock's arithmetic is tested on a fake real
  clock (`Time/ScaledTimeProviderTests`).
- Requests that need a player: log in over HTTP (`POST /api/v1/auth/dev-login`, `Auth/DevLoginDatabaseTests`) and send the token as
  `Authorization: Bearer …`, or issue one with the server's own `AccessTokens` (`Factory.Services`). Both test factories set
  `Auth:SigningKey` to `Auth/TestTokens.SigningKey`; `TestTokens.Build` makes the tokens the server must refuse (another key, unsigned,
  another issuer). `Auth/CurrentPlayerEndpoint` adds a test-only endpoint that requires a token and answers with the acting player, so the token checks run
  without a game endpoint or a database. The game endpoints' contract tests are in `Contracts/`: `ApiClient` sends a request with a token the
  server issued (or any header) and keeps the response as raw text; `JsonShape.AssertObject` checks an object's exact property names, JSON
  types and allowed nulls; `ContractContent` is a small frozen content file; `ContentFromResponse` rebuilds a `GameContent` from a `/content` body through the validating factory, as the client will; `FakeCityStore` serves hand-built cities to the real settle and
  endpoint without a database. Exact-text tests (`ContentGoldenTests`, the every-phase city of `CitySnapshotContractTests`) compare the whole
  body, written readable and compacted by `JsonNode`: review every value by hand against the rules before freezing it.
- A race between two inserts of one key: hold the first in a transaction of the test's own (insert, `SaveChangesAsync`, no commit), start
  the second request, wait until PostgreSQL shows it waiting on the unique index, then commit (`PostDevLogin_SameNameCommittedFirstByAnotherRequest_ReturnsThatPlayer`).
- A command over HTTP: `ApiClient.PostAsync` sends a raw body with a token the server issued (`PlaceBuildingContractTests` on a
  `FakeCityStore`, which also keeps receipts; `Commands/PlaceBuildingDatabaseTests` on PostgreSQL, checked against the stored rows).
  A state the HTTP commands can't reach quickly (a producing trading post, a store at its limit, goods in a warehouse) is a city built by
  hand with `Building` and `CityState`, advanced by zero seconds and stored (`Commands/HandBuiltCities`: `StoreCityAsync` with the coins of
  the purse, the `House`, `Woodcutter`, `Sawmill`, `TradingPost`, `Scriptorium` and `Warehouse` builders, which take the goods of their
  store, and text views of the stored rows; M0-31, shared since M0-32, stores since CR-0008): the advance makes it canonical, so a refusal with no
  time elapsed stores nothing. Contract tests check Problem Details with `Contracts/ProblemAssert`.
  `PostAsync` with an `HttpContent` and headers sends another content type or a header that claims a player.
- An attack on the API (`Security/`, M0-30): `ApiAttackContractTests` in memory (`FakeCityStore.LockCount` shows whether the request got as
  far as the city's lock), `ApiAttackDatabaseTests` on PostgreSQL. Let time pass before the attack (`Factory.Clock.Advance`): a request that
  reached the settle would commit it, so a city stored unchanged proves nothing ran. A property over HTTP (`WorkerLaborDatabaseTests`,
  M0-32) is a `[Theory]` of fixed seeds, each a fresh database: a loop of random waits and commands from a small seeded generator written in
  the test, a model the test keeps and checks every answer against, and `Assert.True` messages that name the seed and the step.
- The pipeline without HTTP (its own tests): resolve `CommandPipeline` from a request scope and pass it a command and a response
  writer. On PostgreSQL, `Commands/DatabaseCommands` does it (`ExecuteAsync`, with test commands that call the engine's rules), stores a
  player with a city to send them to, and writes everything stored about the city as one text (`StoredAsync`: the city, its ledger, its
  receipts and its player events), so one assertion shows that a replay or a conflict wrote nothing. A rule's refusal adds exactly its
  player event (CR-0009): `AssertStoredWithRefusalsAsync(…, before, codes)`. With fakes: `CityBuilder.Application.Tests`, `Commands/PipelineFixture`; there,
  `InMemoryCityRepository` keeps receipts with a unique key, and `BeforeNextWrite` lets another request commit between a lookup and a
  write: the receipt race without threads.
- The receipt race on PostgreSQL: insert the receipt of the same key in a transaction of the test's own (no commit), send the command,
  wait until PostgreSQL shows it waiting (on the unique key, after its settle and mutation), then commit. The command's whole transaction
  rolls back and the committed receipt answers (`Commands/CommandConcurrencyDatabaseTests`).
- Many requests at once: queue them behind a lock the test holds and wait until PostgreSQL shows them all waiting, so they really contend.
  A free race of `Task.Run` calls may never overlap and then proves nothing (M0-24, decision 1). To show that requests don't wait for
  each other, run them on a server with a lock timeout of a few hundred milliseconds: a wait then fails the test.
- A whole session over HTTP (`Golden/`, M0-36; on v2 since CR-0008-T1): golden scenario #1 played the way the client will play it. `GoldenHttpPlayer` logs in with
  the dev login and sends every request with that token and every command with a new request id (anything but 200 fails with the body);
  `GoldenScenario1Http` serves the engine test's frozen `content-golden-v2.json` (linked by the project file, never edited) through
  `Content:FilePath`, sends the script's commands (placements, the research, the manual trips), and replays the same script on the engine
  alone. `GoldenScenario2Http` (CR-0008-T1 part H) does the same for golden scenario #2 (a route, a road, two absences, the re-energizing):
  only the script's own requests are sent, since every request is presence, and its replay gives each settle the server's absence start;
  `GoldenScenario2HttpTests` checks the looks, the stored city and the ledger. `GoldenScenario1HttpTests` walks the
  clock through the actions and the table's rows and checks each row's snapshot (as one line of text, so a failure names the row), the
  stored city against the replay (`SampleCities.Describe`), and the ledger against the city's totals. If a row fails there but the engine's golden
  test passes, the difference is in the server. The same requests by hand: `docs/api/smoke.http`.
- The Era I content over HTTP (M1-02): `Commands/Era1BuildingsDatabaseTests` checks the starting city of `28` for a new player, and that
  each of the 13 types places and completes, each producer produces and each type with a second level upgrades. `EndToEnd/CharterPlayer`
  is a scripted player who researches the whole Era I tree up to the Town Charter: `CharterPlayerScriptTests` plays it on the engine
  alone, and `CharterHttpTests` plays it over HTTP with `FakeTimeProvider` and compares the stored city with the replay. The ledger
  auditor runs on the same host as the HTTP replay, with the catalog that created the city.
- The Chronicle (M1-06, from M1-04): the charter player also plays every goal of chapters 1 to 5 (it names the town, stands up a Courier
  Station for chapter 2's route and demolishes it, upgrades, lays roads, fulfils cards and caravans, sends stale cards away), until the
  epilogue opens. Its cards depend on the order seed, so `CharterPlayer.PlayFor(seed, origin)` plays it for a city: `CharterHttpTests`
  plays the stored city's seed and claims every reward once; `CharterPlayerScriptTests` checks seed 0 and four other seeds on the engine.
- Run `bash scripts/dev/test.sh int-db EraOneCommandTests` for M1 command retries, invalid inputs and player isolation.
  Run `bash scripts/dev/test.sh int-db EraOneRaceTests` for fulfil versus dismiss, moving a warehouse at delivery and pending deletion.
  `DatabaseLocks.RaceAsync` waits for PostgreSQL to report both city requests blocked. For deletion first, hold just the city
  row until deletion succeeds and check the queued command gets 401. For city access first, hold the admitted transaction
  and observe the deletion waiting for its account lock. The existing claim race is in `ClaimGoalRewardDatabaseTests`.
- The ten-day guest journey (M1-16) uses frozen `Fixtures/content-charter-era1-8.json`. Run
  `bash scripts/dev/test.sh int GuestJourneyTests` for three order seeds and `bash scripts/dev/test.sh int-db GuestJourneyHttpTests`
  for a new guest on PostgreSQL. The guest cancels and restarts research, trades, moves and demolishes the courier station, reaches
  the Charter and rebuilds the station to finish the epilogue. After a host restart the guest claims all 42 goals across six chapters.
  The test compares snapshots and stored state, checks each reward and receipt and audits the ledger.
- The map (M1-03): the charter player bridges the river and farms the east bank; `EndToEnd/CharterBudgetTests` replays its first 7 days,
  in which every expansion (`land_survey`, `open_fields`, `bridge_building`) completes, and holds every advance to the CI limit of `04` §12.
  OD-13 refusals before the lock (a tile past the map, a building where its type can never stand, a road on forest or rock) are in
  `Security/ApiAttackContractTests` and `ApiAttackDatabaseTests`; `LAND_CLOSED` and `BRIDGE_LOCKED` over HTTP in `Contracts/RoadCommandsContractTests`
  (`NO_PATH` and stuck walkers on the engine: `Simulation.Tests` → `Rules/NoPathTests`, `Settlement/BlockedWalkerTests`); open areas, road
  kinds and blocked walkers in the snapshot in `Contracts/CitySnapshotContractTests`. Server test layouts stand in area A (`HandBuiltCities`,
  `DatabaseCommands.FreeX/FreeY`). A refusal by hand: `docs/api/smoke.http`.
- The ledger audit (`Audit/`, M0-64): `LedgerAuditDatabaseTests` has three players play a long random game over HTTP (`RandomHttpPlayer`:
  a fixed opening, then every command and settles drawn from a seeded `Random` and the last snapshot, the clock moved by the test), then runs
  the server's `LedgerAuditor` over every city: zero mismatches, every command succeeded once, eight ledger reasons written. A refusal with
  a rule's code is play; anything else fails with the seed and the step. To audit by hand, run the class:
  `dotnet test server/CityBuilder.slnx --filter "FullyQualifiedName~LedgerAuditDatabaseTests"`. A new command joins the random game
  (`docs/how-to/add-command.md`). The auditor has no endpoint.
- The Day 13 suites (M0-B), summarised with every linked test in `docs/security/MVP-SECURITY-BOUNDARIES.md`:
  `EndToEnd/HttpEndToEndTests` plays the Era I loop of `EndToEnd/EraOneLoop.cs` (a script as data) over HTTP on its own frozen
  `Fixtures/content-e2e-v1.json` and compares the stored city with the engine's at every step; `EraOneLoopScriptTests` checks the
  script on the engine alone, so a failure there is the script's. `Security/AttackTests` sends each attack to every command endpoint of a
  played city (`GoldenHttpPlayer.SendRawAsync` for bodies the DTOs can't express). `Concurrency/RaceTests` sends one player's requests
  at once with `Task.WhenAll` (all three fail with the city's `FOR UPDATE` removed, so they do overlap) and checks the winner, then `Concurrency/SoundCity` (the ledger auditor and the city's invariants); a
  hand-built race city gets a `STARTING_GRANT` row per stored total so the auditor can audit it.
- The Era I legacy-city rehearsal (`Operations/LegacyCityRestoreDatabaseTests`, CR-0042-T15) covers the schema upgrade,
  legacy catalog selection, paid reward replay, interrupted write retry and recovery into a clean database. Run
  `bash scripts/dev/test.sh int-db LegacyCityRestoreDatabaseTests`. The [restore drill log](../operations/restore-drill.md)
  describes the synthetic save states and the limits of the rehearsal.
- A lost response (`Commands/LostResponseDatabaseTests`, M0-56): the command, a poll that moves the city past it, then the same body again; the client hanging up while its request waits for the city's lock (`DatabaseLocks`). The client's side: `Tests/EditMode/Net/LostResponseTests`, with a wire of its own that keeps receipts, so a retry with a new id would count as a second application.
- Examples: `Persistence/CityRepositoryDatabaseTests` (repositories through the server), `Persistence/CityTransactionDatabaseTests`
  (the runner: rollback, version check, two transactions on one city, lock timeout), `Persistence/SettleCityDatabaseTests` (a use case
  through the server: `DatabaseCities` stores and settles cities; a twin city settled another way is the expected result, and a second
  `PostgresApiFactory` on the same database is a host restart), `Persistence/ConcurrencyDatabaseTests` (20 settles of one city end as
  one settle; other cities never wait; ADR-0009), `Auth/DevLoginDatabaseTests` (over HTTP: rows of the first login, the race),
  `Persistence/ConstraintDatabaseTests` (rows
  straight through a context, refused by PostgreSQL), `Persistence/MigrationDatabaseTests` (the startup migration on an empty database; a row stored under
  an earlier migration, kept by a later one), `Persistence/CommandReceiptRepositoryDatabaseTests` (a receipt saved with its city, found
  as written), `Commands/` (the pipeline's idempotency: a retry, a host restart, conflicts, another player, ten identical requests queued
  behind the lock, the receipt race, a rejection), `Contracts/CityContractDatabaseTests` (`GET /city` over HTTP against the stored city and
  the request's ledger rows).

## Other test documents
- `LOCAL-E2E.md`: the manual check of the Unity client against the real server on one machine (M0-42).
- `KILL-SERVER-CHECK.md` and `kill-server-check.sh`: kills the real server with commands on their way, sends them again and counts the rows (M0-56).
- `UNITY-SMOKE-TEST.md`: the manual smoke test of the whole Era I loop in Unity against the real server at 60 times the speed, with the last run's results (M0-72, M0-76).
- `COVERAGE-MATRIX.md`: every engine invariant, API error code and M0 threat with the tests that hold it, and the known gaps (M0-81).
- `FIRST-SESSION-PLAYTEST.md`: the script and observation form for the M1-10 `[MANUAL]` 15-minute playtest with three first-time players.
- `server-panel/goods.sql` (the panel's goods script, CR-0006) is tested by `ServerPanel/GoodsPanelScriptTests` in the integration project: it runs the file with the container's own `psql` through `PostgresServer.RunPsqlFileAsync`. The panel's argument checks have no database: `bash server-panel/test-goods.sh` and, for `panel.sh metrics` (CR-0009-T2: `.env`, the connection string, the page path, the opener), `bash server-panel/test-metrics.sh` (neither is run by CI yet; the workflow files are protected, `15`).
- Game feel and audio (`M1-08`, `[MANUAL]`): play 15 minutes with sound on and note every action that feels dead or any sound that annoys on repeat (UI taps, opening/closing menus, switching tabs, building placement/upgrade/demolition, worker stepper, roads/bridges, research start/cancel/complete, goals/chapters, merchant orders, caravan, error refusal, music/ambience levels, and day/night lighting readability). Automated budgets: audio source files ≤ 30 MB on disk (decision 057; currently 26.17 MB) and loaded SFX PCM16 RAM ≤ 16 MB (currently 9.25 MB); ambient villager/animal models ≤ 600 tris each (`AmbientModelAssetsTests`, `SoundMapTests`).
- Town lighting (`CR-0026-T1`, `[MANUAL]`): on the reference Android phone, follow a 20-minute cycle. Check moving building shadows at near and far zoom and read roads, selection, placement and status markers during sunset and moonlight. In a development scene using the mobile URP profile, toggle a short-range warm realtime point light beside a building at night. Check that the adjacent wall and ground visibly brighten. Record p95 frame time on the expanded map during daylight and moonlight.
- Drifting cloud shadows (`CR-0027-T1`). `CloudShadowModelTests` covers drift, repeats, sun fade and map projection. `CloudShadowRenderTests` uses the Mobile URP profile to verify shaded terrain and roofs, gaps of full sunlight, visible point and spot light contributions, and cookie reuse and restoration. For the visual and frame-time checks on Android, follow the [release smoke checklist](RELEASE-SMOKE.md#2-performance-and-battery-budgets-reference-phone-pixel-5).
