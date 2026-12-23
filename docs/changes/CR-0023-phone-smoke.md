# CR-0023 — Android smoke fixes for map overlays, naming and orientation

- **Status:** In progress
- **Type:** Bug
- **Requested by:** owner · **Date:** 2026-12-22
- **Milestone / era:** M1 / Era I
- **Conflicts with pillars (`22`) or the era rule (`25`):** none

## Problem / goal
The owner's Android screenshot shows magenta between the clouds and on the selected tile.
On first launch the name dialog lags and Confirm flashes between grey and green. The owner could
only name the town later. The owner also requested a check of database safety for Russian text,
symbols and spaces, stricter character restrictions and a temporary landscape lock.

## Proposal
Check the materials used for the cloud floor and selection in a player build. Keep the name draft and
button state stable through game refreshes. Use the same validation for first launch, later renames and
the API. Require each allowed separator to sit between letters or digits. Keep both landscape rotations
and preserve portrait layouts for later.

## Acceptance criteria
- [ ] On Android, the cloud boundary and selected tile render in their intended colours at near and far zoom.
- [ ] On a fresh town, typing and pausing through refreshes keeps focus and text. A valid name enables
  Confirm steadily. One tap submits once and the accepted name survives reopening the game.
- [x] Names such as `Новый Город`, `Ростов-на-Дону` and `O'Brien` round-trip through PostgreSQL.
  Check parameter binding and how names are displayed and logged. Retain the length and deny-list checks.
- [x] Reject controls, markup, invisible formatting, unsupported symbols and leading, trailing or adjacent
  separators in either dialog and before the server locks or writes the city. Preserve existing stored names.
- [ ] Android starts and resumes in landscape and stays there when turned upright. Either horizontal side works.

### HUD extension (approved 2026-12-22)
- [x] Hide the tutorial glove and fallback arrow on mobile. Keep desktop guidance and mobile advisor text.
- [x] The upper bar reaches the top and both edges. Keep text and controls inside rounded corners and the safe area.
- [x] Align Info and Settings with Research. Tighten the spacing in Research and the upcoming event.
- [x] Centre stock and hourly rates on one line, with larger goods icons. Stack large values with closer rows.
  Show normal, mixed and large value previews.
- [x] Halve the extra space between text lines throughout the game. Keep tap targets and font sizes.

The unchecked items retain physical device verification. Local coverage and preview results are in the build log.

## Out of scope
New art, a schema change, rewriting old names, removing portrait layouts and a general security audit.

## Impact analysis
| Area | Impact | Files / docs |
|---|---|---|
| Engine (`04`) | Tighten the shared separator rule | `TownNameRules` |
| Content (`23`, JSON) | Keep existing length and word rules | No content changes |
| API (`05`) | Clarify single separators and retain `INVALID_ARGUMENT` | `rename-city` |
| Data / migration (`06`) | Verify round trips using the existing column | `cities.town_name` |
| Security (`07`) | Check parameterization, invalid input and text exposure | Rename command and persistence |
| Client (`09`) | Fix map overlays and first-run input, temporarily limit rotation | Unity player, tutorial and town UI |
| Docs (recipes in `19`) | Document validation, device checks and lock | `05`, `07`, `09`, `client/README.md`, `docs/testing/RELEASE-SMOKE.md` |
| Tests (`08`) | Focused rule, API, database and Unity regressions, then phone smoke | M1-14 device checklist |

## Risks and alternatives
- Editor rendering may hide missing player shader variants. Check a built Android player.
- Existing names with adjacent punctuation must still load. Apply stricter checks only to new submissions.
- Verify the keyboard leaves Confirm reachable in landscape.

## Tasks
| ID | Title | Model | Status |
|---|---|---|---|
| CR-0023-T1 | Android phone smoke fixes | O | In review |

### CR-0023-T1
Read first: `05` rename-city, `06` cities, `07` input, `09` city and first run, M1-14 device checklist.
A. Tests first for stable input, separator validation, PostgreSQL round trips, render materials and landscape.
Then fix the shared rules, first-run flow and Android presentation together. Verify the acceptance criteria above.
B. HUD and tutorial hint. Tests first for platform visibility, safe margins, alignment and the amount threshold.
[MANUAL] Check the three layouts with actual UI Toolkit captures.
[MANUAL] Repeat on a phone with a new town and Russian keyboard.

## Owner approval
- 2026-12-22, “Approve CR-0023 and proceed with Unity 6.3”
- “Stack on PR #135 and leave the rescue branch untouched”
- 2026-12-22, “Approve the HUD extension in CR-0023”
- 2026-12-22, “Apply this 50% reduction in gap between text rows to all text in the game”
