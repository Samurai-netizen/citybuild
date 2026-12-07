# CR-0014 — UI kit: one set of components for every screen, and smaller touch targets

- **Status:** Done
- **Type:** Design change
- **Requested by:** owner · **Date:** 2026-12-07
- **Milestone / era:** M1 (between M1-05 and M1-06, before the M1-07 skin) / Era I
- **Conflicts with pillars (`22`) or the era rule (`25`):** none. It changes how screens are built and how big their buttons are, not
  what the player can do. It replaces the owner's choice of decision 048 (a 48 unit touch target).

<!-- Status values: Proposed | Approved | In progress | Done | Rejected | Superseded.
     Only the owner moves a CR to Approved. No code before that. -->

## Problem / goal
The owner, 2026-12-07: "I think you should come up with a standardized UI design style to reuse each time, and to achieve consistency in
design, also to save tokens on designing UI from scratch each time. By the way, I think that you should set a smaller number as a
standard for "touch areas", because current 48px is way too big and uses too much of the screen space."

What exists today (CR-0007, CR-0008-T2): `UI/Common.uss` has colour, font, spacing and radius tokens and a few shared classes (`btn`
with five roles, `panel-parchment`, `sheet`, `chip-dark`, `ribbon`, `themed-scroll`). `SharedLookTests` keeps colours and font sizes out
of the screens' own stylesheets. What is missing:
- **No sizes.** Screen stylesheets hold 61 size literals (widths and heights; 83 was first counted with border widths) of their own; every screen chose its own card, row, icon and
  bar sizes. The order board needed a second pass ("scale down some elements by a lot") because of it.
- **No components above the button.** A sheet header with a close button, a card, a goods row, a stepper, a progress bar, a badge and the
  bottom action bar (placement, road, trip) are built again in each screen, a little differently each time.
