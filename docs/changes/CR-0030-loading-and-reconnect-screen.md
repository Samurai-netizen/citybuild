# CR-0030 — Full-screen loading and reconnect screen

- **Status:** In progress
- **Type:** Feature
- **Requested by:** owner · **Date:** 2026-12-23
- **Milestone / era:** M1 / Era I
- **Conflicts with pillars (`22`) or the era rule (`25`):** none

## Problem / goal

Players need a recognizable startup screen that shows the game is loading. When the client loses its connection, players need a clear way to return to the town.

## Proposal

Use one full-screen view for startup and recoverable connection loss. Reuse the delivered town illustration and Russian wordmark from AR-M1-17. Fill the screen with the illustration. Place the status, progress and recovery action in the upper-left safe area with a small left gutter. Center the title above the action. Keep the version in the lower-left safe area. Use `Погост` in every language and localize the status and action through the existing string tables.

Show a progress bar during startup, driven by completion of authentication, content loading, and initial town setup. On connection loss, show a localized reconnect action on the same screen. A retry shows an in-progress bar and status until the existing startup or connection flow reports the result.

## Acceptance criteria

- [x] On launch, the illustration fills the viewport without stretching or bars. The title reads `Погост` in every supported language, and the current installed app version appears as small plain text in the lower-left safe area.
- [x] The loading bar and localized status appear while startup is pending. The bar advances with completed startup work and the screen dismisses when the town is ready.
- [x] Starting offline or losing connection while playing shows the same illustration, title and version with `Reconnect` in English and `Переподключиться` in Russian. The overlay blocks interaction with the town while displayed.
- [x] Pressing Reconnect starts one attempt. Repeated taps during that attempt have no effect. The progress bar and localized reconnecting status appear during the attempt. The panel and action keep their size and position as the text changes. The action stays visible and disabled until a failed retry makes it available again.
- [x] The overlay dismisses once startup or an in-session retry succeeds and the town is ready. Existing automatic recovery still works, and an incompatible app version still shows its update action.
- [x] Device-reported network loss shows the overlay before the next scheduled poll. The overlay cancels active town gestures and the sender refuses new commands before queuing them while disconnected. Recovery requires a successful server sync. Only the server can apply city changes, and in-flight command retries retain their existing request identifiers.
- [ ] Device checks start with a 20:9 phone (2400 × 1080 landscape reference) in both supported landscape rotations and include a portrait preview. Check crop, contrast, the upper-left gutter, the title and action alignment, the touch target size and a steady action position while pressed.

## Out of scope

- Changes to network retry policy, authentication, server contracts or city simulation.

## Impact analysis

| Area | Impact | Files / docs |
|---|---|---|
| Engine (`04`) | None | — |
| Content (`23`, JSON) | Presentation strings only | `Resources/Localization/strings-*.json` |
| API (`05`) | Reuse existing login, content and city requests | — |
| Data / migration (`06`) | None | — |
| Security (`07`) | Preserve existing authentication and command gating | — |
| Client (`09`) | Shared screen and startup/reconnect state wiring | `GameRoot`, `StartupFlow`, `ConnectionFlow`, UI Toolkit |
| Docs (recipes in `19`) | Describe screen, state transitions and visual verification | Unity client guide, Presentation module, client README |
| Tests (`08`) | Startup progress, retry transitions, localization, input blocking and scene dismissal | Focused EditMode and PlayMode tests, device checks |
| Assets (`27`) | Reuse licensed AR-M1-17 artwork and Russian logo, with a placeholder if the artwork is unavailable | `AR-M1-17`, `feature_graphic.png`, `logo_ru.png` |

## Risks and alternatives

- The illustration was composed for landscape. Preview the crop on narrow aspect ratios and keep title and controls legible against the artwork. If the delivered artwork cannot meet the layout, request a mobile crop through the asset pipeline.
- Network requests can take an unknown amount of time. Use completed startup steps to advance progress and an indeterminate bar while a reconnect request is pending.
- A lost connection and an incompatible version require different actions. Keep the existing update path available when the server requires a newer client.

## Tasks

| ID | Title | Model | Status |
|---|---|---|---|
| CR-0030-T1 | Shared loading and reconnect screen | S | In review |

Read first: `09-unity-client.md` (Runtime structure, UX rules), `08-testing-strategy.md` (Test-first loop, Test tiers), `19-change-recipes.md` (New client screen), `27-asset-pipeline.md` (Delivery), and AR-M1-17.

Part A. Show real startup stages and the recoverable connection states on one shared view. Package the delivered artwork and finish the mobile layout.

Tests first: startup progress follows completed work, connection recovery reuses retry paths, labels resolve in both languages, and the overlay blocks town input while active. Device preview covers artwork crop and safe-area layout.

## Owner approval

- Approved on: 2026-12-23. Owner: “Start task”.
