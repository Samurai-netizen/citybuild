# CR-0031 — First Android smoke test follow-up

- **Status:** In progress
- **Type:** Bug / Design change
- **Requested by:** owner · **Date:** 2026-12-27
- **Milestone / era:** M1 / Era I
- **Conflicts with pillars (`22`) or the era rule (`25`):** none. This adjusts existing Era I mechanics and presentation.

## Problem / goal

Address the owner's first Android playtest report. A completed hut goal waited for another command, birds and moving river highlights rendered magenta, and several logistics, trading and interface behaviours were unclear or unavailable. Explain the level-two Quarry rate and verify it against the engine.

## Proposal and acceptance criteria

### A. City updates, construction, deliveries and trading

- [x] **Chronicle.** Trace hut completion through settlement, the city snapshot and the completion notification. When the displayed simulation reaches a goal-relevant construction, upgrade, research or production threshold, use the existing city refresh flow to obtain the authoritative result. Coalesce coincident events and respect offline/retry handling. On a connected phone, “Построить избу” updates and notifies once at the confirmed completion, without another player action. Cover stable snapshots, reconnect and duplicate notification prevention.
- [x] **Demolish a construction site.** Offer confirmed demolition for a new build in the queue or under construction. Reuse the existing coin refund rate and cancellation cleanup, show the refund in the dialog, and release the plot and builder or queue position. Unfinished houses have granted no residents. Cover queued and active builds, an already-completed build at settlement time, and replay with the same request ID. Retain the existing restrictions for active upgrades and protected buildings.
- [x] **One-off dispatch.** Use a free resident for new manual sends, including sends from the inspector and order board. If no resident is free, explain why the action is unavailable. The server applies the same rule, including for old clients sending the existing dispatch payload. Couriers remain available for automatic routes. Previously accepted manual courier work can finish or be cancelled.
- [x] **Incoming goods.** In the destination inspector, group outstanding goods by source and item, using resident trips, legacy courier queues and finite committed courier loads. Show the remaining total for a finite plan, including active and queued legs once each. Three planned trips of ten planks from the sawmill show 30 before any arrive, then 20 and 10 as the first two arrive. Remove cancelled or returned amounts. For a repeating route, show its currently committed quantity. Test mixed sources and items, partial arrivals, cancellation and open-ended routes.
- [x] **Trading Post.** Reproduce both automatic sale modes with the release content and a real delivery. Verify persistence, input stock, capacity, worker count and pause state through settlement. Repair any divergence and show the reason an ordinary sale is waiting. Sell immediately uses the recipe as soon as its requirements are met. Stockpile checks for full plank stock before each ordinary sale starts.
- [x] **Merchant orders.** Let a paused, finished Trading Post fulfil a funded merchant order or caravan manually, with the same UI eligibility and server checks. Ordinary automatic sales still obey the production pause. Refill a vacant board slot after 20 minutes in every tier, measured from fulfilment or dismissal. Filled cards remain available until acted on. Apply the new interval to newly scheduled refills and retain persisted due times. The first two tiers cap logs at 30, and the final two allow 40. Cap the log range at 30 in every tier and keep saved cards usable or dismissible. The caravan still uses the chapter ranges with its own multiplier. Test the exact refill boundary, initial opening, fulfilment replay, stock deductions and the original caravan schedule.

### B. Android rendering, placement, localization and lighting

