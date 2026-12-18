# Pogost daily caravan

The two FBX models follow the AR-M1-05 model brief. The archive contains their project-relative paths.

| File | Contents | Triangles | Width × height × length |
|---|---|---:|---:|
| `caravan_wagon.fbx` | Red-and-cream covered wagon, crates, sacks and a harnessed horse | 2,976 | 0.365 × 0.368 × 0.800 m |
| `caravan_wagon_b.fbx` | Open barrel cart with a tethered goat | 2,500 | 0.368 × 0.315 × 0.786 m |

Extract the `client/` folder at the citybuild repository root. Both models go under `client/CityBuilder/Assets/_Project/Art/Resources/Models/era1/`. The FBXs reference the project's existing `palette_era1.png` and `M_Palette_Era1` material. To preview textures in another 3D editor, point the imported material at that texture.

Each model has one flat-shaded triangulated mesh, one material and a pivot at ground level in the centre of the tile. The forward direction is Unity −Z. The road tiles in the preview are for scale. Both FBXs were checked by inspecting the export and reimporting into Blender 4.3.2. Unity import remains to be verified in the project.

## Provenance for docs/assets/LICENSES.md

| Asset | Authoring tools | Date | Terms |
|---|---|---|---|
| `caravan_wagon.fbx` | Original geometry made for Pogost with Blender 4.3.2 and OpenAI Codex (GPT-6) | 2026-11-23 | OpenAI terms applicable to the user's account. Uses Pogost's existing Era I palette. |
| `caravan_wagon_b.fbx` | Original geometry made for Pogost with Blender 4.3.2 and OpenAI Codex (GPT-6) | 2026-11-23 | OpenAI terms applicable to the user's account. Uses Pogost's existing Era I palette. |
