# Build a screen from the UI kit

Every screen is built from one kit (CR-0014): the tokens and classes of `Common.uss`, eight templates in `Resources/UI/Kit/`, and the
helpers of `UiKit` (`Presentation/Ui/UiKit.cs`). Read this page instead of designing a screen. The rule is in
`core-instructions/09-unity-client.md` → One look; the steps of a new screen are in [add-ui-screen.md](add-ui-screen.md).

**The rule:** a screen uses kit pieces only. Its own stylesheet says where things sit (flex, margins from `--sp-*`), and writes no colour,
no font size and no pixel size (`SharedLookTests`). If a screen needs a piece the kit lacks, add the piece to the kit in the same task:
the class in `Common.uss`, a template if it has several elements, a line on this page, and a sample in the gallery.

To see the whole kit: the Unity menu **CityBuilder → UI kit gallery** (Editor only; `Editor/UI/KitGallery.uxml`).

## Town controls (CR-0043)

A raised key has a lit upper edge and a dark lip. Pressing it reverses those edges inside the same hit box.
Keep the green face for the action that advances the current decision. Destructive actions use vermilion.
A brass edge marks selection. A short amount has an underline and a tinted field. Keep the written reason.
The gallery shows focus, press and pending samples alongside live controls. Use the actual button states in views.

### Migration checklist

These groups use the same stylesheet through a screen root or the parent of a cloned template.
For a new screen, check the initial tree and the rows rebuilt after a snapshot.

| Layouts and templates | Shared treatment |
|---|---|
| Hud, HudChip, ConnectionStatus, Toasts | Timber rail, inset counts, status stamps, dark feedback strips |
| BuildMenu, BuildCard, Research, ResearchNode, Orders, OrderCard | Bound pages, brass selection, raised commands, marked shortfalls |
| Inspector, RouteEditor, RouteStop, RouteAction | Timber headings, recessed values and progress tracks |
| PlacementBar, RoadBar, TripBar | Tray with separate confirm and cancel keys |
| Chronicle, ChronicleGoal, CharacterPopup, TutorialOverlay, MomentBanner | Chapter strips, square portrait frames and pointers |
| FirstRunOverlay, TownDialog, WelcomeBack, ReenergizePrompt, Settings | Paper insets, focused fields, framed decisions |
| FatalError, ConnectionBanner | Status strips and recovery keys |
| Kit/ActionBar, Dialog, EmptyState, GoodsRow, Progress, SheetHeader, Stepper, Timer | Shared templates for these same components |
| Dynamic ledger lines, order buttons, worker keys and route stops | Apply the same kit classes after rebuilding |
| BuildingStatusView | StatusArt pairs a dark track with a brass frame and light progress marks |

## 1. Pick the screen's template
| The screen is… | Use | Examples |
|---|---|---|
| a menu the player opens and reads | a **sheet**: `sheet` (or `panel-parchment` under the HUD) with the `SheetHeader` template on top and a one-way `ScrollView` (`themed-scroll`) | inspector, research, Chronicle, order board |
| a question or a report in the middle | the **`Dialog`** template: a shade (`layer layer--center scrim`) and a `dialog` with a ribbon title, a text and buttons | re-energize, welcome back |
| a bar while a flow runs on the map | the **`ActionBar`** template: `layer layer--bottom` and an `action-bar` (it moves above the dock in portrait) | placement, roads, a trip |
| information over the map | **chips over the map**: a `layer` of `chip-dark` chips (`panel-wood` for a tray), a `pill--dark` with a `dot` for a status, a `toast` for a note | HUD, toasts |

A screen that the player opens and closes also joins the `MenuGroup` (OD-16, [add-ui-screen.md](add-ui-screen.md) → Checklist).

### Book surfaces and navigation (CR-0016)

Use `UiRoot.BindAndPadBySafeArea` on a screen root. This sets orientation, applies the safe area and runs
`BookSurface.Apply`. Apply the same helper to new subtrees built after binding. The session cache supplies the
sewn cover, paper, leather, button grain, centre fold and chapter ribbon. Keep coloured USS states underneath
the translucent relief. Use a child for a chapter picture so it can sit on the cloth.

