# CR-0029 — Fix the top HUD layout and resource labels

- **Status:** Proposed
- **Type:** Bug
- **Requested by:** owner · **Date:** 2026-12-23
- **Milestone / era:** M1 / Era I
- **Conflicts with pillars (`22`) or the era rule (`25`):** none

## Problem / goal

The owner reports duplicated and overlapping elements in the city screen's top bar. The resource amount and per-hour rate need a stable layout with a stronger emphasis on the amount.

## Proposal

Show each resource's amount on the first line and its net rate per hour in smaller text directly below, beside a single icon. Use the same alignment across the eight equal-width cells. Trace the masthead and inventory in the game scene to reproduce the reported duplication and fix its source.

Use one visual size for the inventory, worker, builder, resting courier, research, About and Settings icons. Set it to 21.6 UI units, 10% below the current standard 24-unit HUD icon. Keep the existing touch areas for Research, About and Settings.

## Acceptance criteria

- [ ] Each visible masthead element and resource cell appears once and fits its allocated area, including with active research, resting couriers, a long city name and a next-event message.
- [ ] The resource amount stays above the smaller rate as values update. The two labels and icon stay within the cell, even with long amounts or signed rates.
- [ ] HUD icon boxes measure 21.6 × 21.6 UI units in both layouts and preserve the original icon proportions.
- [ ] All eight cells retain equal widths. Safe-area insets and both landscape rotations leave the labels and controls clear. Research, About and Settings still open from their own tap targets.

## Out of scope

- New game artwork, changes to resource calculations, other menus and removal of the temporary landscape lock.

## Impact analysis

| Area | Impact | Files / docs |
|---|---|---|
| Engine (`04`) | None | Existing stock and rate values |
| Content (`23`, JSON) | None | Existing goods and icons |
| API (`05`) | None | Existing snapshots |
| Data / migration (`06`) | None | Existing saves |
| Security (`07`) | None | Client presentation only |
| Client (`09`) | Masthead, inventory cells and toolbar icons | `HudView`, HUD and Settings layouts, shared UI size tokens |
| Docs (`19`) | Describe the revised HUD and phone checks | Unity client guide, Presentation module, release smoke checklist |
| Tests (`08`) | Reproduce the overlap with a focused HUD regression check | `HudLayoutTests`, affected `HudViewTests`, [MANUAL] Device Simulator with narrow and wide safe areas and Russian and English text |

## Risks and alternatives

- The current narrow inventory icon override is 18 units. Sharing the proposed 21.6-unit size across the HUD leaves less text width there. Verify the smallest cells with all eight goods and long stock and rate strings.
- The current chip switches between inline and stacked numbers. Keeping both rows in stable positions avoids a layout change during the stock animation.

## Tasks

To be defined after approval.

## Owner approval

Pending.
