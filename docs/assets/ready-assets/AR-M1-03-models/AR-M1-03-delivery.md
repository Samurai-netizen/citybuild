# AR-M1-03 — Pogost map models

Copy the 15 FBX files in the archive's `client/` tree into the matching Citybuild
project paths. The assets use the project's shared `M_Palette_Era1` material and
its fixed 8 × 8 swatch UVs. A copy of the original `palette_era1.png` is at the
archive root for standalone inspection. In Blender, resolve the material's
image to that copy if needed and use Closest interpolation.

FBXs use Citybuild's existing export conventions (Y up, front −Z, one metre
per tile, one mesh and one material each). Land tile slabs have their grass
rim at Y = 0. River surfaces are at Y = −0.05, extending to all four tile
edges. The bridge has a separate mesh from the water tile and its deck tops
out at Y = 0.05. Place it over the river with its two ends along ±Z or rotate
it 90° about Y for ±X. Mist uses closed meshes with smooth normals and
opaque palette swatches. The client applies the fade.

All files passed Blender 4.3.2 re-import checks for dimensions, pivots,
unit scale, triangle counts, palette UVs, and one mesh and material per FBX.
Unity Editor import remains to be verified in the game project.

| Asset | Triangles | Budget |
|---|---:|---:|
| `tile_forest.fbx` | 940 | 1000 |
| `tile_forest_b.fbx` | 692 | 1000 |
| `tile_forest_c.fbx` | 992 | 1000 |
| `tile_rock.fbx` | 412 | 1000 |
| `tile_rock_b.fbx` | 396 | 1000 |
| `tile_rock_c.fbx` | 410 | 1000 |
| `tile_soil.fbx` | 256 | 1000 |
| `tile_soil_b.fbx` | 256 | 1000 |
| `tile_soil_c.fbx` | 320 | 1000 |
| `tile_water.fbx` | 20 | 1000 |
| `tile_water_b.fbx` | 50 | 1000 |
| `road_bridge.fbx` | 1040 | 2000 |
| `mist_puff.fbx` | 288 | 300 |
| `mist_puff_b.fbx` | 288 | 300 |
| `survey_stake.fbx` | 124 | 300 |

## Asset credits

Rows for the project's `docs/assets/LICENSES.md`.

| Asset | Tool / creator | Date | Terms / source |
|---|---|---|---|
| `tile_forest.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-23 | OpenAI account terms for generated output. Trees adapted from Citybuild's M0 tree meshes. |
| `tile_forest_b.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-23 | OpenAI account terms for generated output. Trees adapted from Citybuild's M0 tree meshes. |
| `tile_forest_c.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-23 | OpenAI account terms for generated output. Trees adapted from Citybuild's M0 tree meshes. |
| `tile_rock.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-23 | OpenAI account terms for generated output. |
| `tile_rock_b.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-23 | OpenAI account terms for generated output. |
| `tile_rock_c.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-23 | OpenAI account terms for generated output. |
| `tile_soil.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-23 | OpenAI account terms for generated output. |
| `tile_soil_b.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-23 | OpenAI account terms for generated output. |
| `tile_soil_c.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-23 | OpenAI account terms for generated output. |
| `tile_water.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-23 | OpenAI account terms for generated output. |
| `tile_water_b.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-23 | OpenAI account terms for generated output. |
| `road_bridge.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-23 | OpenAI account terms for generated output. |
| `mist_puff.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-23 | OpenAI account terms for generated output. |
| `mist_puff_b.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-23 | OpenAI account terms for generated output. |
| `survey_stake.fbx` | OpenAI Codex and Blender 4.3.2 | 2026-11-23 | OpenAI account terms for generated output. |
| `palette_era1.png` | Citybuild | 2026-11-23 (copied) | Existing Citybuild project palette. |