- [ ] **Birds and river highlights.** Reproduce in the Android release player. Trace the existing runtime materials and shaders through the mobile URP profile and build. Correct the material or shader references as indicated by the reproduction. Verify moving birds and river highlights on a handset with no magenta rendering. The river rectangles are generated glint geometry, so inspect their material before replacing textures.
- [ ] **Placement tiles.** Show buildable tiles with a corner outline, blocked tiles with a hatch or cross, and undiscovered tiles through the existing fog. Show a short localized reason when the player targets a blocked tile. Keep controls legible over the terrain and verify the markings also make sense in grayscale. Use the existing placement rules for buildings, moves and decorations.
- [x] **Russian labels.** Localize the decoration description, removal prompt and button, and both the research cancellation button and confirmation. Verify each flow in Russian and English.
- [ ] **Menu sizes.** At the same screen size and safe area, matching menus have the same outer bounds in Russian and English. Size from the layout and available viewport. Wrap or scroll longer labels and body text within those bounds. Verify the affected in-game menus at compact and tall phone sizes, including touch targets and text clipping.
- [x] **Lighting.** Increase the full visual day/night rotation from 20 to 40 real minutes, retaining the current 70/30 split (28 minutes of day and 12 of night). Verify both transitions, the cycle wrap and the starting phase.
- [x] **Quarry explanation.** Verify the inspector against the Era I recipe. Level 2 permits four workers and produces one stone per 90 worker-seconds. The engine rounds each cycle up to a whole second: `ceil(90 / 4) = 23`. With four workers continuously active, `3600 / 23 ≈ 156.52` stone per hour. Level 1 with two workers gives 80. The level-two store holds 80 stone, so output stalls when that store fills unless stone is taken out. Document the result and correct the display if it deviates from the engine.

The Android handset checks for rendering, tile legibility and menu sizes remain open. Unity checked the placement geometry and localized town dialog bounds.

## Out of scope

New art assets, quarry rebalance, automatic fulfilment of merchant orders, player-to-player trading and a change to the caravan timetable.

## Impact analysis

| Area | Impact | Files / docs |
|---|---|---|
| Engine (`04`) | Construction removal, resident-only dispatch, incoming delivery projection and manual merchant eligibility. Check Chronicle settlement and Quarry rate. | `shared/Simulation/Runtime/`, simulation model and Era I rules |
| Content (`23`, JSON) | Set board refill times to 1,200 seconds and verify Era I order quantity ranges. | `server/content/era1-content.json`, Era I Chronicle and content docs |
| API (`05`) | Reuse existing city reads, demolition, dispatch and fulfilment commands. Document new phase and pause eligibility and resident dispatch semantics. Keep request and snapshot shapes compatible. | API contracts and endpoint tests |
| Data / migration (`06`) | Preserve accepted deliveries, active orders and existing refill deadlines. No schema change expected. | Persistence and replay tests |
| Security (`07`) | Keep authoritative settlement, city lock, command idempotency and audit entries for demolition refunds and traded goods. | Existing command pipeline and ledger tests |
| Client (`09`) | Update Chronicle refresh, builder and delivery UI, order board, Unity materials, placement markers, layout, localization and town lighting. | `client/CityBuilder/`, client guide and module docs |
| Docs (`19`) | Apply the closest change recipes, regenerate affected reference pages and update the phone smoke checklist. | `docs/modules/`, `docs/testing/RELEASE-SMOKE.md` |
| Tests (`08`) | Part A checkpoint uses focused engine, API and Unity state-model regressions. Part B uses focused Unity model/localization checks and a release APK smoke pass on Android. | Existing suites and M1-14 device checklist |

## Risks and alternatives

- A short global poll interval would increase traffic throughout play. Schedule a refresh around relevant events and keep the regular polling cadence.
- The smoke APK and deployed content version were not provided. The `40/40` card and magenta rendering need device or deployment reproduction before assigning a cause.
- Approve updates to the affected sections of the protected game-mechanics document `core-instructions/22-game-mechanics.md` along with the behaviour changes, so the recorded mechanics describe the shipped rules.

## Tasks

| ID | Title | Model | Status |
|---|---|---|---|
| CR-0031-T1 | Android smoke test follow-up | O | In review |

Read first: `04` §4 and §18–21; `05` → Commands and Snapshot; `09` → Logistics, Chronicle, Order board, Town management, Game feel and Device testing; `08` → Test-first loop; `19` → content, engine and client recipes.

- **A.** City updates, construction, deliveries and trading above.
- **B.** Android rendering, placement, localization and lighting above.

## Owner approval

- Approved on 2026-12-27. Owner: “I approve the plan, proceed with the fixes.”
