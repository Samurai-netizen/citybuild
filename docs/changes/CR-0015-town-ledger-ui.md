# CR-0015 — Rebuild every in-game screen around the town ledger

- **Status:** In progress
- **Type:** Design change
- **Requested by:** owner · **Date:** 2026-12-19
- **Milestone / era:** M1 / Era I
- **Conflicts with pillars (`22`) or the era rule (`25`):** None. All changes concern presentation.

## Problem / goal

The owner asked to “Rework from scratch all UI elements and menus. All of them.” They want angles, new ways of
arranging information inside the menus, and the existing models, pictures and other non-UI work preserved.
They suggested Unity screenshots to check both English and Russian.

The same horizontal row of cards currently serves three different decisions. Building asks what fits and what it
costs. Research asks what a discovery unlocks. Orders ask which goods are missing at a specific Trading Post.
Give each question its own layout. A player opening a building should see what has stopped work and how to fix it.

## Proposal

Use the town clerk's ledger as the visual reference. A dark timber spine carries navigation. Fine ink rules divide
warm paper into lines with aligned quantities. A cut brass corner marks the current entry. A vermilion margin mark
and a short explanation flag a problem beside the affected value. Reserve solid green for the action that advances
the current choice. Use the existing Pogost Display and Nunito fonts, item illustrations and merchant portraits.
Use square edges, stepped corners, narrow rectangular gauges and straight dividers throughout. Remove rounded
frames, pill controls and circular badges from the rendered interface. Keep their source files intact.

| Surface | What the player sees and does |
|---|---|
| Map and navigation | Town name, era and connection share a masthead. A ruled inventory strip aligns city totals above hourly changes. Workers and builders occupy a separate tally. Current research and the Chronicle goal read as bookmarks on the map edge. Build, Research and Orders share a bottom index with a clear active mark and a count beside Orders. |
| Building inspector | Name, level, current work, time and blocking reason lead. Group the recipe, worker stepper and live rate preview together so the result changes beside the control. Follow with local stock, remaining needs and trips. Put Send beside goods. Show upgrade cost, time and gain together. Separate Move and Demolish from routine work. |
| Special buildings and sites | Give construction needs and queue position the first lines at a site. Lead with the waiting project at the Scriptorium. A Trading Post opens its own board. At a station, group stamina, route, deliveries and cancellation by courier. Omit irrelevant sections and reclaim their space. |
| Build | A vertical catalogue shows illustrated entries with names and costs. Selecting one reveals its footprint, requirements, build time and placement action alongside it, or directly below on a narrow phone. Locked entries name the research. Give Roads and Decorations their own labelled entries, show owned and placed counts, and put Rename with the town name. |
| Research | Pin the current project, progress, goods still needed and cancellation above an era syllabus. Arrange discoveries by prerequisites with indented branches and explicit dependency names. Selecting a topic reveals the effect first, then time, cost, any blocker and Finance. |
| Orders | Use a merchant register with reward and readiness per line. Open a consignment to compare held and requested quantities in aligned columns, with Send on each short line. Keep Fulfil beside the total and Dismiss separate. Reserve a dated line for the caravan without Dismiss. Show refill times for empty slots. |
| Chronicle and return report | Chapter headings divide a vertical record of goals. Align progress and rewards with Claim. On return, lead with elapsed time and completions, group production, consumption and transfers by good, then show courier fatigue and recovery. |
| Placement, roads, trips and routes | Keep the map usable. A compact edge bar shows the selection, cost or loads and the reason a command is unavailable beside its action. The route editor uses numbered stops separated by travel times, aligned take and put rows and a fixed save area. Preserve ordering, revert and cancellation. |
| Settings and dialogs | Group language, sound, haptics, notifications and support into indexed rows. Pair each value with its controls. Put consequences, refunds or validation directly above decisions in rename, demolition, decoration, research and courier prompts. |
| Feedback and world UI | Redraw progress, storage, worker and stall indicators above buildings as straight gauges, ticks and flags. Rework timers, counters, reward destinations, completion banners, toasts, connection status, retry and fatal error views. Keep transient messages clear of the active controls. |

In landscape, keep the index and selected entry side by side where space permits. In portrait, expand details in
reading order and bring the selection into view. Preserve selection by identity through refresh, rotation and language
switching. When an entry disappears, clear or replace its selection without dispatching a command.

## Acceptance criteria

- [x] Review every runtime UXML template, every control built in C#, the world indicators and the kit gallery.
  The new shared kit covers normal, focused, pressed, disabled, busy, selected, empty and error states.
