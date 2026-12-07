# AR-M1-08 · People and animals

Copy the five FBX files from `client/` into the matching paths in the CityBuilder checkout. The project’s asset importer assigns the existing shared `M_Palette_Era1` material. For standalone viewing, use the project’s `art/textures/palette_era1.png` beside the FBX files.

| FBX | Triangles | Height (tiles) | Moving parts |
|---|---:|---:|---:|
| `villager.fbx` | 572 | 0.174 | 4 |
| `villager_b.fbx` | 600 | 0.173 | 4 |
| `hen.fbx` | 396 | 0.082 | 2 |
| `goat.fbx` | 584 | 0.101 | 4 |
| `dog.fbx` | 584 | 0.086 | 4 |

Each FBX has one body mesh, joint-pivoted limb meshes and sibling `_Pose` empties. All meshes use the same material and swatch-centred UVs. The feet are at ground level in the rest pose, the root is at the tile centre, and the models face Unity −Z. The project’s `MotionRig` drives the 0.6-second cycle from the limb transforms and their poses. The goat and dog use the arm channels for their front legs, which puts opposite-corner legs in phase.

All five files were re-imported in Blender 4.3.2. The checks covered geometry, triangle counts, palette UVs, scale, ground contact, pivot hierarchy and motion poses. Unity import is pending verification.

The accompanying provenance rows in `docs/assets/LICENSES.md` can be added to the project’s asset register.
