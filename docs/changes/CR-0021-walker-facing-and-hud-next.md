# CR-0021 — Fix courier walker 180° rotation and move HUD next-event strip into masthead

- **Status:** Done
- **Type:** Bug
- **Requested by:** owner · **Date:** 2026-12-21
- **Milestone / era:** M1 / Era I
- **Conflicts with pillars (`22`) or the era rule (`25`):** none

## Problem / goal
Two client issues observed during live Unity playtesting:
1. **Couriers walk backwards (180° rotated):** Blender's `_person` (`courier.fbx`, `worker.fbx`) faces `+Y`, which `art/blender/lib.py` exports to Unity as `-Z`. `WalkerView.Place` orients `_root` toward `+Z` along the walk direction without counter-rotating `Body`, so couriers and workers walk backwards with their backpack in front.
2. **HUD next-event strip overlaps the Chronicle goal card:** `hud-next` was placed below `hud-panel`, overlapping the top-left Chronicle card (`Build a Stonemason's Yard`). Meanwhile, the HUD masthead reserved a free slot (`hud-suggestion`) showing placeholder text (`"Here will be a suggestion on how to improve the city"`). This supersedes `CR-0017` (which had proposed moving `hud-next` into Settings).

## Proposal
1. Rotate the instantiated walker `Body` transform 180° around Y inside `WalkerView` so the model's front aligns with `_root`'s `+Z` travel direction and `Anchor_Load` trails behind the walker.
2. Move `hud-next` into the HUD masthead (`hud-meta`) in place of `hud-suggestion`, remove the placeholder `hud-suggestion` element and its unused EN/RU localization key, and style `.hud-next` to fill the free masthead space cleanly without overlapping the Chronicle card.

## Acceptance criteria
- [x] Walking couriers face their travel direction with `Anchor_Load` trailing behind `_root` (covered by PlayMode test `CityWalkersTests.Courier_FacesWalkingDirection_WithLoadAnchorBehindRoot`).
- [x] `hud-next` sits inside `hud-masthead` in place of `hud-suggestion`, does not overlap the Chronicle goal card, and hides when empty (covered by `HudLayoutTests` and `HudViewTests`).
- [x] Unused `hud.suggestion` localization key removed from both `strings-en.json` and `strings-ru.json`.

## Out of scope
- Re-exporting FBX art assets (no art edits per OD-22).
- Changing notification scheduling or copy (`M1-11`).

## Impact analysis
| Area | Impact | Files / docs |
|---|---|---|
| Engine (`04`) | none | — |
| Content (`23`, JSON) | none | — |
| API (`05`) | none | — |
| Data / migration (`06`) | none | — |
| Security (`07`) | none | — |
| Client (`09`) | `WalkerView` body rotation; `Hud.uxml` / `Hud.uss` masthead slot; remove `hud.suggestion` from EN/RU string tables | `WalkerView.cs`, `Hud.uxml`, `Hud.uss`, `strings-en.json`, `strings-ru.json` |
| Docs (recipes in `19`) | Update client spec, Presentation module doc, supersede CR-0017, build log, progress, changelog | `09-unity-client.md`, `CityBuilder.Client.Presentation.md`, `CR-0017`, `CR-0021`, `13-progress.md`, `CHANGELOG.md` |
| Tests (`08`) | New PlayMode facing test; updated HUD layout and view tests | `CityWalkersTests.cs`, `HudLayoutTests.cs`, `HudViewTests.cs` |

## Risks and alternatives
- Alternative: rotate `courier.fbx` and `worker.fbx` in Blender and re-export. Rejected: requires modifying art assets (prohibited for AI coders under OD-22) and risks diverging `FallbackLoadPosition` on workers. Rotating `Body` in `WalkerView` is zero-cost, keeps `_root`'s forward vector standard (`+Z`), and fixes both couriers and trip workers consistently.

## Tasks (filled in after approval)
| ID | Title | Model | Status |
|---|---|---|---|
| CR-0021-T1 | Fix walker 180° orientation and move `hud-next` into masthead | O | Done |

## Owner approval
- Approved on: 2026-12-21 — requested directly by the owner: "Couriers are walking 180 degrees rotated (walking backwards). With the model orientation. Also, move the row with "next event" to the free block of space instead of "here will be a suggestion on how to improve the city"".
