# BL-20261223-09 · CR-0030-T1 — Keep the reconnect panel steady

- **Status:** Done
- **Task:** CR-0030-T1
- **Branch:** `task/CR-0030-T1-stable-reconnect-panel`
- **Follows:** [PR #151](https://github.com/Samurai-netizen/citybuild/pull/151)

## Sessions

### Session 1 — 2026-12-23 · Codex / GPT-6
- **Plan:** Keep the panel and button at their original bounds through retry and failure.
- **Tests first:** Exercise both startup and in-town retries through their real UI Toolkit layout.

### Session 2 — 2026-12-24 · Antigravity / Gemini Helium (High)
- **Done:** Switched the uncommitted edits onto `task/CR-0030-T1-stable-reconnect-panel`. Fixed the PlayMode test assertion to tolerate UI Toolkit's panel-scale rounding (`48` snapped to `47.5` under `PanelSettings` 400×400 scaling), added Russian retry and status-row overflow coverage, verified affected EditMode and PlayMode suites pass, and closed docs and build log.

## Decisions

| # | Decision | Why |
|---|---|---|
| 1 | Reserve fixed status, feedback and action rows during recovery. Keep the action visible and disabled while pending. | Localized text and progress updates must leave the panel and button geometry steady. |
| 2 | Assert button height within `1` unit of `48` and check `MeasureTextSize` against the reserved message row. | `PanelSettings` scales from 400×400, so `48` snaps to `47.5` in batchmode PlayMode; overflow check guards Russian wrapped copy. |

## Owner input

- “It hapends because the size of the UI box for the button is changing with text changes. Make the box fixed size”.
- “Finish everything, make a PR, update my main folder on my pc so these changes will be included in the build, and clean the leftover branch” (post-merge `main` update and branch deletion follow the owner merge per `core-instructions/18-git-and-ci.md`).

## Docs impact

| Page | Why it could be affected | Result |
|---|---|---|
| `core-instructions/09-unity-client.md`, `docs/modules/CityBuilder.Client.Presentation.md` | Explain steady recovery geometry and disabled action during retry. | updated |
| `client/README.md`, `docs/changes/CR-0030-loading-and-reconnect-screen.md` | Describe what to check during retries. | updated |
| `CHANGELOG.md`, `core-instructions/13-progress.md` | Unreleased entry and resume point. | updated |

## Verification

| Check | Result |
|---|---|
| Red run (before fix, Codex temp run) | Failed: panel shrank from `137.50` to `60.83` during retry (`InTownRetry_KeepsPanelAndButtonBounds`, `StartupRetry_KeepsPanelAndButtonBounds`). |
| Unity EditMode (`ConnectionBannerModelTests`, `SharedLookTests`, `MobileLayoutTests`) | 52 passed, 0 failed. |
| Unity PlayMode (`ConnectionBannerTests`, `ConnectionFlowTests`) | 19 passed, 0 failed (includes Russian retry bounds and status overflow check). |
| `bash scripts/dev/check-docs.sh --base origin/main` | Passed (`check-docs: OK`). |
| `bash scripts/dev/docs-site.sh build` | Passed. |

## Follow-ups

- [MANUAL] Verify retry bounds and Russian copy on hardware in both landscape rotations and portrait preview (`client/README.md`).
- Post-merge: after the owner squash-merges the PR, fast-forward local `main` and delete `task/CR-0030-T1-stable-reconnect-panel`.
