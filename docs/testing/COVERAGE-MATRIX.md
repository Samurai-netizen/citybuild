# Coverage matrix

What protects each rule the game must never break: every engine invariant (`core-instructions/04-simulation-model.md` §10), every API
error code (`core-instructions/05-api-contract.md` → Errors) and every current threat (`core-instructions/07-security-model.md` → Threats), with
the tests that hold it. It is sorted by protected rule, not by coverage percentage (M0-81). Test classes are under `server/tests/`; the
Unity client's under `client/CityBuilder/Assets/_Project/Tests/`.

How to keep it true: a new invariant, error code or threat gets its row here in the same PR as its test (`core-instructions/19-change-recipes.md`).
The rows say which classes hold a rule; the individual test names of the threats stay in `07`'s Test column, their one home.

## Engine invariants (`04` §10)
Invariants 4 to 11 and 13 to 17 and 23 are checked on every step of seeded random histories by `Properties/InvariantChecks` (one test per
invariant in `InvariantPropertyTests`), and `Observe_PropertySeeds_ExerciseEveryCheck` fails if the seeds stop reaching a check's cases.
The focused tests below also cover rules that apply only to particular content.

| # | Invariant | Property test (`CityBuilder.Simulation.Tests`) | Focused tests |
|---|---|---|---|
| 1 | Same input → same output | `DeterminismPropertyTests` (generate twice, replay) | `Golden/*`; `CityBuilder.Repository.Tests/Architecture/EngineSourceTests` (no clock, randomness or floats in the engine) |
| 2 | Split invariance | `SplitInvariancePropertyTests` | `Settlement/*` |
| 3 | Timer invariance | `TimerInvariancePropertyTests` (also over long absences) | `Settlement/*` |
| 4 | Conservation per item | `Observe_EveryStep_ConservesEachItem` | `EngineRules/DeliveryRuleTests`, `Rules/DeliveryTests` |
| 5 | No negative quantity | `Observe_EveryStep_LeavesNoStockBelowZero` | `State/*` (factories refuse negatives) |
| 6 | Stores within their limit | `Observe_EveryStep_ProductionKeepsStockPlusReservedWithinTheCap` | `EngineRules/StoreLimitRuleTests` (M0-C-3) |
| 7 | Clock never decreases | `Observe_EveryStep_MovesTheClockByTheRequestedTimeOnly` | `Settlement/*` |
| 8 | No production while building | `Observe_EveryStep_ProducesNothingBeforeConstructionOrDuringAnUpgrade` | `Rules/UpgradeBuildingTests` |
| 9 | Worker limits, one courier per worker | `Observe_EveryStep_AssignsNoMoreWorkersThanProvidedOrAllowed` | `Rules/AssignWorkersTests`, `Rules/WorkforceTransferTests`, `Rules/FoundingCampTests`, `EngineRules/WorkerRuleTests`; HTTP `Security/WorkerLaborDatabaseTests` |
| 10 | Builder slots, one research | `Observe_EveryStep_KeepsBuildersWithinTheSlotsAndOneResearch` | `Rules/StartResearchTests`, `EngineRules/LevelCapAndBuilderSlotRuleTests` (the slots of `builderSlotBonus`, M1-02); HTTP race `Security_TwoStartsAtOnce_StartExactlyOneResearch` |
| 11 | Labor accounting | `Observe_EveryStep_CompletesEachCycleWhenItsWorkerSecondsReachItsLabor` | `ApplyPermilleReductionTests`; HTTP `Security_MovingWorkersBetweenBuildings_NeverMakesMoreThanTheLaborAllows` |
| 12 | Walks cross buildings only when they must | none (a map property, not a city step) | `Map/PathFinderTests` (never crosses with a way around, crosses once when walled in), `Map/PathFinderBruteForceTests` (random maps against brute force) |
| 13 | Unlocks, prerequisites, amount modes | `Observe_EveryStep_NeverPlacesALockedBuildingOrSkipsAPrerequisite` | `Rules/PlaceBuildingTests`, `Rules/StartResearchTests`, `Rules/StartTripTests`, `Rules/SetRouteTests`; the level cap of `maxLevelBonus` (M1-02): `EngineRules/LevelCapAndBuilderSlotRuleTests`, HTTP `UpgradeBuildingDatabaseTests` |
| 14 | Stamina only when absent; carry limits | `Observe_EveryStep_SpendsStaminaOnlyWhenAbsentAndKeepsLoadsWithinTheirLimits` | `Settlement/*` (absence), Application `ExecuteAsync_LongAbsence_SpendsStaminaFromTheGraceOn` |
| 15 | Route or lines, line limits | `Observe_EveryStep_KeepsDeliveryLinesWithTheirCouriers` | `Rules/DeliveryTests`; HTTP `CancelDeliveryContractTests` (queue full, courier busy: M0-81) |
| 16 | Paused buildings stay still | `Observe_EveryStep_KeepsPausedBuildingsStill` | `Rules/PauseTests`; HTTP `SetPausedContractTests` |
| 17 | Builder queue: within its length, no free builder while an order waits, orders start in order (CR-0013) | `Observe_EveryStep_StartsQueuedOrdersInOrderWhenABuilderFrees` | `EngineRules/BuilderQueueRuleTests`, `Content/ContentBuilderQueueTests`; HTTP `BuilderQueueContractTests` |
| 18 | Open land, valid sites, bridges and passable walks | Focused map cases cover each boundary | `TerrainPlacementTests`, `RoadTerrainTests`, `PathFinderTerrainTests`, `NoPathTests`, `BlockedWalkerTests` |
| 19 | Chronicle timing: a goal completes at the first second it is met, once, however time is split (M1-04) | `SplitInvariancePropertyTests`, `DeterminismPropertyTests` (content `fixture-m1` carries the fixture's Chronicle) | `Settlement/ChronicleAdvanceTests` (every condition kind, mid-absence, split pieces, at a mutation) |
| 20 | Chapters in order; counters never decrease (M1-04) | none (focused) | `Settlement/ChronicleAdvanceTests` (next chapter at the second, unopened chapter, counters through an upgrade), `Settlement/CharterChronicleTests` (Charter gate and independent regular chapters), `Content/Era1ChronicleTests` (the walk through every Era I chapter), `Content/ContentChronicleTests` (rule 17) |
| 21 | Order timing: the board opens, slots refill and caravans arrive at their exact seconds, however time is split (M1-05) | none (focused) | `Settlement/OrderBoardAdvanceTests` (opening mid-absence, refill second, day starts, split pieces), `Rules/OrderGeneratorTests` (fixed vectors, day start) |
| 22 | Orders inside the content: unlocked goods, tier ranges, store cap, band; no repeated card within the space (M1-05) | none (focused) | `Rules/OrderGeneratorTests`, `Content/Era1OrdersTests` (a day at the fastest pace per tier), `Content/ContentOrderTests` (rule 18) |
| 23 | No orphaned references or decoration overlap | `Observe_EveryStep_OrphansNothing`, `TownManagementPropertyTests` | `MoveBuildingTests`, `DemolishBuildingTests`, `DecorationTests`, `EraOneRaceTests` |
| 24 | Founding hall first and unique, cottage sites within the hall limit | Focused tests across all five hall levels | `Rules/FoundingCampTests` |
| 25 | Atomic workforce transfers | Covered by focused rules | `Rules/WorkforceTransferTests` (rollback, full employment, trips, shared courier return room and retained labor) |
| 26 | Per-site construction crews conserve workers and work | Covered by focused split advance cases | `Rules/ConstructionCrewTests` (limits, research, founding, delivery and local stock, pause and resume, simultaneous completions and demolition) |
| 27 | Upkeep uses validated supply goods and keeps its stock separate | Content and delivery rules | `Content/UpkeepContentTests`, `Rules/SupplyDeliveryTests` |
| 28 | Upkeep conserves stock and paid coverage across working intervals | Eight-hour split and event boundaries | `Rules/SupplySettlementTests` |
| 29 | Pantry consumption reduces the city total and writes a separate debit | Settlement reconciliation and ledger reason mapping | `Cities/SettleCityLedgerTests`, `Persistence/PlayerAndLedgerPersistenceTests` |
| 30 | Shortage and refill preserve earned work, staffing and reservations (CR-0042-T9) | Whole and split advances across depletion and refill | `Rules/SupplyShortageTests` (crews, production, research, survey, courier legs and 48-hour recovery) |
| 31 | One active and one prepared research project (CR-0042-T10) | 48-hour advance versus settlement at delivery and completion boundaries | `Rules/PreparedResearchTests` (eligibility, delivery priority, exact promotion, cancellation and refunds) |
| 32 | Charter time and permanent Hall form (CR-0042-T11) | Exact offline completion second, replay and upgrade boundaries | `Rules/TownHallTransformationTests` |
| 33 | Charter epilogue and goal counters (CR-0042-T11) | Regular and epilogue progress coexist, and scope and completion seconds are stable across splits | `Settlement/CharterChronicleTests`, `Settlement/CharterGoalCounterTests` |
| 34 | Founding catalog progression (CR-0042-T12) | Reach all 70 levels before the Charter and reject a missing fifth-level unlock | `Content/FoundingEra1ContentTests` |

## Error codes (`05` → Errors)
Every code is held to the table and its shape by `Contracts/ErrorCatalogueTests`, every engine code to its API code and status by
`Contracts/CommandErrorMappingTests`, and the client's list and sentences by `ClientErrorCodesTests` and the client's `FeedbackMessages`
tests. The columns below are the tests that **produce** the code: the engine rule (`CityBuilder.Simulation.Tests/Rules`, `EngineRules`)
and the answer over HTTP (`CityBuilder.IntegrationTests`; `…DatabaseTests` run on PostgreSQL).

For the three `NEEDS_*` codes, moves return 422 after reading the building. Placement returns 400 `INVALID_ARGUMENT` before locking. `EraOneRefusalTests` checks both.

| Code | Engine | Over HTTP |
|---|---|---|
| `AUTHENTICATION_REQUIRED` | — | `Auth/*`, `UnauthenticatedContractTests`, `ApiAttackDatabaseTests`, `EraOneRaceTests` (pending deletion) |
| `INVALID_ARGUMENT` | `RoadRulesTests`, `SetRouteTests`, `PauseTests` | every `…ContractTests` (`Security_…Is400BeforeTheCityIsLocked`), `ApiAttackContractTests` |
| `UNKNOWN_BUILDING_TYPE` | `PlaceBuildingTests` | `PlaceBuildingContractTests`, `PlaceBuildingDatabaseTests` |
| `BUILDING_LOCKED` | `PlaceBuildingTests`, `ResearchRuleTests`, `FoundingCampTests` | `PlaceBuildingContractTests`, `PlaceBuildingDatabaseTests` |
| `OUT_OF_BOUNDS` | `PlaceBuildingTests`, `RoadRulesTests` | Engine and mapping only. Off-map placement and moves return `INVALID_ARGUMENT` before locking (`ApiAttackContractTests`, `RoadCommandsContractTests`). |
| `TILE_OCCUPIED` | `PlaceBuildingTests`, `RoadRulesTests` | `RoadCommandsContractTests`, `RaceTests` |
| `INSUFFICIENT_RESOURCE` | `PlaceBuildingTests`, `UpgradeBuildingTests`, `RoadRulesTests` | `PlaceBuildingDatabaseTests`, `StartResearchContractTests`, `RaceTests` |
| `INSUFFICIENT_WORKERS` | `AssignWorkersTests`, `WorkerRuleTests`, `StartTripTests` | `AssignWorkersDatabaseTests`, `WorkerLaborDatabaseTests` |
| `WORKER_LIMIT` | `AssignWorkersTests`, `UpgradeRuleTests` | `AssignWorkersContractTests`, `AssignWorkersDatabaseTests` |
| `NO_FREE_BUILDER` | `PlaceBuildingTests`, `UpgradeBuildingTests`, `BuilderQueueRuleTests` (queue full) | `PlaceBuildingDatabaseTests`, `UpgradeBuildingDatabaseTests`, `BuilderQueueContractTests` |
| `BUILDING_NOT_FOUND` | `AssignWorkersTests`, `UpgradeBuildingTests`, `PauseTests` | every command's `…ContractTests`; another player's ids: `Security_AnotherPlayersBuildings_OnEveryCommandThatNamesOne_Are404…` |
| `BUILDING_BUSY` | `AssignWorkersTests`, `UpgradeBuildingTests`, `PauseTests` | `UpgradeBuildingContractTests`, `AssignWorkersContractTests`, `SetPausedContractTests` |
| `MAX_LEVEL` | `UpgradeBuildingTests`, `RoadRulesTests`, `LevelCapAndBuilderSlotRuleTests` | `UpgradeBuildingDatabaseTests` (also before Timber Framing, M1-02), `RoadCommandsContractTests` |
| `UNKNOWN_RESEARCH` | `StartResearchTests` | `StartResearchContractTests`, `StartResearchDatabaseTests` |
| `RESEARCH_LOCKED` | `StartResearchTests` | `StartResearchContractTests`, `StartResearchDatabaseTests` |
| `RESEARCH_IN_PROGRESS` | `StartResearchTests` | `StartResearchContractTests`, `StartResearchDatabaseTests` (also raced) |
| `RESEARCH_COMPLETED` | `StartResearchTests` | `StartResearchContractTests`, `StartResearchDatabaseTests` |
| `ROAD_NOT_FOUND` | `RoadRulesTests` | `RoadCommandsContractTests`, `RoadCommandsDatabaseTests` |
| `BUILDING_LIMIT` | `PlaceBuildingTests`, `FoundingCampTests` | `PlaceBuildingDatabaseTests` |
| `NO_SCIENCE_BUILDING` | `StartResearchTests` | `StartResearchDatabaseTests` |
| `UNKNOWN_ITEM` | `StartTripTests`, `SetRouteTests` | `StartTripContractTests`, `SetRouteContractTests` |
| `AMOUNT_MODE_LOCKED` | `StartTripTests`, `SetRouteTests` | `StartTripContractTests`, `SetRouteContractTests` |
| `ITEM_NOT_ACCEPTED` | `StartTripTests` | `StartTripContractTests` |
| `NOTHING_TO_CARRY` | `StartTripTests` | `StartTripContractTests` |
| `INVALID_ROUTE` | `SetRouteTests` | `SetRouteContractTests` |
| `NO_FREE_COURIER` | `DeliveryTests` | `CancelDeliveryContractTests` |
| `DELIVERY_QUEUE_FULL` | `DeliveryTests` | `CancelDeliveryContractTests.StartTrip_LinesBeyondTheQueue_IsDeliveryQueueFull` (M0-81) |
| `ROUTES_LOCKED` | `DeliveryTests` | `SetRouteContractTests` |
| `COURIER_BUSY` | `DeliveryTests`, `StoreLimitRuleTests` | `CancelDeliveryContractTests.SetRoute_CourierWithDeliveryLines_IsCourierBusy`, `EraOneRefusalTests` (assign-workers) |
| `DELIVERY_NOT_FOUND` | `DeliveryTests` | `CancelDeliveryContractTests` |
| `TERRAIN_BLOCKED` | `TerrainPlacementTests`, `DecorationTests` | `TownManagementContractTests` |
| `LAND_CLOSED` | `TerrainPlacementTests`, `RoadTerrainTests` | `PlaceBuildingDatabaseTests`, `RoadCommandsDatabaseTests` |
| `NEEDS_FOREST` | `TerrainPlacementTests` | `EraOneRefusalTests` |
| `NEEDS_ROCK` | `TerrainPlacementTests` | `EraOneRefusalTests` |
| `NEEDS_FERTILE_SOIL` | `TerrainPlacementTests` | `EraOneRefusalTests` |
| `BRIDGE_LOCKED` | `RoadTerrainTests` | `RoadCommandsContractTests` |
| `NO_PATH` | `NoPathTests` | `EraOneRefusalTests` |
| `UNKNOWN_GOAL` | `ClaimGoalRewardTests` | `ClaimGoalRewardContractTests` (M1-04) |
| `GOAL_NOT_COMPLETED` | `ClaimGoalRewardTests` | `ClaimGoalRewardContractTests`, `ClaimGoalRewardDatabaseTests` (another player's goal) |
| `GOAL_ALREADY_CLAIMED` | `ClaimGoalRewardTests` | `ClaimGoalRewardContractTests`, `ClaimGoalRewardDatabaseTests` (two and 50 claims at once) |
| `ORDER_NOT_FOUND` | `FulfilOrderTests` | `FulfilOrderContractTests`, `DismissOrderContractTests`, `FulfilOrderDatabaseTests` (two and 50 fulfils at once), `DismissOrderDatabaseTests` (M1-05) |
| `ORDER_GOODS_SHORT` | `FulfilOrderTests` | `FulfilOrderContractTests`, `FulfilOrderDatabaseTests` (M1-05) |
| `ORDER_BUILDING_PAUSED` | `FulfilOrderTests` | `FulfilOrderContractTests`, `FulfilOrderDatabaseTests` (M1-05) |
| `ORDER_BUILDING_MISSING` | `FulfilOrderTests` | `FulfilOrderContractTests`, `FulfilOrderDatabaseTests` (M1-05) |
| `NOT_DEMOLISHABLE` | `DemolishBuildingTests` | `TownManagementContractTests` |
| `GOODS_INSIDE` | `DemolishBuildingTests` | `TownManagementContractTests`, `TownManagementDatabaseTests` |
| `UNKNOWN_DECORATION` | `DecorationTests` | `TownManagementContractTests` |
| `DECORATION_NOT_OWNED` | `DecorationTests` | `TownManagementDatabaseTests`, `EraOneCommandTests` |
| `DECORATION_NOT_FOUND` | `DecorationTests` | `TownManagementContractTests`, `EraOneCommandTests` |
| `RESEARCH_NOT_RUNNING` | `CancelResearchTests` | `TownManagementContractTests`, `EraOneCommandTests` |
| `IDEMPOTENCY_CONFLICT` | — | Application and PostgreSQL pipeline tests (`07`), `EraOneCommandTests` |
| `RATE_LIMITED` | — | `RateLimits/RateLimitTests`, `AttackTests` |
| `CONCURRENCY_CONFLICT` | — | `CommandConflictDatabaseTests`; the client's retry in `CommandSender` tests |
| `INTERNAL_ERROR` | — | `ExceptionHandlerTests` |
| `NOT_FOUND`, `METHOD_NOT_ALLOWED`, `UNSUPPORTED_MEDIA_TYPE` | — | `ExceptionHandlerTests`; 415 also `ApiAttackContractTests` |
| `UNSUPPORTED_CLIENT_VERSION` | — | reserved: no source produces it yet (`05`); only the catalogue and the client's mapping are tested |

## Threats (`07`)
Related threats share a row. See `07` for individual cases and [the M1 report](../SECURITY-REPORT-M1.md) for limits.

| Threat | Held by |
|---|---|
| Fake costs, balances, levels, labor, timers | every command's `Security_PostWithAFieldTheContractDoesNotHave_…`; `Security/ClientInputInventoryTests` (what each endpoint binds) |
| Device clock | the server clock only (`FakeTimeProvider` in every test); `ClientInputInventoryTests` (no time is bound); `StartTripContractTests.Security_ClockHeadersFromTheClient_AreIgnored` (M0-81) |
| Workers used twice or above the limit | invariants 9 and 11; `Security/WorkerLaborDatabaseTests` |
| Locked buildings, skipped prerequisites | invariant 13; `BUILDING_LOCKED`, `RESEARCH_LOCKED` above |
| Two researches by racing | `StartResearchDatabaseTests`, `Concurrency/RaceTests` |
| Replay; same id other payload; another player's id | Application `CommandPipeline` tests, PostgreSQL receipt tests, `ApiAttackDatabaseTests`, `EraOneCommandTests` |
| A command that writes without receipt or settle | the architecture test `Types_OfApplication_OnlyTheSettleAndThePipelineDependOnTheRunner` |
| Double spend by racing | `Concurrency/RaceTests`, `RoadCommandsDatabaseTests` |
| Another player's building, goods or route | `Security_AnotherPlayersBuildingId_…` per command, `ApiAttackDatabaseTests` |
| Outside the grid; huge or malformed bodies; huge routes and tile lists | the `Security_…Is400BeforeTheCityIsLocked` tests per command, `ApiAttackContractTests` |
| A goal's reward claimed twice, racing, or another player's (M1-04) | `ClaimGoalRewardDatabaseTests` (`Security_TwoClaimsRacing_…`, `Security_FiftyClaimsAtOnce_…`, `Security_AnotherPlayersCompletedGoal_…`); the ledger audit's random player claims too |
| An order fulfilled twice, racing, another player's, or a price sent (M1-05) | `FulfilOrderDatabaseTests` (`Security_TwoFulfilsRacing_…`, `Security_FiftyCaravanFulfilsAtOnce_…`), `DismissOrderDatabaseTests.Security_TwoDismissesRacing_…`, `FulfilOrderContractTests.Security_AnotherPlayersOrder_…`; the ledger audit's random player fulfils and dismisses too |
| Spam and settle storms | `RateLimits/RateLimitTests` |
| Set goods by hand | `ServerPanel/GoodsPanelScriptTests`, `server-panel/test-goods.sh` |
| Dev login, OpenAPI, dev time scale in production | `Auth/*`, `OpenApiEndpointTests`, `Time/DevTimeScaleTests` |
| No token, another player's token, a token of no player, forged or expired tokens | `Auth/*` (`Security_EveryRefusal_GetsTheSameAnswer`) |
| Weak signing key; build-time placeholders | `Start_NoOrShortSigningKey_FailsValidation`, `Security_BuildTimeDocumentSettings_AreNotUsedByAServer` |
| Two first logins of one name | `PostDevLogin_SameNameCommittedFirstByAnotherRequest_ReturnsThatPlayer` |
| Overflow | `checked` in the engine; content maxima `Create_NumberAboveMaxQuantity_ReportsValueTooLargeAtItsPath`; `CeilDivTests`, `ApplyPermilleReductionTests`, `ProgressPermilleTests`; an `int` overflow in a body is 400 |
| Couriers kept awake by polling | accepted limitation (CR-0008 D8); presence tests `ExecuteAsync_TwoRequests_TheSecondCountsTheAbsenceFromTheFirst` |
| Secret leakage | `CityBuilder.Repository.Tests/Security/SecretScanTests` (no committed key or connection string, none in the Unity client, `.env` ignored; M0-81) |
| Information leakage; caching; trace ids | `ExceptionHandlerTests`, `ErrorCatalogueTests`, `Security_EveryAnswer_ForbidsCachingAndSniffing`, `Security_TraceContextFromTheClient_IsIgnored` |
| Token on the network or in a release build's storage | the client's `ApiClientTests`, `InsecureHttpSettingTests`, `AccessTokenStoreTests` |
| `/health` probing | `GetHealth_AppRunning_Returns200WithStatusOnly` |
| Replay across versions or accounts, injected player or version | `EraOneCommandTests`, `CityRepositoryDatabaseTests` |
| Dismiss during fulfilment or move during delivery | `EraOneRaceTests` in both queue orders |
| Unopened goals or client-supplied rewards | `ClaimGoalRewardTests`, `ClaimGoalRewardContractTests`, `ChronicleAdvanceTests` |
| Predict orders from server-only seed or origin | `CitySnapshotContractTests` checks the wire shape. This gives no guarantee against inference. |
| Abusive names, extra decorations, forged refunds or foreign buildings | `TownManagementContractTests`, `EraOneCommandTests` |
| Unrecorded demolition loss | `TownManagementDatabaseTests`, `DemolishBuildingTests` |
| Read or influence metrics | `PlayerEventPersistenceTests`, `PlayerEventRepositoryShapeTests`, `PlayerEventDatabaseTests` |
| Refresh theft or replay | `RefreshSessionTests`, `GuestAuthEndpointTests`, `GuestAuthDatabaseTests` |
| Registration or refresh spam | `GuestAuthEndpointTests`, `RateLimitTests` |
| Recovery guessing or reuse | `RecoveryAndDeletionTests`, `GuestAuthEndpointTests`, `RateLimitTests` (limit assignment) |
| Deletion before or after city admission, revoked access, denied replay and purge | `EraOneRaceTests`, `RecoveryAndDeletionTests`, `GuestAuthEndpointTests` |
| Credentials on a lost device | Unity `GuestAuthServiceTests`, `AccountModelTests` cover client flows only. A compromised device is outside the trust boundary. |
| Client error spam or sensitive fields | `ClientErrorReportDatabaseTests`, `RateLimitTests` |
| Unsafe production configuration | `ProductionStartupTests`, `ContainerImageTests`, `DatabaseStartupTests` |

## Known gaps
- `UNSUPPORTED_CLIENT_VERSION` is reserved: it gets a producing test when the server first refuses a build.
- Market races, funneling, real-money trading and market bots have no M1 endpoints to exercise. Platform sign-in is also future work. Guest protections above cover current account theft risks.
- Founding economy tests in `tools/BalanceSim.Tests` cover a reward-free sale within 15 minutes, timber shortage recovery after 48 hours, prepared research, the bread chain, and the stress controls (`FoundingRunTests`, `FoundingStressTests`, CR-0042-T13).
- First-session pacing (`FirstSessionScenarioTests` in `tools/BalanceSim.Tests`) and snapshot-only tutorial recovery (`TutorialGuideModelTests`, `StallExplainerTests`, `EmptyStateTests`, `FirstRunFlowModelTests`, `NotificationPromptModelTests`, `TutorialLayoutTests`, `FirstRunLayoutTests` in EditMode) cover M1-10; the 3-player `[MANUAL]` playtest is tracked in `docs/testing/FIRST-SESSION-PLAYTEST.md`.

Last updated: M1-16
