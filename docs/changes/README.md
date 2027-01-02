# Change Requests (CRs)

Every feature, design change, process change or bug that isn't part of the current plan task enters the project
as a CR. That's how the owner keeps control over what gets built (`core-instructions/15-change-control.md`).

**Flow:**
1. The owner has an idea.
2. The AI writes `CR-NNNN-<slug>.md` from `TEMPLATE.md` (status Proposed, no code). Claude Code: `/change-request <idea>`.
3. The owner approves (status Approved) or rejects it.
4. The AI adds tasks `CR-NNNN-T1…` inside the CR.
5. Each task runs through the session protocol (`/start-task CR-NNNN-T1`).
6. When every task is merged, the CR is Done.

`check-docs.sh` requires every CR file to be listed here and to have a valid status line.

## Index
| CR | Title | Type | Status |
|---|---|---|---|
| [CR-0001](CR-0001-start-pass-repeats.md) | A start frees cap room: the start pass repeats until nothing starts | Bug | Done |
| [CR-0002](CR-0002-docs-site.md) | Project handbook: a Docusaurus site over the docs, kept current by every task | Process | Done |
| [CR-0003](CR-0003-code-documentation.md) | Code documentation: every file and every declaration described, and checked | Process | Done |
| [CR-0004](CR-0004-code-audit-fixes.md) | Whole-code audit: bugs, edge cases and security fixes | Bug | Done |
| [CR-0005](CR-0005-era1-art-in-client.md) | Era I art in the client: models, palette and UI icons | Feature | In progress |
| [CR-0006](CR-0006-server-panel-goods.md) | Server panel: add or remove goods on the test account | Feature | Approved |
| [CR-0007](CR-0007-ui-visual-pass.md) | UI visual pass: smaller, tidy, consistent | Design change | Approved |
| [CR-0008](CR-0008-logistics-rework.md) | Logistics rework: goods stored in buildings, couriers, routes and roads | Design change | In progress |
| [CR-0009](CR-0009-player-metrics.md) | Player metrics: what players did, how many reached each checkpoint, where they stop | Feature | Done |
| [CR-0010](CR-0010-workflow-v2.md) | Workflow v2: tests first, focused test runs, a token budget, asset requests | Process | In progress |
| [CR-0011](CR-0011-m1-real-game.md) | M1: from a tech demo to a game (direction and plan, `docs/plan/M1-PLAN.md`) | Design change | Approved |
| [CR-0012](CR-0012-courier-stamina-research.md) | Courier stamina as a research (balance report 1, P3) | Design change | Approved |
| [CR-0013](CR-0013-builder-queue.md) | Builder queue: orders wait for a free builder instead of being refused | Design change | Done |
| [CR-0014](CR-0014-ui-kit.md) | UI kit: one set of components for every screen, and smaller touch targets | Design change | In progress |
| [CR-0015](CR-0015-town-ledger-ui.md) | Rebuild every in-game screen around the town ledger | Design change | Done |
| [CR-0016](CR-0016-town-book.md) | A leather-bound town book and a compact map header | Design change | In progress |
| [CR-0017](CR-0017-next-event-strip-to-settings.md) | Move the next-event notification strip from the HUD to Settings (debug) | Design change | Superseded |
| [CR-0018](CR-0018-cloud-frontier.md) | Living cloud cover over undiscovered land | Design change | In progress |
| [CR-0019](CR-0019-wider-map.md) | Four-row cloud transition and larger playable map | Design change | In progress |
| [CR-0020](CR-0020-fix-unity-compile-errors.md) | Fix Unity EditMode test compiler errors from M1-12 | Bug | Done |
| [CR-0021](CR-0021-walker-facing-and-hud-next.md) | Fix courier walker 180° rotation and move HUD next-event strip into masthead | Bug | Done |
| [CR-0022](CR-0022-ci-path-filter-and-nuget-cache.md) | Path-filter the CI server job and cache NuGet packages | Process | Done |
| [CR-0023](CR-0023-phone-smoke.md) | Android smoke fixes for map overlays, naming and orientation | Bug | In progress |
| [CR-0024](CR-0024-era1-playtest.md) | Era I playtest changes | Design change | In progress |
| [CR-0025](CR-0025-parallel-ci.md) | Run server checks in parallel | Process | In progress |
| [CR-0026](CR-0026-town-lighting.md) | Town day and night lighting | Design change | Done |
| [CR-0027](CR-0027-drifting-cloud-shadows.md) | Drifting cloud shadows across the map | Design change | In progress |
| [CR-0028](CR-0028-trading-post-stock-and-small-orders.md) | Trading Post stock and smaller merchant orders | Design change | In progress |
| [CR-0029](CR-0029-top-hud-layout.md) | Fix the top HUD layout and size the Chronicle button | Bug | In progress |
| [CR-0030](CR-0030-loading-and-reconnect-screen.md) | Full-screen loading and reconnect screen | Feature | In progress |
| [CR-0031](CR-0031-android-smoke-follow-up.md) | First Android smoke test follow-up | Bug / Design change | In progress |
| [CR-0032](CR-0032-trading-post-order-headroom.md) | Reserve Trading Post capacity for every order | Design change | In progress |
| [CR-0033](CR-0033-building-shadow-clarity.md) | Building shadow clarity | Bug | In progress |
| [CR-0034](CR-0034-second-smoke-test.md) | Second Android smoke test | Bug / Design change | In progress |
| [CR-0035](CR-0035-tile-discovery.md) | Worker-led tile discovery | Design change | In progress |
| [CR-0036](CR-0036-telegram-offline-time-skip.md) | Offline time skip through Telegram | Feature | In progress |
| [CR-0037](CR-0037-relay-monitoring.md) | Relay server monitoring console | Feature | In progress |
| [CR-0038](CR-0038-scriptorium-staffing.md) | Scriptorium staffing and upgrades | Design change | In progress |
| [CR-0039](CR-0039-upgrade-from-local-stock.md) | Supply a building upgrade from local stock | Feature | Approved |
| [CR-0040](CR-0040-building-indicator-styles.md) | Building indicator styles | Feature | Proposed |
| [CR-0041](CR-0041-tutorial-character-guides.md) | Tutorial character guides | Feature | In progress |
| [CR-0042](CR-0042-era1-progression.md) | Era I progression from camp to free town · [AI plan](CR-0042/ai-plan.md) | Design change | Approved |
| [CR-0043](CR-0043-town-ui.md) | A new UI set for every game screen | Design change | In progress |
