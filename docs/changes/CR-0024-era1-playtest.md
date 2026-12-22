# CR-0024 — Era I playtest changes

- **Status:** In progress
- **Type:** Design change
- **Requested by:** owner · **Date:** 2026-12-22
- **Milestone / era:** M1 / Era I
- **Conflicts with pillars (`22`) or the era rule (`25`):** none expected. Update the documented Era I logistics rules with owner approval.

## Problem / goal

Address the owner’s 19 playtest findings in one implementation PR. Keep courier movement, capacity, progression and city restart authoritative on the server. Keep the approved mobile HUD fixes from CR-0023.

## Proposal and acceptance criteria

### A. Couriers and goods

1. [ ] After a courier station is built, a free resident can still take a one-off job. The UI shows the choice and the server reserves exactly one resident or an eligible station courier for a job.
2. [ ] A station courier walks home after a one-off delivery. It is unavailable until it reaches its station. A resident courier releases the reserved resident when the job ends.
3. [ ] At the destination, unload as much as fits. Return the remainder to its source on foot, then walk home when using a station courier. If the source is full, wait with the goods until they can be returned. Preserve cargo and position across reconnects and restarts. Concurrent deliveries cannot exceed capacity or duplicate stock.
4. [ ] The station shows each courier’s current item IDs translated into names and quantities. Handle empty inventories and multiple item kinds.
5. [ ] Entering a tile with a completed building costs the same travel time as level-one road outside any faster segment. Entering a single road tile gives its road speed. Verify the same timing in server settlement and the Unity display.
6. [ ] When selecting cargo or showing building stock, list goods whose producing building is available from the start or unlocked by completed research. Retain the underlying stock and show a courier’s actual cargo. Currency stays available in existing currency views.

### B. Research, merchants and construction order

7. [ ] Before Tally Sticks, preview the later percentage choices and exact entry with clear locked labels. After Tally Sticks, offer 100%, 90%, 80%, 70%, 60%, 50%, 40%, 30%, 20% and 10%. Exact entry continues to follow its separate research unlock. Cover both one-off jobs and route actions where the amount picker is used.
8. [ ] Reduce the cost and duration of selected early research. Proposed values are below. Check the first session and the Town Charter path using the balance simulator.
9. [ ] The merchant order tier currently using 20 minutes refills in 10 minutes. Retain the later tiers’ separate timings.
10. [ ] In Build, order buildings by when players need them. Put housing and basic production first, then processing, logistics and trade, food chains and later progression. Preserve lock states and the road entry. Make the order deterministic within each group.

| Research | Current cost and duration | Proposed cost and duration |
|---|---|---|
| Sharpened Axes | 250 coins, 30 min | 150 coins, 15 min |
| Tally Sticks | 150 coins, 15 min | 100 coins, 7 min 30 s |
| Stone Cutting | 400 coins and 40 planks, 45 min | 300 coins and 30 planks, 30 min |

### C. Game screens and map

11. [ ] Remove the bottom Research button. Tapping the research block in the top bar opens Research whether idle or active. A tap there never selects a tile.
12. [ ] Make ground read as continuous terrain, with subdued tile edges. Keep resources, roads and map boundaries legible.
13. [ ] Give selected tiles a clear, restrained highlight using the existing player-compatible material. Check day and night, near and far, and validity cues during placement.
14. [ ] Put compact construction placement and courier destination controls at the lower left. Check touch targets, safe areas, HUD, dock and map clearance in landscape.
15. [ ] Make building progress bars clearer and move the resource icon closer to the full-storage indicator. Check simultaneous progress and overflow, zero progress, and day/night readability.
16. [ ] Move Cancel Research left, with clear separation from the Research close button. Confirm the actions have independent touch targets.
17. [ ] Enlarge upper HUD icons by approximately 50%. All lower HUD cells share equal widths even when a value wraps, including with asymmetric safe-area insets.

### D. Return and restart

18. [ ] When the welcome-back screen reports tired couriers, continuing requires a successful re-energize action. If the command fails, keep retry available. A town without tired couriers can continue normally.
19. [ ] Settings offers an explicitly confirmed city restart. Proposed semantics keep the account and credentials and replace only its city with a fresh starter city. Authenticate and serialize the operation, isolate other players, preserve required audit history, and make retries safe. Reload onboarding only after server success. No production city is reset during development or tests.

