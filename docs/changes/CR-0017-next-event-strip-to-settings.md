# CR-0017 — Move the next-event notification strip from the HUD to Settings (debug)

- **Status:** Superseded (by [CR-0021](CR-0021-walker-facing-and-hud-next.md): owner chose to move `hud-next` into the HUD masthead slot instead of Settings)
- **Type:** Design change
- **Requested by:** owner · **Date:** 2026-12-21
- **Milestone / era:** M1 / Era I
- **Conflicts with pillars (`22`) or the era rule (`25`):** none

<!-- Status values: Proposed | Approved | In progress | Done | Rejected | Superseded.
     Only the owner moves a CR to Approved. No code before that. -->

## Prerequisite / sequencing
- **Wait for PR #124 (`task/M1-08a-ambient-continuity`) and PR #125 (`task/M1-11-notifications`) to be merged into `main`** before implementing or merging this CR. The HUD next-event strip (`hud-next`, `NextEventStripModel`) is introduced by PR #125.

## Problem / goal
PR #125 (`M1-11`) places a passive "Next: ..." notification countdown strip (`hud-next`) on the main map HUD. In play:
1. It overlaps the Chronicle / objective card on the left side of the screen.
2. It clutters the main HUD and reads confusingly to players because it reuses past-tense push-notification copy (e.g. *"Your couriers have paused to rest..."*) alongside a future countdown.
3. The strip is still useful while developing and verifying local notifications, so rather than deleting it outright now, it should live inside the **Settings** menu as a temporary debug readout (to be removed later).

## Proposal
1. **Remove the strip from the main HUD:**
   - Remove `hud-next` from `Hud.uxml`, its styles from `Hud.uss`, `NextEventName` / binding from `HudView`, and `NextEventText` / `SetNextEvent` from `HudModel`.
   - Stop `GameRoot` from pushing next-event text into `HudModel`.
2. **Show the readout inside Settings (debug):**
   - Add a read-only debug row/label inside the **Notifications** section of `Settings.uxml` (styled in `Settings.uss` so it wraps cleanly within the existing single-direction vertical `ScrollView` without horizontal scrolling, per OD-17).
   - Expose the formatted next-event text on `SettingsModel` (e.g. `NextEventText` + `SetNextEvent`), fed from `GameRoot` using `NextEventStripModel.Format(_notifications.Schedule.Events, city.Clock)` when the city snapshot or notification schedule updates.
   - Hide the row (or display a clear empty state) when no upcoming event is scheduled, and label it clearly as a temporary debug readout in code comments so it can be cleanly removed later.
3. **Keep notification scheduling unchanged:**
   - `NotificationPlanner`, `NotificationCoordinator`, `ILocalNotificationPlatform`, and `NextEventStripModel` remain intact.

## Acceptance criteria
- [ ] The main map HUD no longer renders `hud-next` and does not overlap the Chronicle / objective card.
- [ ] Opening the Settings screen displays the earliest upcoming planned notification event and its countdown inside the Notifications section when an event is scheduled.
- [ ] When no upcoming event is scheduled, the debug readout in Settings is hidden (or shows its defined empty state) without layout shift or errors.
- [ ] The Settings screen still scrolls vertically only (`ScrollViewMode.Vertical`) and fits target phone viewports (iPhone XR and newer, OD-18) with no clipped or overlapping text.
- [ ] `NotificationPlanner` scheduling, quiet hours, toggles, and notification tap routing behave identically to M1-11.
- [ ] EditMode tests cover `SettingsModel.SetNextEvent` and the moved strip formatting/layout; `HudModel` and `NextEventStripTests` are updated accordingly.

## Out of scope
- Permanently removing the debug readout (will be done in a later pre-release cleanup).
- Changing notification scheduling rules, quiet hours, or Android notification channels (`M1-11`).
- Rewriting push-notification body copy in `strings-en.json` / `strings-ru.json`.
- Any server, simulation, or content JSON changes.

## Impact analysis
| Area | Impact | Files / docs |
|---|---|---|
| Engine (`04`) | None | — |
| Content (`23`, JSON) | None | — |
| API (`05`) | None | — |
| Data / migration (`06`) | None | — |
| Security (`07`) | None | — |
| Client (`09`) | Remove `hud-next` from HUD; add debug next-event readout to Settings screen and wire via `GameRoot` | `Presentation/Hud/HudModel.cs`, `Presentation/Hud/HudView.cs`, `Resources/UI/Hud.uxml`, `Resources/UI/Hud.uss`, `Presentation/Settings/SettingsModel.cs`, `Presentation/Settings/SettingsScreen.cs`, `Resources/UI/Settings.uxml`, `Resources/UI/Settings.uss`, `Presentation/Bootstrap/GameRoot.cs`, `Resources/Localization/strings-en.json`, `Resources/Localization/strings-ru.json` (if a debug label key is added) |
| Docs (recipes in `19`) | Update client architecture and presentation module docs to reflect the strip moving from HUD to Settings (debug) | `core-instructions/09-unity-client.md`, `docs/modules/CityBuilder.Client.Presentation.md` |
| Tests (`08`) | Update EditMode tests for HUD/Settings models and layout | `Tests/EditMode/Presentation/Notifications/NextEventStripTests.cs`, `Tests/EditMode/Presentation/Settings/SettingsModelTests.cs`, `Tests/EditMode/Presentation/SettingsLayoutTests.cs` |

## Risks and alternatives
- **Alternative 1 — Delete the strip immediately:** loses quick in-app visibility of the next scheduled notification while testing M1-11 on device. Moving it to Settings keeps debug visibility without polluting the HUD.
- **Alternative 2 — Keep it on the HUD and reposition it below the Chronicle card:** still leaves debug-oriented notification text on the main gameplay screen and competes for vertical space on landscape phone viewports.
- **Risk — Merge conflicts with PR #124 / PR #125:** mitigated by strictly waiting until PR #124 and PR #125 are merged into `main` before branching and implementing this CR.
- **Risk — Forgetting to remove the debug readout before release:** mitigated by marking the UI element/comment clearly as temporary debug UI and tracking removal in the pre-release polish checklist.

## Tasks
| ID | Title | Model | Status |
|---|---|---|---|
| CR-0017-T1 | Move the next-event notification strip from the HUD to Settings (debug) | S | Todo |

## Owner approval
- Approved on: 2026-12-21 ("I approve. Do not run too much test, as I will give you much more details to work on before we will close this task")
