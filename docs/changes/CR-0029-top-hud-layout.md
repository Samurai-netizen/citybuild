# CR-0029 — Fix the top HUD layout and size the Chronicle button

- **Status:** In progress
- **Type:** Bug
- **Requested by:** owner · **Date:** 2026-12-23
- **Milestone / era:** M1 / Era I
- **Conflicts with pillars (`22`) or the era rule (`25`):** none

## Problem / goal

The owner reports duplicated and overlapping elements in the city screen's top bar. The resource amount and per-hour rate need a stable layout with a stronger emphasis on the amount. The Chronicle opener is larger than the Build opener.

## Proposal

Show each resource's amount on the first line and its net rate per hour in smaller text directly below, beside a single icon. Use the same alignment across the eight equal-width cells. Trace the masthead and inventory in the game scene to reproduce the reported duplication and fix its source.

Use one visual size for the inventory, worker, builder, resting courier, research, About and Settings icons. Set it to 21.6 UI units, 10% below the current standard 24-unit HUD icon. Keep the existing touch areas for Research, About and Settings.

Reduce the Chronicle opener (`chronicle-tracker`) to the width and height of the Build opener (`build-toggle`). Use the same width and height tokens in both layouts.

## Acceptance criteria

- [ ] Each visible masthead element and resource cell appears once and fits its allocated area, including with active research, resting couriers, a long city name and a next-event message.
- [ ] The resource amount stays above the smaller rate as values update. The two labels and icon stay within the cell, even with long amounts or signed rates.
- [ ] HUD icon boxes measure 21.6 × 21.6 UI units in both layouts and preserve the original icon proportions.
- [ ] All eight cells retain equal widths. Safe-area insets and both landscape rotations leave the labels and controls clear. Research, About and Settings still open from their own tap targets.
- [ ] The Chronicle opener matches the Build opener in both width and height at each layout breakpoint. It still opens the Chronicle, and its title, progress and badge fit inside the button.

## Out of scope

- New game artwork, changes to resource calculations or menu contents, and removal of the temporary landscape lock.

## Impact analysis

| Area | Impact | Files / docs |
|---|---|---|
| Engine (`04`) | None | Existing stock and rate values |
| Content (`23`, JSON) | None | Existing goods and icons |
| API (`05`) | None | Existing snapshots |
| Data / migration (`06`) | None | Existing saves |
| Security (`07`) | None | Client presentation only |
| Client (`09`) | Masthead, inventory cells, toolbar icons and Chronicle opener | `HudView`, HUD, Settings and Chronicle layouts, shared UI size tokens and Build opener reference |
| Docs (`19`) | Describe the revised HUD, Chronicle opener and phone checks | Unity client guide, Presentation module, release smoke checklist |
| Tests (`08`) | Reproduce the overlap with a focused HUD regression check and compare the two opener bounds | `HudLayoutTests`, affected `HudViewTests`, [MANUAL] Device Simulator with narrow and wide safe areas and Russian and English text |

## Risks and alternatives

- The current narrow inventory icon override is 18 units. Sharing the proposed 21.6-unit size across the HUD leaves less text width there. Verify the smallest cells with all eight goods and long stock and rate strings.
- The current chip switches between inline and stacked numbers. Keeping both rows in stable positions avoids a layout change during the stock animation.

## Tasks

| ID | Title | Model | Status |
|---|---|---|---|
| CR-0029-T1 | Fix top HUD layout and the Chronicle opener | S | In progress |

### CR-0029-T1 [MANUAL]

Read first. `09` runtime HUD, Chronicle and UX rules, `08` test-first and test tiers, `14` code documentation, and `19` bug fixes.

Part A. Test the live HUD with long town and event text, busy counters, long resource strings, two layouts and cutouts on either side. Measure the icon boxes and Chronicle and Build buttons before changing the layout. Keep the existing menu actions.

[MANUAL] Check the HUD and Chronicle button with Russian and English text in both landscape rotations and a narrow layout in Device Simulator.

## Owner approval

- 2026-12-23, “Утверждаю CR-0029. Приступай к реализации всех правок”.