Give each dismissible page an upper-right X outside its scroll views. Exit an unfinished tool through Cancel.
Reserve 76 units below the safe top, or 108 when the usable width is below 680. Keep the eight goods in one row. The info and settings controls sit in
the space reserved by `--town-tools`. The two lines of suggestion text are passive. Opening Orders hides all
three dock buttons until the board closes.

### Town registers

Build, Research and Orders put a `ledger-index` and a `ledger-detail` inside a `ledger-spread`.
Both are vertical scroll views. Landscape puts the selected record beside the index. Portrait puts it below.
Pass the two views to `LedgerIndex`. Call `Add` with stable keys, `Finish` after rebuilding and `Write` for changing
summaries. The active line has a brass edge, a dark fill and light type. Browsing never sends a command.
Keep each command on a visible button in the selected record.

## 2. Sizes
One panel unit is about one dp on a phone (M0-59).

| Token | Value | For |
|---|---|---|
| `--touch` | 40 | every standard button (`btn`) |
| `--touch-sm` | 32 | a compact button inside a card or a row (`btn--sm`, `btn--round`); nothing tappable is smaller |
| `--touch-lg` | 48 | the one main action of a dialog or a whole screen (`btn--lg`) |
| `--sp-1` … `--sp-4` | 4, 8, 12, 16 | gaps and padding; two tappable things sit at least `--sp-2` apart |
| `--icon-sm`, `--icon-md`, `--icon-lg`, `--icon-xl` | 16, 24, 40, 72 | an icon in text, in a row or on a button, on a card, in a panel's header (`icon-sm` … `icon-xl`) |
| `--row-height` | 32 | a goods row |
| `--card-width` | 184 | legacy width token, records now fill their pane |
| `--bar-width`, `--dialog-width` | 360, 400 | an action bar, a dialog (both shrink to the screen) |
| `--wide-width`, `--side-width` | 1080, 460 | the widest a panel in the middle (the inspector) or down the side (the route editor) grows |
| `--chip-min-width` | 112 | minimum width of the Research control in the HUD |
| `--hud-icon-size` | 21.6 | masthead and inventory icon boxes (`hud-icon`) |
| `--dock-width` | 156 / 120 | Build and Chronicle opener width in landscape / portrait |
| `--list-min-height` | 120 | the least a list in a panel keeps when the panel is short |
| `--dot-size`, `--toast-width` | 8, 320 | a status dot; the widest a toast grows |
| `--badge-size`, `--progress-height` | 20, 8 | a badge, a progress bar's track |
| `--hud-height` | 76 / 108 | masthead and inventory plus the gap below them |

