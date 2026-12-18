# AR-M1-09 — Pogost Era I models

The 63 FBX files are laid out at the delivery paths from AR-M1-09.
Copy the archive's `client/` tree into the corresponding Citybuild project
paths. The original `palette_era1.png` is included at the archive root for
standalone inspection. Citybuild uses the existing shared `M_Palette_Era1`
material and 8 × 8 swatch palette. In Blender, relink the image to the
included palette if needed and use Closest interpolation.

## Asset structure

- 24 building models. Static geometry is a single palette mesh. Working
  parts have their own meshes and sibling `_Pose` empties. The building
  pivot is on the ground at the tile center, with the front toward Unity −Z.
- 19 store fills. Each has a transform-only root and one mesh per cumulative
  `Fill_<item>_<step>`. `cut_stone` keeps its full content ID, so its children
  are `Fill_cut_stone_1` and so on. Trading Post and Warehouse represent the
  seven physical Era I goods. Coins are represented by the city purse.
- 15 stockpiles and five carried loads. Each stockpile family extends along
  X and keeps the same width across S, M and L. Each load pivots at its
  base and is sized to the M0 carried-load envelope.
- Windmill FBXs include `Sails` and a quarter-turn `Sails_Pose` sibling. The
  current M0 client motion table needs a `Sails` spin entry during M1-09 so
  it can drive the sails. The source client's documented pose-driven motion
  convention is used throughout.

## Verification

All 63 binary FBXs were re-imported in Blender 4.3.2. Checks covered units,
the one-metre tile footprint, pivots, hierarchy, centered palette UVs, a
single shared material and triangle budgets. Building motion bounds were
sampled at 64 steps per cycle. Unity Editor import remains unverified.

| File | Triangles | Budget |
|---|---:|---:|
| `quarry_l1.fbx` | 1,026 | 6,000 |
| `quarry_l2.fbx` | 1,674 | 6,000 |
| `quarry_l3.fbx` | 2,238 | 6,000 |
| `stonemason_l1.fbx` | 886 | 6,000 |
| `stonemason_l2.fbx` | 1,114 | 6,000 |
| `stonemason_l3.fbx` | 2,738 | 6,000 |
| `farm_l1.fbx` | 2,814 | 6,000 |
| `farm_l2.fbx` | 3,450 | 6,000 |
| `farm_l3.fbx` | 4,822 | 6,000 |
| `windmill_l1.fbx` | 2,470 | 6,000 |
| `windmill_l2.fbx` | 3,358 | 6,000 |
| `windmill_l3.fbx` | 3,454 | 6,000 |
| `bakery_l1.fbx` | 3,826 | 6,000 |
| `bakery_l2.fbx` | 4,710 | 6,000 |
| `bakery_l3.fbx` | 4,958 | 6,000 |
| `town_hall_l1.fbx` | 3,696 | 6,000 |
| `town_hall_l2.fbx` | 5,228 | 6,000 |
| `town_hall_l3.fbx` | 5,772 | 6,000 |
| `house_l3.fbx` | 5,818 | 6,000 |
| `woodcutter_l3.fbx` | 5,068 | 6,000 |
| `sawmill_l3.fbx` | 5,138 | 6,000 |
| `trading_post_l3.fbx` | 5,940 | 6,000 |
| `courier_station_l3.fbx` | 5,872 | 6,000 |
| `warehouse_l3.fbx` | 4,340 | 6,000 |
| `quarry_l1_fill.fbx` | 60 | 1,500 |
| `quarry_l2_fill.fbx` | 60 | 1,500 |
| `quarry_l3_fill.fbx` | 60 | 1,500 |
| `stonemason_l1_fill.fbx` | 192 | 1,500 |
| `stonemason_l2_fill.fbx` | 192 | 1,500 |
| `stonemason_l3_fill.fbx` | 192 | 1,500 |
| `farm_l1_fill.fbx` | 468 | 1,500 |
| `farm_l2_fill.fbx` | 468 | 1,500 |
| `farm_l3_fill.fbx` | 468 | 1,500 |
| `windmill_l1_fill.fbx` | 708 | 1,500 |
| `windmill_l2_fill.fbx` | 708 | 1,500 |
| `windmill_l3_fill.fbx` | 708 | 1,500 |
| `bakery_l1_fill.fbx` | 540 | 1,500 |
| `bakery_l2_fill.fbx` | 540 | 1,500 |
| `bakery_l3_fill.fbx` | 540 | 1,500 |
| `woodcutter_l3_fill.fbx` | 528 | 1,500 |
| `sawmill_l3_fill.fbx` | 524 | 1,500 |
| `trading_post_l3_fill.fbx` | 792 | 1,500 |
| `warehouse_l3_fill.fbx` | 1,296 | 1,500 |
| `prop_stone_s.fbx` | 88 | 1,500 |
| `prop_stone_m.fbx` | 168 | 1,500 |
| `prop_stone_l.fbx` | 208 | 1,500 |
| `prop_cut_stone_s.fbx` | 136 | 1,500 |
| `prop_cut_stone_m.fbx` | 312 | 1,500 |
| `prop_cut_stone_l.fbx` | 400 | 1,500 |
| `prop_grain_s.fbx` | 204 | 1,500 |
| `prop_grain_m.fbx` | 672 | 1,500 |
| `prop_grain_l.fbx` | 1,140 | 1,500 |
| `prop_flour_s.fbx` | 184 | 1,500 |
| `prop_flour_m.fbx` | 456 | 1,500 |
| `prop_flour_l.fbx` | 592 | 1,500 |
| `prop_bread_s.fbx` | 212 | 1,500 |
| `prop_bread_m.fbx` | 632 | 1,500 |
| `prop_bread_l.fbx` | 1,052 | 1,500 |
| `carry_stone.fbx` | 40 | 1,500 |
| `carry_cut_stone.fbx` | 88 | 1,500 |
| `carry_grain.fbx` | 156 | 1,500 |
| `carry_flour.fbx` | 136 | 1,500 |
| `carry_bread.fbx` | 280 | 1,500 |

