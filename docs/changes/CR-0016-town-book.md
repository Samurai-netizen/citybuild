# CR-0016 — A leather-bound town book and a compact map header

- **Status:** In progress
- **Type:** Design change
- **Requested by:** owner · **Date:** 2026-12-20
- **Milestone / era:** M1 / Era I
- **Conflicts with pillars (`22`) or the era rule (`25`):** None

## Problem / goal

The owner reviewed CR-0015 and found that the interface still looked like an MVP. The flat colours lack character,
the HUD hides too much of the town and the way to close a menu changes from one screen to the next.

## Proposal

1. **The town book.** Set the open pages inside a dark brown leather cover with worn edges and a line of stitching.
   Use a recessed gutter, narrow stacked page edges and irregular ochre shading at the margins. Let the index read
   like the left page and the selected entry like the right in landscape. In portrait, stack sections on one page.
   Give smaller prompts, bars and the HUD the same material treatment. Layer fine fibres into yellowed paper,
   grain into leather and subtle mottling into dyed tabs, buttons, gauges and other coloured surfaces. Keep the
   angular silhouette, existing art and legible ink. Use reusable UI effect code under `27`, with no new art files.
2. **More room for the town.** Reduce the header height in both orientations. Reserve two lines in it for the future
   suggestion. Keep the visible wording below, without a tap action, recommendation logic or an extra panel yet.

   | Language | First line | Second line |
   |---|---|---|
   | English | Here will be a suggestion | on how to improve the city |
   | Russian | Здесь будет подсказка, | как улучшить город |

   Put an information button directly left of Settings. It opens **About this town** / **Об этом городе**.
   Move era and connection state there. Group the town name, current era, connection, research progress and
   current work, workforce and construction figures using existing display data. Leave room to extend the page.
   Remove the successful “Connected - Early Middle Ages - Coins” summary entirely. Keep inventory and coin
   balances, startup progress, offline recovery and actionable errors.
3. **Consistent exits.** Every menu has an X at its upper right, outside scrolling content. In prompts and
   editing tools it takes the existing safe Cancel or Close path. It must never confirm, spend or discard
   a pending command. Required recovery screens keep their recovery actions. When Merchant Orders opens,
   hide the bottom Build, Research and Orders controls and give the page their space. Restore the appropriate
   controls on close, including when switching directly from another menu or the Trading Post.

## Acceptance criteria

- [x] Review all screens and overlays in Unity. Paper, leather and dyed surfaces show texture at phone scale.
  Main pages have clear margins, a binding and visible page edges. Keep all existing pictures, fonts, audio and models.
- [x] Compare the occupied map header height against CR-0015 in portrait and landscape. It is smaller in each.
  Check the two-line placeholder in both languages and the adjacent About and Settings controls.
- [x] About shows live data, follows language and connection changes, and participates in the shared menu group.
  The HUD has no era or online label. The redundant success line never appears, including after reconnect.
- [x] Exercise each X and confirm no unintended action. Orders uses the recovered dock height and restores navigation
  correctly. Verify touch floors, safe areas, scroll reach and map input.
- [x] Capture English and Russian at 19.5:9 and 20:9 and their transposes. Check contrast, long names, totals,
  time changes and clipping. Report any gaps. Run the existing tests and targeted replacements for superseded layout.

In Unity 6000.3.25f1 the HUD measured 64 units on wide phones and 120 on narrow phones. The review used
bilingual fixture captures, live display changes, 14 actual X controls and layout tests. Some views use separate
hosts and a plain backdrop. Physical cutouts, simultaneous overlays and touch feel remain device checks.

## Out of scope

Advice generation or navigation, new gameplay, city levels, server changes, new packages, new game assets
and modifications to existing art. Keep the other M1 feature work separate.

## Impact analysis

| Area | Impact | Files / docs |
|---|---|---|
| Engine (`04`) | Read only existing display state | None |
| Content (`23`, JSON) | Localised UI text only | Client string tables |
| API (`05`) | Existing snapshots and connection state | No contract changes |
| Data / migration (`06`) | Local visibility and navigation only | None |
| Security (`07`) | No new authority, credentials or requests | None |
| Client (`09`) | Material effects, HUD, About, close actions and dock coordination | `Presentation/`, `Resources/UI/`, `Resources/Localization/`, kit gallery |
| Docs (recipes in `19`) | Updated layout, kit, module and review guidance | `09`, style guide, UI how-tos, client README and module docs |
| Tests (`08`) | Exercise live values, small header, dismissals and restoration before implementation | EditMode, PlayMode and UI rule checks |

## Risks and alternatives

- Texture can obscure small text or cost frames. Use stable, shared effects behind the contents and keep variation low in reading areas.
- Old assertions require era and connection labels on the map. Transfer these to About and assert absence on the map.
  Preserve offline, error, behaviour, asset and touch checks.
- A simple hidden dock can leave a blank strip or steal input. Test the actual page bounds and restored controls.
- The owner can approve stacking this work on the open PR #120 or wait for its merge.

## Tasks

| ID | Title | Model | Status |
|---|---|---|---|
| CR-0016-T1 | Town book, compact HUD and About | O | In review |
| CR-0016-T2 | One inventory row and PT Serif | O | In progress |

### CR-0016-T1 — Town book, compact HUD and About [MANUAL]

Read first the proposal, `09` UX, the shared kit and `27` effect code rules.
Test first the menu structure, compact HUD, live About data, startup silence, safe exits and dock restoration.
Implement as one coordinated UI change. Review both languages at phone scale.

## Owner approval

2026-12-20, owner in chat, “Approve CR-0016 and targeted test replacements” and “Keep working on same PR” (#120).


### CR-0016-T2 — One inventory row and PT Serif [MANUAL]

Owner follow-up, 2026-12-20. Keep all eight item icons, amounts and rates in one row even on narrow screens.
Reclaim the unused header space and check the supplied 2414×1322 landscape layout, portrait and both languages.
Use the approved PT Serif Regular and Bold files across the UI with their licence. Keep the existing art intact.
Check HUD geometry, glyph coverage and a representative menu. Open a separate PR based on #120 with owner approval.
