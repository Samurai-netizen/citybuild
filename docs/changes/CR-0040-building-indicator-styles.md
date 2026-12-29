# CR-0040 — Building indicator styles

- **Status:** Proposed
- **Type:** Feature
- **Requested by:** owner · **Date:** 2026-12-29
- **Milestone / era:** M1 / Era I
- **Conflicts with pillars (`22`) or the era rule (`25`):** none

## Problem / goal

Give players control over the appearance of the worker count and storage fill indicators above town buildings.

## Proposal

Add two independent toggles to Settings. Each defaults to off, which keeps the current appearance.

- **Round worker markers.** Show one round marker per worker in place of each square.
- **Continuous storage bar.** Show storage fill as a continuous bar in place of the segmented gauge. Keep the resource icon and the warning color at capacity.

Apply changes to visible buildings immediately and save both choices on the device. Each style uses the same worker count, fill fraction and visibility rules as its current counterpart.

## Acceptance criteria

- [ ] Settings has both toggles, with English and Russian labels. Existing and fresh preference stores show the current styles until the player changes them.
- [ ] The worker toggle changes the shape of the existing markers while preserving the number displayed. The storage gauge keeps its selected style.
- [ ] The storage toggle switches between segmented and continuous fill. Empty, partially filled and full storage are distinguishable, and the worker markers keep their selected style.
- [ ] Each toggle updates visible buildings when the player returns to town and applies to buildings rendered later. Both choices survive an app restart.
- [ ] The toggles fit and remain reachable in the supported Settings layouts. On a phone, check that both alternate styles are legible at normal town zoom.

## Out of scope

- Construction and upgrade progress indicators, worker assignment, storage capacity and storage accounting.

## Impact analysis

| Area | Impact | Files / docs |
|---|---|---|
| Engine (`04`) | Existing display values feed both styles. | |
| Content (`23`, JSON) | The client renders the alternate shapes with existing rendering primitives. | |
| API (`05`) | Preferences are local to the device. | |
| Data / migration (`06`) | Two client preference keys default to off for existing installs. | `SettingsModel`, `SettingsStore` |
| Security (`07`) | Preferences affect presentation only. | |
| Client (`09`) | Bind two localized toggles and apply their values to building status views. | `SettingsScreen`, `Settings.uxml`, localization, `CityView`, `BuildingStatusView` |
| Docs (recipes in `19`) | Document both toggles and their defaults. | `core-instructions/09-unity-client.md`, `docs/modules/CityBuilder.Client.Presentation.md`, `CHANGELOG.md` |
| Tests (`08`) | Verify preference defaults and persistence, toggle independence, and style updates for existing buildings. | Settings and building status tests, phone smoke check |

## Risks and alternatives

- Round markers and continuous fill may be harder to read at small sizes. Check both styles at normal town zoom on a phone.
- A visibility toggle would hide the count or fill entirely. Both proposed styles keep that information available.

## Tasks (filled in after approval)

## Owner approval

- Approved on: —
