# AR-M1-06 — Pogost town decorations

Copy the nine FBXs in `client/` to the matching project paths. These models
use the project's existing `M_Palette_Era1` material and fixed palette UV
slots. The included `palette_era1.png` is the project original, provided
for standalone inspection. In Blender, point the material's image node at
that PNG and set interpolation to Closest.

All nine FBXs were re-imported into Blender 4.3.2. Each has one flat-shaded
mesh, one material, a ground-centred pivot, and a one-tile footprint.
The files use metre units and the project's Y-up, −Z-front export convention.
All are below the 0.797 m height of the project's level-1 Cottage.
The fountain's water and the banner's cloth are posed in the mesh.
The Unity Editor import and in-game appearance remain unchecked.

| Asset | Triangles | Width × depth × height (m) |
|---|---:|---:|
| `deco_well.fbx` | 1,476 | 0.704 × 0.607 × 0.701 |
| `deco_signpost.fbx` | 376 | 0.701 × 0.165 × 0.706 |
| `deco_banner.fbx` | 1,088 | 0.520 × 0.222 × 0.725 |
| `deco_market_cross.fbx` | 1,424 | 0.557 × 0.450 × 0.723 |
| `deco_flower_bed.fbx` | 1,476 | 0.800 × 0.524 × 0.283 |
| `deco_bench.fbx` | 1,044 | 0.749 × 0.608 × 0.708 |
| `deco_hay_cart.fbx` | 1,356 | 0.735 × 0.730 × 0.509 |
| `deco_fountain.fbx` | 1,450 | 0.780 × 0.760 × 0.626 |
| `deco_duke_statue.fbx` | 1,364 | 0.435 × 0.356 × 0.718 |

## Asset credits

Generated assets were made on 2026-11-23 with OpenAI Codex and Blender 4.3.2.
The generated output is covered by the applicable OpenAI terms for output.
The shared palette was copied from the Citybuild project and retains its existing terms.

| File | Source |
|---|---|
| `deco_well.fbx` | OpenAI Codex and Blender 4.3.2 |
| `deco_signpost.fbx` | OpenAI Codex and Blender 4.3.2 |
| `deco_banner.fbx` | OpenAI Codex and Blender 4.3.2 |
| `deco_market_cross.fbx` | OpenAI Codex and Blender 4.3.2 |
| `deco_flower_bed.fbx` | OpenAI Codex and Blender 4.3.2 |
| `deco_bench.fbx` | OpenAI Codex and Blender 4.3.2 |
| `deco_hay_cart.fbx` | OpenAI Codex and Blender 4.3.2 |
| `deco_fountain.fbx` | OpenAI Codex and Blender 4.3.2 |
| `deco_duke_statue.fbx` | OpenAI Codex and Blender 4.3.2 |
| `AR-M1-06-preview.jpg` | Renders of the delivered FBXs in Blender 4.3.2, arranged with Pillow |
| `palette_era1.png` | Citybuild repository, `art/textures/palette_era1.png` |
