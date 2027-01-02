# CR-0043 — A new UI set for every game screen

- **Status:** In progress
- **Type:** Design change
- **Requested by:** owner · **Date:** 2027-01-02
- **Milestone / era:** M1 / Era I
- **Conflicts with pillars (`22`) or the era rule (`25`):** None.

## Problem / goal

The owner asked to “develop new UI set for this game. Base elements on "Clash of Clans" game, but with our design code. Change all design elements to this new set”.

Players should be able to spot what they can tap, read their supplies over a busy town and see the cost of the next
action at a glance. Use the reference for bold silhouettes, compact resource counters and tactile feedback.
Keep CityBuilder's angular timber, stitched bindings, brass, ink and warm paper. Use original compositions and existing
CityBuilder art throughout.

## Proposal

Give the interface three distinct depths. Paper lies flat, selected entries sit in a recessed brass frame and controls
stand proud of the timber. Keep the centre of the town clear. Carry the same visual rules into the smallest prompt.

| Element | New treatment |
|---|---|
| Type and icons | Use the installed Cyrillic-capable faces. Set short titles in bold, align quantities to the right and put units beside the quantity. Pair familiar goods pictures with text. Keep small text on solid paper or dark timber away from grain. |
| Buttons and toggles | Give raised buttons a lit upper edge, dark lower lip and stepped corners. On press, sink the face into the lip inside a fixed hit box. Use pine green for the main action, timber for secondary actions, ink on paper for quiet actions and vermilion for destructive actions. Keep an icon control's silhouette clear against the map. |
| States | Mark selection with a brass corner and inset rule. Show a shortfall beside the exact cost with a mark and words. Flatten disabled controls and keep the reason legible. Reserve the button's width for pending feedback. Use a visible focus outline. |
| Frames and navigation | Bind parchment sheets to a narrow leather spine. Put the title on a timber lintel, the close control at its right and scrollable content below it. Use a brass tab for the active chapter, ink rules between entries and a thumb with visible travel on long lists. |
| Small controls | Recess fields and stepper values between raised controls. Give timers and progress bars a dark trough, solid fill and adjacent text. Use square count tabs, stamped status labels and small anchored pointers for hints. |
| Feedback | Use a compact dark strip for brief notices, a paper inset for empty states and a shaded backdrop for modal decisions. Separate information, warnings and failures with both wording and shape. |

### Apply the set across the game

| Surface | Player experience |
|---|---|
| Town and map | Group the eight goods in one timber rail with individual inset counters. Keep rates, worker and builder tallies distinct. Show research and Chronicle progress on edge tabs. Give Build, Research and Orders raised dock keys. Restyle connection, town tools, map labels and building indicators with the same status marks. |
| Build, Research and Orders | Keep the browse and detail split. Lead each record with its picture and name. Align requirements above the action and show the result of building, financing or delivering in the detail area. Keep local stock visibly distinct from city totals. |
| Inspector and logistics | Lead with the building's operating state and its cause. Group workers, production, storage and upgrades with their controls. Repeat the same quantity and status treatments on route stops, courier energy and trip summaries. |
| Placement, roads and trips | Frame previews with a compact bottom tool tray. Keep Cancel apart from the raised confirmation button and show any blocking reason above the tray. |
| Chronicle, tutorial and return | Use chapter tabs for goals, paper for dialogue and a consistent portrait frame for character prompts, first run, welcome back and milestone banners. Keep tutorial targets exposed. |
| System screens | Carry the kit through startup, reconnect, fatal errors, town naming, settings, permission prompts, confirmations and account deletion. Preserve the existing safeguards and distinguish retry from destructive actions. |

For example, opening a short-staffed workshop shows the staffing warning first. The worker count sits in a recessed
slot between two raised keys. A press depresses only the tapped key. A pending assignment keeps the row in place.
When the city snapshot arrives, the tally and status update together.

Use one UI Toolkit kit. Revise `Common.uss`, `UI/Kit/`, `UiKit`, `BookSurface` and the gallery together. Check dynamically
created controls and map overlays as well as UXML. Keep layout in screen stylesheets. Reuse existing assets and
follow the asset request process in `27` for any missing artwork.

## Acceptance criteria

- [x] Account for every runtime layout, template, dynamic control and map overlay in a migration checklist. Verify each against the new set. No legacy screen or parallel theme remains active.
- [ ] The gallery demonstrates every component and applicable normal, focused, pressed, selected, disabled, pending and error state. Pressing a control leaves its target and neighbours stationary.
- [ ] Verify English and Russian in both orientations at 400 × 866 and 400 × 889 panel units and their transposes, including cutouts, long names and large totals. All eight goods remain visible in one row. No clipped commands or overlapping controls.
- [ ] Preserve 32, 40 and 48 dp compact, standard and main targets with at least 8 dp separation. Verify map input outside panels, scroll gestures, close, cancel and back navigation.
- [ ] Verify one tap sends at most one command, browsing sends none, pending actions cannot repeat and failures leave recovery available. Check offline, empty, locked, unaffordable and full-storage cases.
- [ ] Focused kit and affected screen tests pass. Review the rendered gallery and each screen family in Unity and check readability and touch feedback on a phone.

### Verification notes

The [migration checklist](../how-to/ui-kit.md#town-controls-cr-0043) covers the layouts, shared templates and runtime overlays.
The gallery, English and Russian Build and Research views were rendered in both orientations. Additional landscape
checks covered Orders, placement, Inspector, routes, Chronicle, settings, loading and the return report.
The automated tests cover the existing command and navigation flows. Full device checks and the complete matrix
of cutouts, states and translations remain open.

## Out of scope

Gameplay, economy, progression, command contracts, third-party artwork, new fonts, world models, native OS dialogs
and unrelated websites or tools. Preserve the visual identity established by CR-0015 and CR-0016.

## Impact analysis

| Area | Impact | Files / docs |
|---|---|---|
| Engine (`04`) | Display only | Unchanged |
| Content (`23`, JSON) | Existing values and icons | Unchanged |
| API (`05`) | Same commands and retry semantics | Unchanged |
| Data / migration (`06`) | No persisted theme or schema change | Unchanged |
| Security (`07`) | Retain account and consent flows | Unchanged |
| Client (`09`) | Shared kit, runtime screens and gallery | `Resources/UI/`, `Presentation/`, `Editor/UI/` |
| Docs (recipes in `19`) | Update kit usage, visual rules and phone checks during implementation | `09-unity-client.md`, `docs/how-to/ui-kit.md`, `docs/how-to/add-ui-screen.md` |
| Tests (`08`) | Extend shared styling and layout coverage, exercise affected flows | `SharedLookTests`, Unity screen tests and handset smoke |

## Risks and alternatives

- Heavy borders can crowd narrow screens. Draw depth inside existing bounds and compare the busiest HUD and route editor first.
- A palette swap would leave passive labels and actions with similar silhouettes. Validate the depth cues in the gallery before migrating all views.
- Rebuilt rows can miss shared styling. Check a fresh view and the same view after a snapshot refresh.

## Tasks

| ID | Title | Model | Status |
|---|---|---|---|
| CR-0043-T1 | Redesign the town UI across all screens and the gallery | O | In review |

## Owner approval

- Approved on: 2027-01-02. “Approved, proceed with the full UI redesign.”