- **A class used but never defined:** `btn--secondary` (inspector, the build menu's Roads, the road and trip bars) draws as a plain wood
  button (M1-05 Follow-ups). Nothing checks that a class a layout uses exists.
- **Touch size drift:** the docs say 48 (`09`, `docs/assets/STYLE.md`, `docs/how-to/add-ui-screen.md`, decision 048,
  `art/ui/preview/check-ui-rules.py`), `Common.uss` says 52, and the order board already went under it by hand (Fulfil 44, Send 26).
- **No page to read.** A coder making a screen reads `09`, the how-to and several stylesheets, then designs. That costs tokens every
  time, and each result looks a little different.

## Proposal
### 1. Smaller touch targets (owner's request)
One panel unit is about one dp on a phone (M0-59), so these are dp.

| Token | Today | Proposed | Used for |
|---|---|---|---|
| `--touch` | 52 (docs: 48) | **40** | every standard button: dock, sheet actions, dialog buttons, bar buttons |
| `--touch-sm` | (none) | **32** | compact buttons inside a card or a row: Fulfil, Dismiss, Send, stepper − and +, close × |
| floor | 48 | **32** | nothing tappable is smaller than `--touch-sm`; two tappable things sit at least `--sp-2` (8) apart |

The HUD, dock, toast and screen offsets that are derived from the button height (`--hud-height`, `--dock-lift`, `--toast-lift`) follow.
For comparison: Apple asks for 44 pt, Google for 48 dp; many mobile games use 36 to 40. 40 with 8 between targets is the recommendation;
the owner may pick another pair (for example 44 / 36 or 36 / 28) on approval.

### 2. The UI kit
One set of components, in `Common.uss` (and one UXML template for each component made of several elements, in `UI/Kit/`), described on
one page that every screen task reads instead of designing:
- **Sizes as tokens:** button heights (`--touch`, `--touch-sm`), icon sizes (`--icon-sm` 16, `--icon-md` 24, `--icon-lg` 40), card width
  and gap, row height, bar height, badge size. A screen's stylesheet takes sizes from tokens like it already takes colours.
- **Buttons:** `btn` + one role (`--primary`, `--secondary` defined at last, `--gold`, `--danger`, `--quiet`) + an optional size
  (`--sm`, `--icon` square) + `--dock`. Added in T1 at the owner's request (2026-12-07): three sizes to pick from, small `btn--sm`
  32, medium `btn` 40, large `btn--lg` 48 (`--touch-lg`, the one main action of a dialog or a screen).
- **Surfaces:** `sheet` (bottom sheet), `dialog` (centred parchment over a scrim), `panel-wood`, `chip-dark`, `card` (one card shared by
  the build, order and research cards), `box`.
- **Pieces:** `SheetHeader` (title and ×; every sheet the same), `Stepper` (− value +), `Progress` (bar with a fill and a time label),
  `Badge` (a count on a corner), `Pill` (go / warn / stop status), `GoodsRow` (icon, name, amount, `held / asked`), `ActionBar` (a text
  and Cancel / Confirm, above the dock; the placement, road and trip bars become one), `EmptyState` (a line of text and an optional
  button).
- **Screen templates:** every screen is one of four: a **sheet**, a **dialog**, an **action bar**, or **chips over the map** (HUD,
  toasts). The page shows each with its parts, so a new screen is "template + components + its own layout".
- **Rule (in `09` → One look):** a screen uses kit components only. A screen that needs a component the kit lacks adds it to the kit
  (class, page, gallery) in the same task; no look lives in one screen's stylesheet.
- **Gallery:** one Editor-only scene, `KitGallery`, shows every component in its states in portrait and landscape, for the owner's
  [MANUAL] check in the Device Simulator and as the reference picture for the M1-07 skin.

How this saves tokens: a screen task reads one kit page (about 100 lines) and composes, instead of reading several stylesheets and
designing; the M1-07 skin (AR-M1-07: 9-slice panels and buttons) then dresses the kit's ten or so components once, not every screen.

## Acceptance criteria
- [x] `--touch` is 40 and `--touch-sm` 32 (or the owner's numbers), every `btn` is at least `--touch-sm` high, and the derived HUD and
      dock offsets follow (`SharedLookTests`, `MobileLayoutTests`, `check-ui-rules.py`).
- [x] Every class a layout or a C# view adds that starts with a kit prefix (`btn`, `card`, `sheet`, `dialog`, `t-`, ...) is defined in
      `Common.uss` (a new test; it fails today for `btn--secondary`).
- [x] Screen stylesheets write no size literal for height, width, min and max sizes (a new test, like the colour test; an allow-list
      only for the dock and HUD layout numbers it names).
- [x] The kit components and the four screen templates exist, and every existing screen is built from them (no screen-local copy of a
      header, card, stepper, progress bar, badge or action bar).
- [x] One kit page in the handbook; `docs/how-to/add-ui-screen.md` starts from it; `09`, `docs/assets/STYLE.md`, decision 048 (now
      superseded) and the `Common.uss` header say the new touch sizes.
- [ ] [MANUAL] The owner looks at `KitGallery` and at every screen in the Device Simulator (both turns, iPhone XR and a 20:9 Android).
- [x] No behaviour changes: the existing Unity EditMode and PlayMode suites pass unchanged except for the size numbers they check.

## Out of scope
- The medieval skin (9-slice art, AR-M1-07) and Russian text: M1-07, which then styles the kit.
- New screens or new player actions.
- A hit area larger than the visible button (UI Toolkit would need a wrapper element per button; not worth it at 32 and up).

## Impact analysis
| Area | Impact | Files / docs |
|---|---|---|
| Engine (`04`) | none | |
| Content (`23`, JSON) | none | |
| API (`05`) | none | |
| Data / migration (`06`) | none | |
| Security (`07`) | none | |
| Client (`09`) | the kit's tokens, classes and templates; every screen's layout and stylesheet moves onto them; the 40 / 32 sizes | `Resources/UI/Common.uss`, `Resources/UI/Kit/*.uxml` (new), every `Resources/UI/*.uss` and `*.uxml`, the views that build cards in C#, a `KitGallery` scene |
| Docs (recipes in `19`) | the kit page; touch size everywhere it is written | the kit page (new), `09` → UX rules and One look, `docs/how-to/add-ui-screen.md`, `docs/assets/STYLE.md` → UI, `12` decision 048 (superseded by a new decision), `docs/modules/CityBuilder.Client.Presentation.md`, `client/README.md` ([MANUAL] gallery check), `art/ui/preview/check-ui-rules.py` |
| Tests (`08`) | new: kit classes defined, no size literal in screen stylesheets, the touch floor; changed: the size numbers of `SharedLookTests` and `MobileLayoutTests` (a changed requirement, not a loosened test, G-Tests) | `Tests/EditMode/Presentation/SharedLookTests.cs`, `MobileLayoutTests.cs` |
| Plan | two tasks inserted before M1-06; M1-07 part B styles the kit instead of each screen | `docs/plan/M1-PLAN.md` (a note at M1-06 and M1-07) |

## Risks and alternatives
- **Mis-taps.** 40 and 32 are under the platform guidelines (44 pt, 48 dp). Mitigation: 8 between targets, `--touch-sm` only inside
  cards and rows, destructive actions keep a confirm. If the owner finds mis-taps on a device, the fix is two token values.
- **A big diff across every screen** (T2). Mitigation: one screen per step, the layout tests after each, behaviour untouched; the
  owner's [MANUAL] look at the end.
- **Alternative A, fold it into M1-07:** one task fewer, but M1-06 (town management, new screens) would be built the old way and
  moved again weeks later.
- **Alternative B, only the touch sizes and `btn--secondary`:** small, but every new screen keeps being designed from scratch.

## Tasks (filled in after approval)
Split by `16` (approved with the CR):

| ID | Title | Model | Status |
|---|---|---|---|
| CR-0014-T1 | The kit: size tokens and 40 / 32 touch sizes, `btn--secondary`, the components and templates, the tests, the kit page, `KitGallery` | O | Done |
| CR-0014-T2 | Every existing screen moved onto the kit (one screen per step), size literals gone, [MANUAL] owner look | S | Done (this PR; the [MANUAL] look in its review) |

## Owner approval
- Approved on: 2026-12-07, the owner: "approve and start CR-0014" (the proposed 40 / 32 touch sizes and the two tasks as written).
