# CityBuilder.Client.Net

**Path:** `client/CityBuilder/Assets/_Project/Net/` · **Kind:** Unity assembly (`CityBuilder.Client.Net.asmdef`, C# 9) ·
**References:** `CityBuilder.Client.Core`, `CityBuilder.Simulation` (the engine package, for `GameContent`), the precompiled `Newtonsoft.Json.dll` of the package `com.unity.nuget.newtonsoft-json` 3.2.2, and the engine module `UnityWebRequest` (`com.unity.modules.unitywebrequest`, named in the manifest) ·
**Referenced by:** `CityBuilder.Client.Presentation`, `CityBuilder.Client.Tests.EditMode`, `CityBuilder.Client.Tests.PlayMode`

The content mapper keeps the research baseline, and the snapshot mapper reads the optional staffed research segment. Snapshots from older content can still use fixed timers.

## Purpose
All talking to the server: the HTTP client, the DTOs that mirror `core-instructions/05-api-contract.md`, and the translation of
Problem Details responses into an `ApiError`. It is **not** responsible for gameplay logic, for what a response means to the city
(`CityBuilder.Client.Core`), or for any UI: views never call the API
client directly (`.claude/rules/unity.md`). `GameRoot` builds it and runs the startup flow with it (login, content, city: M0-38). It also makes the request id of every command and repeats a command that did not get through (`CommandSender`, M0-40).

## Key types
| Type | Responsibility |
|---|---|
| `ApiClient` | One method per endpoint (`DevLoginAsync`, `GetContentAsync`, `GetCityAsync`, and one per command); builds the URL and body, owns the timeout, returns an `ApiResult<T>`. Holds the bearer token in memory (`SetAccessToken`). Sends the build version (`AppInfo.Version`, or the `clientVersion` a test passes; blank sends nothing) as `X-Client-Version` on every request, through `ApiTransportRequest.ClientVersion` and `UnityWebRequestTransport` (M0-58). Logs each request (M0-57): a Debug line (`Request GET /city -> 200 in 41 ms`) when it worked, a Warning with the error code, status and the server's trace id when it did not; never a token or a body. Takes an optional `ClientLogger` (default `ClientLog.Default`). Refuses an `http://` address unless `allowInsecureHttp` is set (default off; `GameRoot` sets it in the Editor and development builds, M0-60, `07`) |
| `ApiResult<T>` / `ApiError` | The DTO or the error, never both. `ApiError`: `Code`, `Status`, `Detail`, `TraceId`, `RequestId`, `RetryAfterSeconds` |
| `ApiErrorCodes` | The server codes of `05` (`docs/reference/generated/errors.md`; `ROAD_NOT_FOUND`, `BUILDING_LIMIT`, `NO_SCIENCE_BUILDING`, `UNKNOWN_ITEM`, `AMOUNT_MODE_LOCKED`, `ITEM_NOT_ACCEPTED`, `NOTHING_TO_CARRY`, `INVALID_ROUTE`, `NO_FREE_COURIER`, `DELIVERY_QUEUE_FULL`, `ROUTES_LOCKED`, `COURIER_BUSY` and `DELIVERY_NOT_FOUND` from CR-0008) (the last, `UNSUPPORTED_CLIENT_VERSION`, means `IncompatibleVersion`) and the three `CLIENT_` codes (`CLIENT_NETWORK_ERROR` and `CLIENT_TIMEOUT`, status 0; `CLIENT_INVALID_RESPONSE`, the HTTP status) |
| `ApiResponseParser` | (status, body) to an `ApiResult<T>`; never throws on a bad body, never copies the body into an error |
| `ApiJson` | The one serializer setup: camelCase members, enums as wire strings, dates kept as text, depth limit 32, no type names |
| `IApiTransport`, `UnityWebRequestTransport` | The wire (one request in, one response or network failure out); the second is the real one, tests use a fake. It follows no redirect (`redirectLimit = 0`): the API never sends one, and following it would hand the bearer token to wherever a captive portal or a proxy points (CR-0004) |
| `ServerAddress` | `static`. `Resolve(commandLine, assetUrl)`: the player's `-server-url <address>` (or `-server-url=<address>`) over the asset's address; the option without a value gives an empty address that `ApiClient` refuses (M0-82, `docs/BUILD.md`) |
| `ApiClientSettings` | `ScriptableObject` with the server URL, the timeout, the dev player's name (`DevDisplayName`, default `dev1`), optional `PrivacyPolicyUrl` and `SupportUrl` links opened from Settings (M1-07, filled in M1-17), and optional `StoreUrl` opened from the M0-58 update-required gate (M1-14); the asset is `Resources/Config/ApiClientSettings.asset` |
| `AuthService`, `AuthState` | The login state machine (`LoggedOut`, `LoggingIn`, `LoggedIn`, `Failed`): `TryRestore(name)` takes a kept token for that player without asking the server, `LoginAsync(name)` calls the dev login and hands the token to `ApiClient`, `Forget()` drops it. A cancel or an unexpected exception during a login leaves it `LoggedOut`, never `LoggingIn` (CR-0004). A failure is `State == Failed` plus `LastError`, not an exception; only a cancel throws. It never decides that a token is still good: the server does |
| `IAccessTokenStore`, `StoredLogin`, `PlayerPrefsAccessTokenStore`, `NullAccessTokenStore`, `AccessTokenStores` | Where the token lives between runs. `StoredLogin` is the token and the display name it was issued for, nothing else (no snapshot, no balance, no expiry). `AccessTokenStores.For(isDevelopmentBuild)` gives `PlayerPrefs` (keys `CityBuilder.DevLogin.AccessToken` and `.DisplayName`) to the Editor and development players, and a store that keeps nothing to every other build |
| `ContentService`, `ContentMapper`, `ContentLoadResult` | `GET /content` to the engine's `GameContent` plus the server clock's `TimeScale` (not content; below 1 is `CLIENT_INVALID_RESPONSE`): `ContentMapper` copies the answer into `GameContentData` (the one respelling: kind `CourierStation` to `courierStation`; the walking rules and the road levels of CR-0008 included, `ContentRoadLevelDto`, and since CR-0008-T1 part E the purse, the currency, stores, carry limits, the new kinds and effects and the amount presets, `ContentAmountPresetDto`), `GameContentFactory.Create` validates it exactly as the server does. The result is one of three: the content, a failed request (`ApiError`), or the factory's error list (the answer arrived but is invalid) |
| `SnapshotMapper` | A snapshot answer to the engine's terms (`CitySnapshot`), and `Apply(store, result)`, the one way from an answer to the `ClientCityStore`: a failure returns the error and leaves the store alone. `Replace(store, result)` does the same with `ClientCityStore.Replace`, for the answer right after a new login (CR-0004). The answer has no target level (level + 1 while upgrading) and no next building or trip id (highest + 1; only the server places buildings and starts trips). Since CR-0008-T1 part E it maps the purse, each building's store and needs, a waiting research (no times, its needs) and the trips (`SnapshotTripDto`); totals, store limits and projects are derived again by the engine. The settlement's `delivered`, `moved` and `refunded` are read into the DTO but not yet into `SettlementSummary` (decision 43, T2); its `courierSeconds` and `tiredCouriers` (`SnapshotTiredCourierDto`, CR-0008-T1 part H) are, as the engine's `TiredCourier`s. Its `roads` (`SnapshotRoadDto`, CR-0008-T1 part D) go into the city as the engine's `RoadTile`s, so the client's map is the server's; a road on a building's tile is `CLIENT_INVALID_RESPONSE`. The `settlement` block becomes the snapshot's `SettlementSummary` (M0-53; item and research ids, order as sent). The engine's constructors and `SettlementSummary` check the rest: an impossible city or settlement is `CLIENT_INVALID_RESPONSE` |
| `CommandSender`, `CommandIntent`, `CommandKind` | The one way to give the server a command. `CommandIntent` is what the player wants (`PlaceBuilding`, `UpgradeBuilding`, `AssignWorkers`, `StartResearch`, `StartTrip`, `SetRoute`, `PlaceRoads`, `UpgradeRoads`, `RemoveRoads`, `CancelDelivery` and `SetPaused` (CR-0008-T3; the pause flag rides in `Workers` as 1 or 0, read back as `Paused`) factories; equal kind and arguments are the same intent). `SendAsync(intent, token)` makes the request id once, sends it with every attempt, gives the snapshot of an accepted command to the `ClientCityStore` through `SnapshotMapper.Apply`, and returns a `CommandOutcome`. A listener of `PendingChanged` that throws is logged and leaves the command and its lane unharmed (CR-0004). `ReenergizeCouriers` (CR-0008-T2 part E) has no argument; its body `ReenergizeCouriersRequestDto` is the request id only (`ApiClient.ReenergizeCouriersAsync`, feedback `Couriers re-energized`)  The game supplies a connection check that refuses new intents before queuing them during an outage. Accepted intents retain their request IDs across retries. |
| `CommandPolicy` | The client's behaviour numbers: 3 requests per intent at most, waits of 0.5 s and 1 s between them (the default also holds a 2 s entry for a 4th), stepper debounce 400 ms; `IsRetryable(error)` is the one test of which failure is repeated |
| `PendingCommand`, `CommandPhase`, `CommandOutcome`, `CommandOutcomeKind` | What the UI shows while an intent is on its way: `CommandSender.Pending` (replaced on every change; `PendingChanged` says when; `Completed` is raised once for every intent that ended with the server's answer or an error, after the list let go of it, and not for a replaced target or a cancelled caller: the one place the feedback of M0-47 listens to) lists each intent with its `Phase` (`Waiting`, `Sending`, `Retrying`) and `Attempts`. An intent ends as `Succeeded`, `Failed` (with the last `ApiError`) or `Superseded` (a newer worker target replaced it before it was sent) |
| `ContentSync` | Keeps snapshots and content in step (M0-58). `ApplyAsync(answer, apply, ct)`: a snapshot of the held `contentVersion` is applied at once; one of another version first fetches `GET /content` through `ContentService`, and only content that loads, validates and is the snapshot's version lets it in, in the order fetch, `ContentReplacing` (old parts let go), apply, `ContentReplaced(content, timeScale)` (build again). Otherwise nothing is applied and the error is `CLIENT_INVALID_RESPONSE` with a 2xx status (`IncompatibleVersion`); a snapshot that does not map is refused before anything is let go. One fetch at a time; `ConnectionMonitor` and `CommandSender` take it as an optional last argument (null: no refetch, other content is incompatible) |
| `ConnectionMonitor` | Polls `GET /city` into the `ClientCityStore` when the `PollScheduler` says so and turns every answer into a `ConnectionState` (`State`, `LastError`, `StateChanged`). `TickAsync` is called every frame (no task allocated when nothing is due; never throws: a cancel ends it quietly and anything unexpected is logged, CR-0004), `SetPaused` pauses and resumes the polling, `RequestPoll` asks for one now, `ReportCommandError` asks for one when a command's token was refused, or when it got no answer or a 5xx (`GameRoot` passes each command's error, M0-54, M0-55), so the new login, or the state turning Offline, does not wait for the next poll, `PollFinished` is raised when a poll that `TickAsync` began ends, whatever it found (M0-55), `PollAsync` polls whatever the scheduler says. `StateFor(error, duringLogin)` is the one table from failure to state  A device-reported loss enters Offline immediately. A restored network prompts a server poll before allowing play again. |
| `Dtos/*Dto` | The records of `05` as immutable classes: snapshot (`CitySnapshotDto` …), content (`ContentResponseDto` …), the dev login and the command bodies (`PlaceBuildingRequestDto`, `UpgradeBuildingRequestDto`, `AssignWorkersRequestDto`, `StartResearchRequestDto`, `StartTripRequestDto`, `RoadTileRequestDto`, `RoadTilesRequestDto`, `SetRouteRequestDto` with `RouteStopRequestDto` and `RouteActionRequestDto`, `CancelDeliveryRequestDto` and `SetPausedRequestDto`, CR-0008-T3; the snapshot's `deliveryLines`, a trip's `remaining` and `leg` (`ToTarget`, `ToSource`, and `Waiting` since M0-C-3), and a building's `paused`, required in the JSON); five enums (the building phase and kind, the research effect type, and since CR-0008-T1 part G the courier state and the route action kind) Content since M1-02: the effect types `maxLevelBonus`, `builderSlotBonus`, `grantCharter` and a building's optional `baseMaxLevel` (left out when absent), which `ContentMapper` passes to the engine. |


### The map (M1-03)
`ContentMapDto`, `ContentBridgeDto`, `BuildingSiteDto`, `RoadKindDto` and the effect types `openLand`, `unlockBridge` read the map; the
snapshot's `openAreas`, `chartered`, a road's `kind` and a courier's `waitsAt`. `ContentMapper` builds the engine's `MapData` and bridge from
them; `SnapshotMapper` builds bridges. New members are optional in the DTOs, so every older recorded answer still reads and writes back byte
for byte (decision 21 of the M1-03 build log).

### The Chronicle (M1-04)
`SnapshotChronicleDto`, `SnapshotGoalDto`, the city's `decorations` and the settlement's `completedGoals`; `ContentChapterDto`,
`ContentGoalDto`, `ContentGoalConditionDto` (the kind stays text, the engine refuses one it does not know) and `ContentDecorationDto`. All are
optional, so older answers still round-trip. `ContentMapper` builds the chapters and decorations; `SnapshotMapper` the `ChronicleSnapshot`, the
completed goals and the owned decorations. `CommandIntent.ClaimGoalReward(goalId)` posts `ClaimGoalRewardRequestDto` to
`/commands/claim-goal-reward`. M1-04 recorded `content.json` (`era1-3`), `snapshot-city-goal-completed.json`,
`snapshot-command-claim-goal-reward.json` and the three goal errors from a real API (decision 23 of the M1-04 build log).

### Merchant orders (M1-05)
`SnapshotOrdersDto`, `SnapshotOrderSlotDto`, `SnapshotOrderDto` (the city's optional `orders`); `ContentOrdersDto` with its merchants, tiers,
caravan and ranges (the content's optional `orders`). `ContentMapper` passes the optional `storageReserve` through to the engine
(CR-0032). `SnapshotMapper.ToOrders` refuses slots out of order or a slot with both or neither of
an order and a refill second (`CLIENT_INVALID_RESPONSE`). `CommandIntent.FulfilOrder(buildingId, slot, orderNumber)`,
`FulfilCaravan(buildingId, orderNumber)` (`slot` sent as `null`) and `DismissOrder(slot, orderNumber)` post to `/commands/fulfil-order` and
`/commands/dismiss-order`. M1-05 recorded `content.json` (`era1-4`), the open board, the fulfil and dismiss answers and the four order errors
from a real API (decision 21 of the M1-05 build log).

### Town management (M1-06)
`CommandIntent.RenameCity`, `MoveBuilding`, `DemolishBuilding` (`confirmLoss`), `PlaceDecoration`, `PutAwayDecoration`, `CancelResearch` and
their `ApiClient` calls; the snapshot's `townName` and `placedDecorations`, and the content's `townName`, refund rules and `demolishable`,
all optional, so older fixtures still read. Fixtures were recorded again for content `era1-5` with the three new answers and four errors.

Founding commands require `X-City-Rules: founding-v1`. The founding workforce command can return `STALE_STATE_VERSION` (CR-0042-T16). It requires a refreshed snapshot and a reviewed plan. The automatic lock-timeout retry does not apply.

## Rules and invariants
- Networking lives only in this assembly. It references `CityBuilder.Client.Core`, `CityBuilder.Simulation` (the content factory; asmdef references are not transitive) and Newtonsoft, nothing else of the project.
- The asmdef sets `overrideReferences` and lists `Newtonsoft.Json.dll` under `precompiledReferences`. The package's DLL is
  auto-referenced, so an asmdef without `overrideReferences` would see it, and every other auto-referenced DLL of every package, too.
  With the setting on, an assembly sees only the DLLs it lists: Net lists Newtonsoft, Core and Presentation list none. The asmdef is not
  auto-referenced.
- The client never sends balances, costs, rates, timers or player ids (`core-instructions/02-principles.md` rules 1 and 2): a request DTO
  holds the player's intent and its `requestId` only.
- A DTO mirrors `05` member for member and in the server's order (a test writes each fixture back byte for byte). Members `05` writes
  as `null` are nullable; every other member is required, and a missing one fails the answer (`CLIENT_INVALID_RESPONSE`). Members the DTOs
  don't know are ignored. An enum value the DTO lacks fails the answer.
- **Commands (M0-40).** One request id per intent, the same on every attempt. Repeated: a lost connection, a timeout, any 5xx (a proxy's page too)
  and `CONCURRENCY_CONFLICT`, at most 3 requests with waits of 0.5 s and 1 s. Never repeated: every other 4xx (also `RATE_LIMITED` and
  `AUTHENTICATION_REQUIRED`, which the player or the login flow handles) and a 200 whose body is unusable. A repeat of a pending intent shares its
  result (a double tap sends once). `AssignWorkers` targets are coalesced per building: a new target replaces a waiting one, is sent after the
  debounce, and waits for the building's earlier target to end. An intent leaves `Pending` before its outcome is reported. Nothing is
  optimistic: only the server's snapshot changes the city.
- **Polling (M0-41).** A usable snapshot of the loaded content is `Connected`. No answer (`CLIENT_NETWORK_ERROR`, `CLIENT_TIMEOUT`) is `Offline`. A 5xx, a proxy's page or an unexpected refusal is `ServerError`. A 2xx answer that is not the contract's, or `UNSUPPORTED_CLIENT_VERSION` (426), is `IncompatibleVersion`. A snapshot whose `contentVersion` is not the loaded content's goes through `ContentSync` (M0-58): the content is fetched first, and it is `IncompatibleVersion` (not applied) only when that fails or is of another version; a later poll tries again. `AUTHENTICATION_REQUIRED` forgets the token, logs in once and repeats `GET /city` once; a second refusal or a refused login is `Unauthorized` (a login with no answer is `Offline`). A rate-limited poll changes nothing. Every state ends with the next usable answer, so polling never stops. The monitor is built after a successful start and does not poll before it.
- The sender runs on the main thread (its tasks continue there under Unity's context); waits and request ids are injected (`Func`s) so tests
  take no time.
- Failures are results, not exceptions; only a cancelled token throws `OperationCanceledException`. The timeout is the client's
  (`ApiClientSettings`, default 15 s), so it behaves the same on every transport.
- Quantities are `long`. Collections are `Dictionary<string, long>` and `List<T>`: IL2CPP may not have generics over read-only wrappers.
- `Task`, not `Awaitable`: an `Awaitable` is pooled and needs the player loop, which the EditMode tests don't run.
- The token is in memory; only a development build (`Debug.isDebugBuild`: the Editor and development players) also writes it to `PlayerPrefs`,
  under a key named for it. A kept token is only a candidate: `AUTHENTICATION_REQUIRED` on the first request means log in again
  (`StartupFlow`). No client clock decides when a token expires.
- Content is never built any other way than through `GameContentFactory`: the client holds no game numbers of its own (`03`).
- IL2CPP strips what only reflection uses: `Net/link.xml` preserves this assembly (`09` → Device testing).
- No static mutable state: each `ApiClient` owns its `ApiJson`.
- Every type and member, private ones included, has an XML doc comment (`core-instructions/14-coding-standards.md` → Documentation
  in code). Unity's compiler doesn't check them, so `CityBuilder.Repository.Tests` (a server test project) checks every script
  under `Assets/_Project`.

## How to extend
A new endpoint or DTO: recipe "New command (player action)" in `core-instructions/19-change-recipes.md` (client intent in this assembly
plus UI in `CityBuilder.Client.Presentation`): add the DTO with the server's member order, a method on `ApiClient`, a fixture
captured from the real server, and the round-trip test. A new error code: add it to `ApiErrorCodes` in the table's order
(`ClientErrorCodesTests` fails until you do).

## Tests
`Assets/_Project/Tests/EditMode/Net/` (`CityBuilder.Client.Tests.EditMode`), run by `scripts/dev/test-unity.sh`:
- `ApiClientLoggingTests` (M0-57): one Debug line per request that worked with no token and no body, nothing at the release level, a Warning with the code and the trace id for a refusal, a lost connection and a timeout, a command's path but never its body.
- `CommandIntentTests`, `CommandPolicyTests`, `CommandSenderTests` (real `ApiClient`, `FakeTransport`, `FakeDelay`): endpoint and body of each command; the same
  request id on every retry and the waits; 422 and the other refusals not repeated; success after two timeouts applies one snapshot; five rapid
  stepper taps send one command with the final value; the order of two targets of one building; cancellation leaves nothing pending; `Completed` (M0-47) fires once for a success, a refusal and a lost connection, not for a replaced target or a cancel, and a throwing listener is logged.
- `LostResponseTests` (M0-56; real `ApiClient` and `CommandSender`, a wire of its own that keeps receipts by request id): a timeout after the server applied, two lost answers, and a poll before the retry, whose newer city the older stored answer does not take back. Each ends with one new building and one application.
- `ConnectionMonitorTests` (real `ApiClient`, `FakeTransport`, a fake clock): each answer's state, the single new login and its three requests, a second refusal, a refused or unreachable login, a rate limit, when `StateChanged` fires, the store untouched by other content, ticks that poll only when due, pause and resume, a network that comes back, a cancel, a poll after a command's lost connection, `PollFinished` after a successful and a failed poll.
- `SetRouteTests`, `ReenergizeCouriersTests` (CR-0008-T2) and `SetPausedTests` (CR-0008-T3): each command's body (only its fields) and its intent.
- `SnapshotDtoTests`, `ContentDtoTests`, `RequestDtoTests`: every fixture reads, writes back to the same text, holds the expected values;
  a missing required member and an unknown phase are refused; request bodies have exactly their members; a `roads` list reads and writes
  back (CR-0008-T1 part D); stores, needs, projects, trips and the new settlement maps (part E). `SnapshotMapperTests`: every fixture maps
  with the server's derived values (totals, workers on trips, store limits, projects) and its roads and trips; roads reach the engine's
  city; a road on a building is a broken answer; a site and a trip keep every value, a waiting research its needs.
- `ContentSyncTests` (M0-58): the order fetch, replacing, apply, replaced; nothing applied for content that cannot be had or is another version; one fetch for answers that arrive together; the same through `ConnectionMonitor` (including recovery and the 426) and `CommandSender`.
- `ApiClientTests` (M0-60): an http address is refused without the allowance and accepted with it, an https one in every build; `InsecureHttpSettingTests`: the Player setting allows http in development builds only.
- `ApiClientTests` (M0-58): every request carries the client version; a blank one sends no header. `UnityWebRequestTransportTests`: the header reaches the server only when there is a version.
- `ApiResponseParserTests`: every `error-*.json` fixture parses to its code and status, every server code parses, `Retry-After`,
  malformed or truncated JSON, an HTML 502, empty bodies and a lost connection give clean errors.
- `AuthServiceTests` (state machine, token on the client, what is kept, a refused or empty answer, a cancel), `AccessTokenStoreTests`
  (`PlayerPrefs` with a test-only key prefix; a release build keeps nothing), `ContentServiceTests` (the real `content.json` becomes valid
  content with the right buildings, recipes and effects; broken content lists every error; a refused, lost or non-JSON answer is a failed request).
- `ApiClientTests` (with `FakeTransport`): method, URL, body and token of every endpoint; timeout; cancellation. `UnityWebRequestTransportTests`
  run the real transport against an `HttpListener` in the test. `ApiClientSettingsTests`: the asset loads and names a valid dev player. `ServerAddressTests`: the option over the asset, both forms, a missing value refused. `Build/BuildSettingsTests`: `link.xml` keeps this assembly, IL2CPP on Android, the one build scene.
- **Fixtures** (`Assets/_Project/Tests/Fixtures/`) are real answers of a development server, copied byte for byte: `content.json` at time
  scale 1, the `snapshot-*.json` and `error-<status>-<CODE>.json` files from a run of the commands as the test player `devtest` at
  `Simulation:DevTimeScale` 10 (so `serverTimeUtc` is in 2034). CR-0008-T1 part E took them again (decision 42: an API on a throwaway
  PostgreSQL container, not the dev database; the requests: two placements, a replay, the scriptorium, a sawmill site, workers, a
  `start-trip`, the research; the six new `error-422-*` answers along the way); the older `error-*` files of unchanged codes stayed.
  Part G added a courier station and its route at the end of that run (`snapshot-command-set-route.json`, `error-422-INVALID_ROUTE.json`)
  and gave the ten other snapshots the two empty lists `couriers` and `routes` where the server now writes them (decision 56). `INSUFFICIENT_WORKERS`, `MAX_LEVEL`, `CONCURRENCY_CONFLICT` and
  `INTERNAL_ERROR` could not be provoked by hand and have no fixture. To refresh them, redo that run (`docs/api/smoke.http` lists the
  requests) and copy the answers; a changed contract changes the round-trip tests first.
  M1-02 took `content.json` again from an `era1-1` API on a throwaway PostgreSQL container (decision 23); the snapshot and error files
  are still the `mvp-2` answers, which read and write back unchanged (decision 14).
- The asmdef itself is guarded by `ClientAssemblyTests` and the error code list by `ClientErrorCodesTests`, both in
  `server/tests/CityBuilder.Simulation.Tests`, run with `dotnet test server/CityBuilder.slnx --filter "Category!=Integration"`.

## Known limitations
- Every screen that changes the city sends through `CommandSender` (placement, inspector, research, roads, trips, routes, welcome-back). The table from error code to message is `FeedbackMessages` in `CityBuilder.Client.Presentation` (M0-47);
  `ConnectionStatusModel` words the start and the six connection states, not other errors.
- A server that goes down while the device still has a network is found by the next 120 s poll, not sooner. A refused command (`AUTHENTICATION_REQUIRED`) does not yet ask the monitor for a poll: the views of M0-44 on call `RequestPoll`.
- Content that changes while the app runs is refetched (M0-58), but the screens are rebuilt, not updated: an open menu or a placement in progress is closed by the rebuild. A command in flight when it happens ends normally; its screen is gone. Not run against a real server in CI (see `client/README.md` → [MANUAL] content change).
- An unknown enum value or a missing member fails the whole answer; a server and a client of different versions during M0 need
  matching builds.
- The real transport was walked against a running server once (M0-37 build log); it is not in CI (Unity tests are not).

- Guest auth & account lifecycle (M1-12): `Dtos/GuestAuthDtos.cs`, `IGuestCredentialStore` / `LocalFileGuestCredentialStore` (AES-256-CBC + HMAC-SHA256 device-bound file under `Application.persistentDataPath`), `GuestAuthService` (silent first registration, sliding refresh rotation, recovery, deletion), and `ApiClient` methods for `/auth/guest`, `/auth/refresh`, `/auth/recover`, `/account/recovery-code`, and `/account/delete`.

- Release guest auth in `ConnectionMonitor` (M1-14): added a `GuestAuthService` constructor overload so 401 token expiry in release builds refreshes via `/auth/refresh` / `/auth/guest` and never calls `/auth/dev-login`.

## CR-0024 playtest changes

The trip request can select a resident, courier snapshots restore their origin and return leg, and the city restart uses the command sender.

The stockpile intent sends only the Trading Post id, request id and selected mode. Building snapshots carry the mode, and older snapshots that omit the field display immediate sales.

The trip request retains the optional carrier preference for older clients and command receipts. The server now always requires a free resident for one-off dispatch.

Last updated: CR-0042-T16

## Tile discovery (CR-0035)

The client sends the office id and ordered tiles through SetSurvey and restores survey limits and state from the server.

`SupplyUpgradeFromLocalStock` sends the building ID and request ID through the standard command sender.