## Work prompts for Codex

These are instructions for each implementation pass on the same branch.

### A. Logistics

> Trace dispatch, trip settlement, cargo persistence and client prediction. Write failing tests for resident dispatch after station construction, station return, partial unloading, a full source and restart in transit. Implement the smallest persistent state needed. Use the same path rules on both sides. Test the station cargo list and unlocked goods in both relevant pickers. Verify stock conservation at every transition.

### B. Progression and content

> Trace the current amount unlock, order refill and build-list ordering. Add tests for exactly ten percentage choices, locked hints, exact input, the 600-second early refill and a stable build order. Keep costs and timings in content. Apply the approved research values and check pacing against the first-session and Town Charter scenarios.

### C. Client interactions and presentation

> Trace the Research route and shared placement controls through the normal scene. Test the HUD research hit target, lower-left panels, existing selection behavior and equal-width inventory cells. Adjust the terrain, selection, progress indicators and button placement using existing art and shaders. Capture representative layouts with safe-area padding and long labels.

### D. Welcome back and city restart

> Test dismissal with tired couriers, a failed and retried re-energize, and a normal return. Specify reset authorization, idempotency, locks and audit behavior before adding the endpoint. Test two players, overlapping commands, retries and a fresh restored session against PostgreSQL. Connect the localized Settings confirmation and reload the new city only after success.

### E. Integrate and verify

> Match all 19 criteria against the implementation. Use focused tests as each regression is fixed. After all criteria are implemented, run the full repository quality suite with Docker and Unity 6.3 enabled. Include the server integration and Unity EditMode and PlayMode tiers. Fix failures, rerun affected checks and obtain a green full run before opening one draft PR. Record which device checks need a separate phone run.

## Out of scope

- New game artwork, new research tiers, redesigning account deletion and deploying the server.
- Uninstalling, wiping or using the owner’s phone. Use local tests and preview captures.
- Modifying the rescue checkout or merging existing PRs.

## Impact analysis

| Area | Impact | Files / docs |
|---|---|---|
| Engine (`04`) | One-off dispatch, walking and return, capacity handling and speed | Trip settlement, path timing, courier and stock rules |
| Content (`23`, JSON) | Early research costs and durations, merchant refill, unlock order | Era I content, pacing model and generated catalogues |
| API (`05`) | Authenticated restart endpoint and courier state as needed | Preserve existing dispatch contracts and older clients where possible |
| Data / migration (`06`) | Persist return state if current trip fields are insufficient. Keep the restart transactional and audited. | Mappings, migrations if needed, save and reload tests |
| Security (`07`) | Confirm intent, serialize city changes, block cross-player reset, retain required ledger history | Reset threat tests, concurrency and replay coverage |
| Client (`09`) | HUD, research, terrain, selection, placement, courier and building views, welcome back and Settings | Unity UXML, USS, view models, snapshot mapping |
| Docs (`19`) | Record changed rules and commands, regenerate affected reference pages | Simulation, Unity, contract, data, security and module docs |
| Tests (`08`) | Focused tests during implementation. Full suite once all changes are present. | `quality.sh`, PostgreSQL, Unity tests, balance scenarios and local previews |

## Risks and alternatives

- Proposed branch base is the CR-0023 draft (#136) while it and #135 remain open. After they land, use the merged base with the mobile fixes. The rescue checkout contains unrelated local changes.
- Preserve in-flight trips and cargo on upgrade. Store which return leg is active if it cannot be derived safely.
- City restart changes progression permanently. Confirm the account and city semantics before implementation. Keep the separate account-deletion flow.
- Amend documented logistics behavior and timing with approval. Request separate permission only if implementation requires a protected-file edit, contract break or change to an existing test covered by G-Tests.

## Tasks

| ID | Title | Model | Status |
|---|---|---|---|
| CR-0024-T1 | Implement all 19 Era I playtest changes | O | In progress |

### CR-0024-T1
Read first: `04` logistics and workers, `05` dispatch and account, `06` trip storage, `07` command integrity, `09` Unity, `19` change recipes, `23` and `28` balance. Follow prompts A–E.

The work prompts above define the parts of one implementation task and one final PR.

## Owner approval

- 2026-12-22, “Утверждаю CR-0024, базу #136 и предложенные настройки”.