## Asset credits

Rows for the project's `docs/assets/LICENSES.md`.

| File | Tool / creator | Date | Terms / source |
|---|---|---|---|
| `quarry_l1.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `quarry_l2.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `quarry_l3.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `stonemason_l1.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `stonemason_l2.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `stonemason_l3.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `farm_l1.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `farm_l2.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `farm_l3.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `windmill_l1.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `windmill_l2.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `windmill_l3.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `bakery_l1.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `bakery_l2.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `bakery_l3.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `town_hall_l1.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `town_hall_l2.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `town_hall_l3.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `house_l3.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. Based on Citybuild's M0 models and palette. |
| `woodcutter_l3.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. Based on Citybuild's M0 models and palette. |
| `sawmill_l3.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. Based on Citybuild's M0 models and palette. |
| `trading_post_l3.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. Based on Citybuild's M0 models and palette. |
| `courier_station_l3.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. Based on Citybuild's M0 models and palette. |
| `warehouse_l3.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. Based on Citybuild's M0 models and palette. |
| `quarry_l1_fill.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `quarry_l2_fill.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `quarry_l3_fill.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `stonemason_l1_fill.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `stonemason_l2_fill.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `stonemason_l3_fill.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `farm_l1_fill.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `farm_l2_fill.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `farm_l3_fill.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `windmill_l1_fill.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `windmill_l2_fill.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `windmill_l3_fill.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `bakery_l1_fill.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `bakery_l2_fill.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `bakery_l3_fill.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `woodcutter_l3_fill.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. Based on Citybuild's M0 models and palette. |
| `sawmill_l3_fill.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. Based on Citybuild's M0 models and palette. |
| `trading_post_l3_fill.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. Based on Citybuild's M0 models and palette. |
| `warehouse_l3_fill.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. Based on Citybuild's M0 models and palette. |
| `prop_stone_s.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `prop_stone_m.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `prop_stone_l.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `prop_cut_stone_s.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `prop_cut_stone_m.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `prop_cut_stone_l.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `prop_grain_s.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `prop_grain_m.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `prop_grain_l.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `prop_flour_s.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `prop_flour_m.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `prop_flour_l.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `prop_bread_s.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `prop_bread_m.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `prop_bread_l.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `carry_stone.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `carry_cut_stone.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `carry_grain.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `carry_flour.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `carry_bread.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-24 | OpenAI account terms for generated output. |
| `palette_era1.png` | Citybuild | 2026-11-24 (copied) | Existing Citybuild project palette. |
