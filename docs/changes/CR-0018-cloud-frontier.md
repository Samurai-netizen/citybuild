# CR-0018 — Living cloud cover over undiscovered land

- **Status:** In progress
- **Type:** Design change
- **Requested by:** owner · **Date:** 2026-12-21
- **Milestone / era:** M1 / Era I
- **Conflicts with pillars (`22`) or the era rule (`25`):** No pillar or era change. Changes the visibility rule in `22` under Grid, terrain and land. Owner approved updating that sentence and the mist style guide.

## Problem / goal
Two puffs per tile leave the next river, forest and rocks visible before a survey. The owner wants unexplored land hidden by varied clouds that move in parts and retreat with discovery.

## Proposal
- Show glimpses of terrain through a thin veil and scattered puffs beside open land. Increase horizontal coverage further out with overlapping banks above a solid base. Hide the underlying terrain beyond the fringe. Keep the same low height range throughout.
- Create 16 original low-poly models in the town palette. Six low banks curl along the frontier, six broad formations overlap further inland and four detached wisps move over selected shoulders. Vary orientation, offset, scale and phase by coordinates, independent of hidden terrain. Leave survey stakes readable.
- Let individual wisps drift and crowns rise and settle in slow, staggered cycles. Preserve phase on city refresh and keep still areas between moving ones.
- Follow `CityQueries.IsLandOpen`. On discovery, lift and disperse clouds across the new plot in a short wave from the old boundary. Shape the remaining banks around the new boundary. Loading a saved town starts with the correct land exposed.
- Use the existing asset pipeline for specifications, provenance and checks. Owner granted a one-task exception to OD-22 for Codex to produce only these models and their source. No permanent rule changes.

## Acceptance criteria
- [x] Only the fringe lets terrain show. No terrain-specific placement or road previews disclose a closed tile. Adjacent open land remains usable.
- [x] All 16 assets resolve. The bank varies in density and silhouette across the map. Moving parts loop continuously without visible jumps, exposing deeper terrain or restarting on ordinary snapshots.
- [x] Each survey reveals only its own land, updates the frontier and leaves no stale cover. Reopening the city and completing the last survey work.
- [x] Existing stakes, camera limits, gameplay and server checks remain intact. Animation has no per-frame object creation. Verify with focused Unity tests and a visual check at near and far zoom.

## Out of scope
- New exploration mechanics, hiding content files from inspection, changing research or costs, weather, unrelated art and new dependencies.

## Impact analysis
| Area | Impact | Files / docs |
|---|---|---|
| Engine (`04`) | Read existing land access only | No changes |
| Content (`23`, JSON) | Same plot definitions and progression | No changes |
| API (`05`) | Same commands and responses | No changes |
| Data / migration (`06`) | Derive visibility from existing research | None |
| Security (`07`) | Visual concealment only. Client still receives map data | No changes |
| Client (`09`) | Cover, frontier, animated reveal and hiding terrain cues | MistView, CityWorld, GroundTiles, ambient effects, placement previews, cloud models |
| Docs (recipes in `19`) | Visibility rule, art contracts, asset request and checks, manual review | `22`, `09`, client and art guides, asset register, Presentation module, build log, changelog |
| Tests (`08`) | Coverage, movement, survey transitions, placement, asset loading | Focused EditMode and visual checks |

## Risks and alternatives
- Taller puffs alone leave gaps at oblique angles. Hide the underlying terrain and keep the base opaque beyond the translucent edge.
- Moving every puff together makes a tiled pattern. Animate only selected pieces and share materials to limit mobile cost.

## Tasks (filled in after approval)
| ID | Title | Model | Status |
|---|---|---|---|
| CR-0018-T1 | Living cloud cover [ASSETS] [MANUAL] | S | In review |

Read first: `09` (map), `27`, `docs/assets/STYLE.md`, `AR-CR-0018-T1.md`. Tests first: load and budget all shapes, hide deep terrain and closed tile hints, verify motion and changing survey boundaries. Then check near and far views.

## Owner approval
- Approved on 2026-12-21. “Approve CR-0018, the visibility rule edit and implementation in #127” and “Yes, create the 16 cloud models”.
- Owner clarification on 2026-12-21. “At first, clouds should let player see some terrain through them, and later the density should be higher, not the hight”.
