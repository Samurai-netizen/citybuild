# CityBuilder art: Era I models

3D models and UI icons for the CityBuilder M0 slice (Era I, Early Middle Ages). They are made by Python scripts in Blender, so
anyone can read, change and rebuild them. The folder came into the repository with CR-0005 (`docs/changes/CR-0005-era1-art-in-client.md`),
which also brings the art into the Unity client, task by task.

![The golden scenario village](previews/city_closeup.png)

## What's here

| Path | What |
|---|---|
| `art/blender/` | The source. `build_all.py` builds everything; `assets_era1.py` buildings, store fills and stockpiles; `assets_common.py` tiles, roads, nature, worker, courier, carried loads and smoke puff; `assets_ground.py` grass and road variants; `lib.py` geometry, moving parts, export, rendering; `palette.py` the colours; `render_ui.py` the 2D icons; `render_previews.py` the lineups, town and motion GIFs |
| `art/MOTIONS.md` | The contract between the art and the client for moving parts (`_Pose` empties, `PartMotions`, `MotionRig`), store fill (`_fill` models, `Fill_<item>_<step>`), chimney smoke (`Anchor_Smoke`, `fx_smoke_puff`), roads (`RoadArms`) and ground variants (`GroundVariants`) |
| `client/CityBuilder/Assets/_Project/Art/Resources/Models/era1/` | Unity-ready FBX, the **only copy**: the M0 buildings at every level of the content (the four producers and the cottage at levels 1 and 2; the courier station at 1 and 2, the scriptorium at 1, the warehouse at 1 and 2), their 8 store-fill models (`*_fill.fbx`), the construction site, and stockpile props (`prop_logs_*`, `prop_planks_*`, `prop_coins_*`) |
| `client/CityBuilder/Assets/_Project/Art/Resources/Models/common/` | Era-independent FBX: the 8 grass tiles (`tile_grass`, `_b`..`_h`), the dirt tile, the 6 road tiles (`road_l1`, `road_l2` and their `_b`, `_c` variants), pine, round tree, bush, rock, flowers, stump, worker, courier, carried loads (`carry_logs`, `carry_planks`), and the smoke puff (`fx_smoke_puff`) |
| `art/textures/palette_era1.png` | The one texture every model uses (128 × 128). The build also copies it to `…/Art/Textures/` |
| `art/previews/` | Renders of every model, the visual v2 lineups (`lineup_buildings.jpg`, `lineup_ground.jpg`, `lineup_props.jpg`), the town (`town.jpg`, `town_closeup.jpg`), the motion contact sheet (`motion_sheet.jpg`) and `motion/*.gif` (plus the earlier `city_golden_scenario.png` and `city_closeup.png`). Git tracks the `.jpg` lineups/town, `motion/*.gif` and the two city `.png` pictures; the build rewrites `models/` |
| `art/ui/` | 2D assets and preview tools: `city_phone.jpg`, `hotspots.json`, `showcase/` (design reference) and `preview/` (`check-ui-rules.py`, `preview.js`, `render-glyphs.js`, `uitk.js`) |
| `client/CityBuilder/Assets/_Project/Resources/UI/Icons/` | The 25 transparent 256 px UI icons (items, workers, builders, research, buildings, research nodes, roads `road_l1`/`road_l2`, `couriers`, `trips`, `reenergize`), the **only copy**: `render_ui.py` writes them there, and the client loads them by name (`UiIcons`) |
| `client/CityBuilder/Assets/_Project/Resources/UI/Glyphs/` | The 8 white 96 px UI glyphs (`alert`, `close`, `done`, `lock`, `makes`, `minus`, `plus`, `time`), written by `art/ui/preview/render-glyphs.js` and tinted by USS |
| `client/CityBuilder/Assets/_Project/Resources/UI/Fonts/` | `Fredoka-SemiBold.ttf`, `Nunito-Bold.ttf` and `Nunito-ExtraBold.ttf` with their OFL licences |

## Survey clouds (CR-0018-T1)
The 16 models in `Models/common/cloud_*.fbx` share the existing palette. Six edge shapes, six broad banks and four wisps
come from `art/blender/clouds.py`. The owner approved this source for CR-0018 only. The standalone command
`blender -b --factory-startup --python-exit-code 1 --python art/blender/clouds.py` exports just these models.
Unity scales the horizontal footprint independently of the crest height and animates the loose pieces.

## Rebuild