- [x] All surfaces above use the new geometry and hierarchy. Verify a stalled producer, waiting site, busy courier
  station, locked discovery, short order, caravan and completed goal. Existing actions, reasons and confirmations remain reachable.
- [x] Switching menus closes the previous one. Touch targets stay at least 32 units, standard actions 40 and main
  actions 48, with 8 between targets. Respect safe areas, one scroll axis per view and map input outside editing panels.
- [x] Check Unity captures in English and Russian, portrait and landscape, on 19.5:9 and 20:9 phones.
  Exercise long names, maximum displayed counts, live timers and language changes with a menu open.
  No clipped text, overlap, missing glyphs, obscured actions or hidden final rows. Record the checks and any gaps.
- [x] Preserve every existing model, texture, illustration, icon, font and audio file. Preserve simulation, commands,
  localization coverage, sound and haptic triggers. Verify the diff and run relevant Unity tests.

### Verification scope

Unity 6000.3.25f1 passed 1,781 EditMode and 210 PlayMode tests. The Editor review used 112 offscreen
renders of 14 fixture views plus eight synthetic long-name examples. The panel aspect ratios approximate
19.5:9 and 20:9 in both orientations. PlayMode exercises language switching and the maximum inventory value.
Some states, including queued work and expiries, have automated coverage only. The flat fixture background
leaves roof visibility, simultaneous overlays and physical safe areas for the device review in `client/README.md`.

## Out of scope

New art, packages, mechanics, economy changes, new server data, alterations to town scenery or character motion,
Unity Editor tools outside the kit gallery, the handbook site's appearance and the server panel.

## Impact analysis

| Area | Impact | Files / docs |
|---|---|---|
| Engine (`04`) | Read existing display state and timing only | No shared code changes |
| Content (`23`, JSON) | Use existing costs, effects and unlocks | No content changes |
| API (`05`) | Preserve command intent, pending states and retries | No contract changes |
| Data / migration (`06`) | Selection stays local to the view | None |
| Security (`07`) | Server still validates every action | None |
| Client (`09`) | Rebuild UI Toolkit hierarchy, styles, bindings, localized labels and status displays on Unity 6000.3.25f1 | `Resources/UI/`, `Presentation/`, `Editor/UI/` under `client/CityBuilder/Assets/_Project/` |
| Docs (recipes in `19`) | Replace the rounded shape rule and describe the new layouts and checks | `09`, `docs/assets/STYLE.md`, `docs/how-to/ui-kit.md`, `docs/how-to/add-ui-screen.md`, `docs/modules/CityBuilder.Client.Presentation.md`, `client/README.md` |
| Tests (`08`) | Test selection, refresh, command routing and layout constraints first. Review pure appearance in Unity | EditMode layout, skin, localization and view-model tests, PlayMode flows and building indicators |

## Risks and alternatives

- A colour-only change would leave the three card rows and inspector hierarchy intact. Redesign each view's reading order.
- Existing tests require the old skin sprites to be applied and encode parts of the old hierarchy. Seek explicit
  G-Tests approval for replacing contradictory assertions with checks for the new design. Keep asset loading,
  glyph coverage, target sizes, interaction and state checks intact.
- A long translation can move a control off screen. Let labels wrap above aligned values and expand the row
  before resorting to uniform scaling. Recheck when a live count gains a digit.
- An open order may expire or a building may finish while selected. Exercise both cases with fresh snapshots.

## Tasks

| ID | Title | Model | Status |
|---|---|---|---|
| CR-0015-T1 | Town ledger UI | O | In review |

### CR-0015-T1 — Town ledger UI [MANUAL]

Read first `09` UX rules, `docs/how-to/ui-kit.md`, `docs/assets/STYLE.md` UI, and the acceptance criteria above.
One coordinated kit migration after M1-08 (#119). Each step carries its own layout checks.

- A. Kit and catalogue screens. Tests first for angular controls, one-axis lists, selection, refresh and action routing.
- B. Inspector, map, remaining screens and feedback. Tests first for grouping, safe reach and status indicators.
- [MANUAL] Check the bilingual matrix above with the Unity 6.3 Editor.

## Owner approval

- 2026-12-19, owner in chat, “Approve CR-0015 on Unity 6.3” and “Approve those targeted replacements”
  for tests requiring the old skin or layout, preserving asset, behaviour and accessibility checks.
- “Wait for PR #119 to merge”. Implementation starts from merged commit `0c851862`.