## 3. The pieces
| Piece | Classes or template | Notes |
|---|---|---|
| Button | `btn` + a role + an optional size | Roles: `btn--primary` (green, the main action), `btn--secondary` (wood, a second action), `btn--quiet` (cream, Cancel and Close), `btn--gold` (research, the era, a paid action), `btn--danger` (red, remove). Sizes: see **Button size** below; `btn--round` with `glyph glyph-close` (a 32-unit square with its historical class name), `btn--dock`; `btn--picture` a compact button with a picture left of its word (the screen names the picture: Fulfil, Dismiss) |
| Text | `t-title`, `t-heading`, `t-body`, `t-small`, `t-note` (a warning), `t-error` (why an action is refused, the last error), `t-caps`, `t-number`; `ribbon` | PT Serif Bold for headings, buttons and figures. PT Serif Regular for copy. Both support Cyrillic. |
| Surfaces | `sheet`, `panel-parchment` (`panel-parchment--alert`: a red left edge, a warning banner), `panel-wood`, `box`, `box--light`, `chip-dark`, `scrim`, `divider`, `seal` | Straight USS edges and cream glyphs (`Resources/UI/Icons/glyph_*.png`); parchment for panels, wood for HUD/tray, red wax `seal` for moments |
| Tabs | `tab`, `tab--active` | Timber with a brass active face |
| Sheet header | template `SheetHeader`: `kit-title`, `kit-close` | One header for every sheet |
| Card | `card`, `card--active` (going on now), `card--ready` (can be acted on now), `card--done` (finished), `card--locked`, `card__head`, `card__actions` | Orders, buildings to build, research, goals |
| Goods row | template `GoodsRow`: `kit-icon`, `kit-name`, `kit-amount`; `goods-row--short` | An order's goods, a store, a cost |
| Stepper | template `Stepper`: `kit-minus`, `kit-value`, `kit-plus` | The workers of a building |
| Progress bar | template `Progress`: `kit-fill`; `progress--gold` | Set it with `UiKit.SetProgress(bar, done, total)` |
| Timer | template `Timer` (`timer`, `timer__text`): `kit-text`, `kit-fill` | The time left of a job over its progress bar (the inspector). Hide the whole timer while the job has no end. A screen's own bar keeps its names: `SetProgress` finds a fill by `progress__fill` |
| Badge | `badge` (on a button's corner), `badge--inline` (after words) | A count |
| Pill | `pill` + `pill--go`, `pill--warn`, `pill--stop`, `pill--info`; `pill--plain` (cream); `pill--dark` (over the map) | A status word; `pill--plain` a square quantity label (a cost, a time) |
| Dot | `dot` + `dot--go`, `dot--warn`, `dot--stop` (none: nothing known yet) | A status light in a `pill--dark` (the HUD's connection) |
| Toast | `toast` + `toast--success`, `toast--error` | A short note over the map; `ToastHost` makes them |
| Empty state | template `EmptyState`: `kit-text`, `kit-action` | What is not there yet, and the way to get it |
| Action bar | template `ActionBar`: `kit-prompt`, `kit-detail`, `kit-hint`, `kit-buttons` | Put Cancel (`btn--quiet`) before the main action |
| Dialog | template `Dialog`: `kit-title` (`ribbon dialog__title`, across the top of the decision), `kit-text`, `kit-buttons` (`dialog__buttons`) | The shade takes the pointer; quiet first, the one `btn--lg` last |
| Hide | `hidden`; `UiKit.SetShown(element, shown)` | No screen needs a hidden class of its own |

**Button size:** pick one of three, never a height of your own.

| Size | Class | Height, word | Use it for |
|---|---|---|---|
| small | `btn--sm` | 32, `--font-md` | a button inside a card or a row: Fulfil, Dismiss, Send, stepper − and + |
| medium | none (`btn` alone) | 40, `--font-lg` | everything else: sheet actions, bar buttons, dialog buttons, the dock |
| large | `btn--lg` | 48, `--font-xl` | the one main action of a dialog or a whole screen (Collect, Retry, Sign in); at most one on a screen |

The kit's own blocks are named block, block--variant, block__part; a screen's own classes start with the screen's name (`orders-…`).

## 4. Use a template
In a layout, declare it and place an instance, setting texts by part name:
```xml
<ui:Template name="SheetHeader" src="Kit/SheetHeader.uxml" />
<ui:Instance template="SheetHeader">
  <ui:AttributeOverrides element-name="kit-title" text="Order board" />
</ui:Instance>
```
A whole screen (a sheet, a dialog, an action bar) does not place its template as an instance: its layout writes the template's classes
on the screen's own named elements (`layer layer--bottom`, `action-bar`, …), so the full-screen `layer` is the root's child and the
views keep their names (CR-0014-T2, decision 1). Instances are for the small pieces inside it.

In C#, `UiKit.Add(UiKit.Stepper, parent)` clones one and returns its root; find a part inside the clone, `stepper.Q<Button>(UiKit.PlusName)`,
never by a name of the whole screen. A layout comment never contains two dashes (XML forbids it, and Unity then reads the layout only in
part: write "the quiet button", not the class).

## 5. Checks
`SharedLookTests` and `UiKitTests` (EditMode), and `python3 art/ui/preview/check-ui-rules.py` (instant, same rules): no colour, font size or
pixel size in a screen stylesheet (only the three HUD row heights `SharedLookTests.SizeLiteralsAllowed` names); the script reads the
names inside template instances, and the gallery shows every kit block; every kit class used is defined; every button is a `btn` and at least 32; the three button sizes are 32, 40 and 48; every template has its
parts. How it looks is the owner's [MANUAL] check in the gallery (`client/README.md`).
