# CR-0038 — Scriptorium staffing and upgrades

- **Status:** In progress
- **Type:** Design change
- **Requested by:** owner · **Date:** 2026-12-29
- **Milestone / era:** M1 / Era I
- **Conflicts with pillars (`22`) or the era rule (`25`):** None. The Scriptorium uses Era I's existing worker assignment and building upgrades.

## Problem / goal

Research runs at a fixed speed once the Scriptorium receives its goods. Assigning workers to the Scriptorium should let the player trade labor elsewhere in town for faster research.

## Proposal

- The Scriptorium has two levels. Level 1 accepts up to 6 workers and level 2 accepts up to 10 from the town's regular workforce. The player assigns them through the building inspector.
- Use the current research durations as the baseline at 6 workers. Each assigned worker contributes one worker-second per city-clock second after the required goods arrive. A node with a current duration of 60 seconds takes 120 seconds at 3 workers, 60 at 6, or 36 at 10.
- The player can finance research with zero workers. Once its goods have arrived, it pauses at zero workers and resumes from the same progress when staffed again. Staffing changes apply from the command's settlement time forward.
- Level 2 uses the existing building upgrade flow. The level 1 staffing cap stays in effect until the upgrade completes, and assigned workers can keep researching during the upgrade. The upgrade costs 250 coins and 30 planks and takes 180 city-clock seconds.
- For existing cities, preserve completed nodes, delivered goods and progress already earned under the old timer. Work still in progress follows the staffing rule after the transition. A Scriptorium with zero assigned workers shows the pause reason.

## Acceptance criteria

- [ ] The normal assignment command enforces the current level's cap and the available town workforce. Upgrading to level 2 raises the cap from 6 to 10 and keeps existing assignments.
- [ ] Fully supplied research progresses in direct proportion to assigned workers. Goods still in transit contribute no progress. Zero workers pause progress and assigning workers again resumes it.
- [ ] A mid-research staffing change preserves accrued work and updates the completion estimate. Offline settlement, split settlement and reconnect agree on the completion second and apply research effects once.
- [ ] The inspector shows assigned workers, capacity and the upgrade. The research screen and HUD show retained progress and an updated estimate, or explain whether research is waiting for goods or workers.
- [ ] Existing cities retain their research state through rollout. A node that reached its old completion time before the transition completes under the old rule. Other active nodes carry their earned progress into the new rule.

## Out of scope

- Additional research slots, changes to research prerequisites or costs, and new building art.

## Impact analysis

| Area | Impact | Files / docs |
|---|---|---|
| Engine (`04`) | Track integer research work, schedule completion at the first whole second that reaches the target, and settle before staffing changes | Shared simulation, event scheduling and research display helpers |
| Content (`23`, `28`) | Configure both caps, the baseline rate and level 2 upgrade values. Check the effect of workforce competition on progression | Era I content, content validation and balance simulator assumptions |
| API (`05`) | Reuse worker assignment and upgrade commands. Review snapshot compatibility for paused research and progress when the estimate changes | City snapshot, content response and client mappings |
| Data / migration (`06`) | Persist accrued work and convert existing active records at a defined rollout cutoff | City persistence, migration and settlement completion records |
| Security (`07`) | Derive the rate from server-validated assignments, using existing city locks and request receipts | Command pipeline and integration coverage |
| Client (`09`) | Reuse the inspector stepper, show staffing and ETA in research views, and preserve progress when paused | Unity inspector, research screen, HUD and next-event display |
| Docs (`19`, `22`, `25`) | Update staffing, research timing, rollout and player-facing rules | Simulation, API, data, Unity and Era I docs, plus generated reference |
| Tests (`08`) | Cover caps, mixed staffing, zero workers, deliveries, upgrade boundaries, exact completion, save conversion and display | Focused engine, API, persistence and Unity tests |

## Risks and alternatives

- Six workers preserve today's research times but compete with production and hauling. Check early Era I progression with limited housing before approving the upgrade price and build time.
- Scaling by the share of staffed slots would make 6 workers slower after upgrading. Scaling by headcount keeps each worker's contribution constant across levels.
- Older clients infer progress from start and end times. Verify how they handle paused and rescheduled research before choosing the rollout sequence.

## Tasks

| ID | Title | Model | Status |
|---|---|---|---|
| CR-0038-T1 | Scriptorium staffing and upgrades | O | In progress |

### CR-0038-T1

- **Read first:** `04` §5–8, `05` research snapshot, `06` research persistence, `08` test-first loop, `09` research display, `28` building levels.
- **Parts:** A. Engine and content. B. Persistence, rollout and snapshots. C. Unity and balance simulator.
- **Tests first:** Staffing caps and work across assignment and delivery changes, legacy save settlement, paused snapshots and client display.

## Owner approval

- Approved on 2026-12-29. “Approved. Choose a reasonable upgrade cost and build time, then continue with the implementation, tests and PR.”
