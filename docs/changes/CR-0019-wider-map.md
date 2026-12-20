# CR-0019 — Four-row cloud transition and larger playable map

- **Status:** In progress
- **Type:** Design change
- **Requested by:** owner · **Date:** 2026-12-21
- **Milestone / era:** M1 / Era I
- **Conflicts with pillars or era rule:** None. Changes the cloud visibility sentence in protected `22` and the map in `28` and `29`.

## Problem / goal
The first cloud row changes too abruptly into opaque tiles. The owner wants an irregular three-to-four-row gradient, twice the map and uninterrupted clouds beyond it.

## Proposal
- Grow the 18 × 14 map to 36 × 28 (1,008 playable tiles). Preserve every existing coordinate, starting plot, terrain and research unlock. Extend the river, western survey and eastern fields toward positive X and Y. Bump the content version.
- Vary horizontal coverage, offsets and opacity with distance and seeded variation. Leave glimpses near the frontier. Fully conceal the ground by row four without increasing height.
- Continue the existing 16 cloud models into a dense, non-interactive backdrop beyond every map edge. Bound its rendering cost and keep it through the last survey.

## Acceptance criteria
- [x] Every original tile and research area is unchanged. The new map loads with the approved dimensions and consistent terrain and areas.
- [x] Clouds overlap irregularly, covering more terrain over three or four rows. Discovery moves the transition and keeps idle motion continuous.
- [x] Cloud cover beyond the playable area hides the void at camera limits, even with all surveys complete. No off-map input or simulated tiles.
- [x] Check affected map, discovery, camera and placement tests and near and far Unity views.

## Out of scope
- New research, moving existing towns, changing costs, new dependencies or new model files.

## Impact analysis
| Area | Impact | Files / docs |
|---|---|---|
| Engine and security | Existing tile bounds and access rules | No authority changes |
| Content | Larger map and content version | Era I JSON, map docs and fixtures |
| API and data | Existing schema and coordinates | Verify loading and compatibility |
| Client | Frontier falloff and scenery beyond the map | MistView, GroundTiles, CityWorld |
| Docs | Map and visual rules | 09, 22, 28, 29, client and module guides |
| Tests | Replace only obsolete size, single-row and empty-border expectations. Retain the playable-area checks | Unity and affected server tests |

## Risks and alternatives
- Expanding equally on all sides requires migrating saved positions. Keeping the original origin leaves a narrow strip at the north and west. The backdrop meets the shorter gradient there.
- A per-tile sky out to the camera far plane is expensive. Prefer shared geometry and a bounded backdrop.

## Tasks (filled in after approval)
| ID | Title | Model | Status |
|---|---|---|---|
| CR-0019-T1 | Wider map and drifting frontier | S | In review |

Read first: `19` content recipe, `29` map and `09` camera. Test map bounds, unlocks, cloud falloff and backdrop.

## Owner approval
- 2026-12-21. “Go with 36 x 28”. “Approve CR-0019 and those targeted updates”.