Needs Blender 5.2 (an art tool on the artist's machine; CI and the game build do not use it). From the repository root:

```bash
blender -b --factory-startup --python art/blender/build_all.py
```

It rewrites the palette, every FBX (in the Unity project) and every preview, then checks each model. It exits with code 1 if a model
leaves its tile (for producers, also with the largest stockpile at its anchor), goes below the ground, exceeds its triangle budget or
uses another material. Options after `--`: `--only house_l1 sawmill_l2`
(also `lineup`, `city`), `--no-render`. A full build takes about 15 seconds.

The icons and the phone picture come from `blender -b --factory-startup --python art/blender/render_ui.py` (it writes the icons into the Unity project (`Resources/UI/Icons/`) and
`art/ui/city_phone.png`, which git ignores; `city_phone.jpg` is a `sips` copy of it). A render is not byte-identical from run to run,
so run it only when an icon should change, and for new icons only those: `-- --only bld_warehouse res_tally_sticks` renders just the
named icons and skips the phone picture.

## Git

The sources, the palette, the icons, the models and two city pictures are tracked (about 6 MB, 3 MB of it the pictures). The other renders in `art/previews/`
and `art/ui/city_phone.png` are git-ignored: they rebuild in seconds, and each new render would add its size to the history again.
Git LFS for art is decided in M1 (`.gitattributes`).

## Style guide

**The look** follows `core-instructions/21-game-vision.md` → "The look". The style guide of every asset (3D, UI, portraits, audio) is
`docs/assets/STYLE.md` (M1-01); this section is its 3D contract. Chunky low-poly "toy block" buildings: every box has a
small bevel that catches the light, faces are flat-shaded, and the palette is warm. Era I is timber, thatch and plaster. The
reference game (Tap Tap Builder) gives the cheerful, readable feel. The designs are our own, and each era will get its own set.

**Readability first.** Each building shows what it does from the 3/4 camera at a glance:

| Model | Content id | Reads as | Level 2 adds |
|---|---|---|---|
| Cottage | `house` | Half-timbered plaster cottage, thatched roof, stone chimney | An overhanging upper floor, flower box, barrel |
| Woodcutter's Hut | `woodcutter` | Log cabin, chopping block with an axe, log stockpile at the front right | A taller cabin, a thatched lean-to over the stockpile, firewood along the side wall |
| Sawmill | `sawmill` | Plank shed with a shingle roof, a water wheel in a mill race, a log on a trestle with a saw | Taller walls, a loft hatch with a hoist and crate, a chimney, a bigger wheel |
| Trading Post | `trading_post` | Shop with a red-and-white striped awning, a counter with coins and planks, a gold coin sign, a flag | A wider shop, longer awning, second flag, a hand cart of planks |
| Courier Station | `courier_station` | Timber relay house with a blue roof ridge and a blue banner with a gold boot, a rack of packs under a lean-to, a signpost with arrows | Wider and taller, a second rack, a hand cart with a crate |
| Scriptorium | `scriptorium` | Stone study with a steep red roof, tall windows, a small tower with a blue spire, an open book over the door, a bench with books | — (one level in M0) |
| Warehouse | `warehouse` | Long plank barn on a stone base with a big braced double door, crates, a sack and a log pile outside | Taller, a loft door with a hoist and a crate, a plank stack with a crate |
| Construction site | any | Foundation, timber frame, scaffold, ladder, planks, red marker flag | — (used for building and upgrading) |

**Palette.** One 128 × 128 texture of 16 px swatches on an 8 × 8 grid. A face takes a colour by putting its UVs on the centre of
a swatch. Slots never move: a new colour goes into a free slot (grey).

| Slot | Name | Hex | Slot | Name | Hex |
|---|---|---|---|---|---|
| 0 | grass | `#7DB24C` | 10 | plaster | `#F4E8CF` |
| 1 | grass_dark | `#5C9A3B` | 11 | red | `#D4553F` |
| 2 | dirt | `#B98C5C` | 12 | blue | `#4F80B9` |
| 3 | stone | `#B0AA9F` | 13 | window | `#3A3F57` |
| 4 | stone_dark | `#7D786F` | 14 | leaf | `#57A443` |
| 5 | wood | `#C98E54` | 15 | metal | `#C8CDD5` |
| 6 | wood_dark | `#7A4E2D` | 16 | leaf_dark | `#3B7D34` |
| 7 | wood_end | `#EBC88E` | 17 | water | `#6EC1E4` |
| 8 | thatch | `#E5B24C` | 18 | skin | `#F0C08A` |
| 9 | thatch_dark | `#B8862F` | 19 | gold | `#F2C230` |
| 20 | grass_light | `#96C95A` | 27 | foam | `#D2F0F8` |
| 21 | smoke | `#ECE8E1` | 28 | lamp | `#FFD36B` |
| 22 | flower_pink | `#E98AB0` | 29 | stone_light | `#CEC8BC` |
| 23 | flower_purple | `#9C82D4` | 30 | dirt_light | `#CFA777` |
| 24 | iron | `#5A606B` | 31 | grass_warm | `#88B94F` |
| 25 | canvas | `#D9C7A0` | 32 | grass_cool | `#6EA845` |
| 26 | dirt_dark | `#9A6E45` | 33 | grass_dry | `#B4BD5C` |

**Scale and orientation.**
- 1 unit = 1 m = 1 Unity unit, and one grid tile is 1 × 1. A building fills most of its tile (about 85 %, like the reference
  game) but stays within ±0.475 of its pivot, together with its largest stockpile, so neighbours never touch.
- Buildings, the construction site and stockpiles are modelled at 1.0 and exported at 1.2 (`SCALE` in `assets_era1.py`). The
  scale is applied to the vertices, so every transform in Unity stays at scale 1. Tiles, nature and workers keep scale 1.
- The pivot is the tile centre on the ground. A tile's top face is at y = 0, so buildings sit on tiles without an offset.
- The front (door) faces Unity **−Z**: a camera looking along +Z from the south-west sees the front and the west (−X) side.
  Details that matter go on those two sides.
- A worker is about 0.17 tall and a door about 0.2: toy proportions, not real ones.

**Budget.** Buildings ≤ 6,000 triangles, store fills ≤ 1,500, props ≤ 1,500, roads ≤ 2,000, tiles ≤ 1,000, fx ≤ 300. One mesh plus parts that move (`art/MOTIONS.md`), and one
material: a whole city is a handful of draw calls, and washing out a stalled building is a property block on its renderers, not a second material (M0-50: the base colour times 0.65 and a grey emission; the shared material has `_EMISSION` on with an emission of 0.002, which URP needs to keep the keyword).

**Names.** `Models/<set>/<contentId>_l<level>.fbx`, matching the client's lookup by `(typeId, era)` (`09` → UX rules) plus the
level. A new era gets a new set (`era2/`) and its own palette. Props are `prop_<item>_<s|m|l>`. Stockpile
props lie along X and keep the same width at every size (they grow in length and height), so all three fit the same anchor.

**Anchors.** Empty child objects the client finds by name:

| Anchor | On | Used for |
|---|---|---|
| `Anchor_Status` | every building | Status bubble, progress ring and worker pips (above the roof); used since M0-50 |
| `Anchor_Door` | every building | Where workers walk in and out |
| `Anchor_Smoke` | buildings with a chimney | Smoke while producing |
| `Anchor_Stockpile` | Woodcutter, Sawmill | Where the client shows `prop_logs_*` / `prop_planks_*` by stock (empty when there is none) |
| `Wheel` (a mesh) | Sawmill | Turns around its local X axis while producing |

The previews show the medium stockpile and a worker at the door. Those are not part of the building files.

## Using the models in Unity (CR-0005)

The client draws these models since T3 (`core-instructions/09-unity-client.md` rule 3 and Building views). CR-0005 did it in steps:
- **T1 (done):** the folder is in the repository and the FBX files sit in the Unity project.
- **T2 (done):** an editor script (`ArtImportPostprocessor`, `docs/modules/CityBuilder.Client.Editor.md`) sets the texture (Point filter, no compression, no mips,
  Clamp) and the models (scale 1, no cameras or lights, one shared URP Lit material `Art/Materials/M_Palette_Era1.mat` whose Base Map is the palette,
  Smoothness 0.1). Nobody sets these by hand, and the `.meta` files are committed. A new FBX gets all of it on its first import; a rebuild keeps the `.meta` files, because the build only overwrites the FBX files.
  The look check in the Editor is **[MANUAL]** (`client/README.md`).
- **T3 (done):** the client loads the FBX files with `Resources.Load` by `Models/era<N>/<typeId>_l<level>` (that is why they sit in `Art/Resources/Models/`), draws a building from its model, the construction site while it is built or upgraded, the ground from `tile_grass` and the placement ghost from the model, and finds the anchors and `Wheel` by name. A unit test fails when a building type of the content has no model for a level it can reach or a model lacks `Anchor_Status` / `Anchor_Door`. Nothing turns the wheel, shows smoke or grows the stockpile yet (follow-up tasks). `tile_dirt` and the nature models (trees, bush, rock), the worker and the stockpile props are not used by any view yet.
- **T4 (done):** the 15 icons moved to `Resources/UI/Icons/` (one copy, like the models). The same editor script gives them their settings (bilinear, no mips, alpha is transparency), and `UiIcons` finds them by content id: `item_<id>` on the HUD chips, `bld_<typeId>` on the build menu cards, `workers`, `builders` and `research` on the HUD, and `res_<id>` for the research screen (M0-52), which does not exist yet. A test fails for an item, building type or research node of the content with no icon. `bld_construction` is not used yet (M0-50).

## Checked so far
- `build_all.py` passes every check for all 22 models, including the largest stockpile at each anchor, and renders every
  preview (Blender 5.2.3, macOS).
- An exported FBX re-imported into Blender has the expected objects, anchors, parent, UV map, single material and palette
  texture name. The axes are Y up, and the door anchor is on the −Z side.
- The build was re-run from `art/` in the repository (CR-0005-T1, 2026-11-01): all checks pass and the FBX files land in the Unity project.
- Imported into Unity 6000.3.25f1 (CR-0005-T2, 2026-11-01), also from an empty `Library` folder: all 22 models and the palette, without an error. Every
  model's root is untransformed and every renderer uses the shared material; `house_l1` keeps its size and anchors, with the door toward −Z (`ArtImportTests`). A picture rendered in URP
  showed the six checked models with the right colours and sharp swatches.
- The city view draws the models (CR-0005-T3, 2026-11-01): Unity tests of the model for every reachable level of every building type of the content, the anchors, the construction site, the ground, the ghost (a picture of it is between the bare tile and the finished building) and one shared material for the whole city, EditMode 708 / 708 and PlayMode 90 / 90 with a graphics device.
- The status above the buildings (M0-50, 2026-11-01): one rendered frame of eight buildings showed the ring (yellow on a construction site, blue on an upgrade, green on producers), the red, amber and blue bubbles with the workers or the item, one to six pips and the washed-out look of two stalled buildings (the same roof colour went from saturation 0.64 to 0.49); the sizes were set by that picture.
- Visual v2 adopted (CR-0008-T2, 2026-11-08): 57 models (every Era I building reworked with moving parts and `_Pose` empties, 8 `*_fill.fbx` store-fill models, 8 grass variants, 6 road tiles with 4 arms each, worker and courier with limb poses and `Anchor_Load`, `carry_logs`, `carry_planks`, `fx_smoke_puff`, `flowers`, `stump`, `prop_coins_*`), 25 UI icons, 8 UI glyphs and the Fredoka/Nunito fonts imported into Unity 6000.3.25f1; `ArtModelsTests`, `ArtModelsV2Tests`, `ArtImportTests`, `UiIconsTests`, `BuildingDecorTests` and `check-ui-rules.py` pass.
- Full Era I art integrated (M1-09, 2026-12-19): 63 delivered AR-M1-09 FBX models (24 buildings including Quarry, Stonemason, Farm, Windmill, Bakery, Town Hall L1–L3 and L3 upgrades of M0 buildings; 19 store fills; 15 stockpiles; 5 carried loads) and 12 AR-M1-04 Chronicle assets (6 chapter cards, 6 icons) imported into Unity 6000.3.25f1; `PartMotions` adds `Sails`; `PendingAssets` is empty; `scripts/dev/check-assets.sh` verifies all 240 assets across AR-M1-03 through AR-M1-09; `ArtModelsTests`, `ArtImportTests`, `UiIconsTests` and `PartMotionsTests` pass (265/265).
- **Not checked:** the look in the Editor by a person (the [MANUAL] steps in `client/README.md`); a device build (it should contain the models, because they are in `Resources`).

## Owner decisions and open questions
- **Building size on the tile** (2026-10-26): the owner chose to scale buildings up by about 1.2 so they fill their tiles more,
  like Tap Tap Builder. To change it again, edit `SCALE` in `assets_era1.py`; the checks show which details then leave the tile.
- **Folder and copies** (2026-11-01, CR-0005): the folder is `art/`, and the models live only in the Unity project (one copy of the
  FBX files); the build writes them there. The icons moved the same way in T4.
- **Next art:** glyphs for the status bubbles (today a rim colour, a picture and a strike), smoke, and the Era II look (stone and banners).
