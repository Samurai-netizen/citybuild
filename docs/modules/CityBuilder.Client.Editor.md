# CityBuilder.Client.Editor

**Path:** `client/CityBuilder/Assets/_Project/Editor/` · **Kind:** Unity assembly (`CityBuilder.Client.Editor.asmdef`, C# 9), Editor only ·
**References:** none (only Unity's own editor and engine modules) · **Referenced by:** nothing

## Purpose
Scripts that run only in the Unity Editor: they change how the project's assets are imported, so that no setting depends on someone's clicks, and they make the development build (M0-82)
(`core-instructions/09-unity-client.md` rule 1, CR-0005). It is **not** part of a player build, and it is not responsible for showing anything in the
game: drawing the models is `CityBuilder.Client.Presentation`.

## Key types
| Type | Responsibility |
|---|---|
| `ArtImportPostprocessor` | An `AssetPostprocessor` over `Assets/_Project/Art/`, `Assets/_Project/Resources/UI/Icons/`, `Assets/_Project/Resources/UI/Glyphs/`, `Assets/_Project/Resources/UI/Pictures/` and `Assets/_Project/Resources/Audio/`. A palette under `Art/Textures/` gets Point filter, no compression, no mips and Clamp. A UI icon under `Resources/UI/Icons/` (CR-0005-T4) or a UI glyph under `Resources/UI/Glyphs/` (CR-0008-T2; both folders live under `Resources/UI/` where the client and USS load them from) gets bilinear filtering, no mips, Clamp, alpha is transparency and not readable; a chapter picture under `Resources/UI/Pictures/` (M1-09, AR-M1-04) gets bilinear filtering, no mips, Clamp and not readable. A model under `Art/Resources/Models/` gets scale 1, no cameras, lights, blend shapes, animation or colliders, the file's normals and no tangents. Only the six cloud bank meshes remain readable so the client can combine them into a shared horizon patch. `OnPreprocessAudio` configures `Resources/Audio/` (M1-08): `music_*`/`amb_*` stream as Vorbis (quality 0.7), `sfx_*` decompress in memory as 16-bit PCM. After the import it links the model's material `M_Palette_Era1` to the one shared material `Art/Materials/M_Palette_Era1.mat` (an external object remap, kept in the model's `.meta` file) and imports it once more. It makes that material when it is missing: URP Lit, Base Map the palette, Smoothness 0.1, `_EMISSION` on with an emission of 0.002 (too dark to see) and the baked-emission flag, so that a stalled building's property block can add a grey (M0-50, `StalledTint`; URP switches the keyword off for a black or `EmissiveIsBlack` material) |

| `DevBuild` | Makes a development player (M0-82, `docs/BUILD.md`): `Options(target, path)` takes the enabled scenes of the build settings (Bootstrap only) and the `Development` flag; `DefaultOutput(target)` puts macOS, Windows, Android and iOS under `Builds/`. Called from the menu **CityBuilder → Development build (active target)** or headless with `-executeMethod CityBuilder.Client.Editor.DevBuild.BuildFromCommandLine` (`scripts/dev/build-client.sh`), which exits 0 or 1 |
| `ReleaseBuild` | Makes a signed Android release APK headless (M1-14, `docs/BUILD.md`): reads version, `versionCode`, application identifier, SDK levels, and size ceiling from `client/CityBuilder/release-config.json`, stamps `PROD_SERVER_URL` (and optional `STORE_URL`) into `ApiClientSettings.asset` temporarily, signs with keystore credentials from env vars (never in git), builds IL2CPP ARM64 with `BuildOptions.None`, writes `Builds/Android/release-manifest.json`, and restores settings in `finally`. Called by `scripts/dev/build-android-release.sh` |
| `KitGallery` | The UI kit gallery (CR-0014): the menu **CityBuilder → UI kit gallery** opens a new scene (after asking to save the open one) whose UI document shows `Editor/UI/KitGallery.uxml`, one of every kit piece, on the game's panel settings; `Build(scene)` puts that game object into a scene. The Town Register section previews selected and ready entries with English and Russian names. The gallery stays in the Editor. The pieces: `docs/how-to/ui-kit.md` |

## Rules and invariants
- The assembly is Editor only and references none of the client's assemblies (`ClientAssemblyTests`).
- The material link is made in `OnPostprocessAllAssets`, not while a model imports: loading another asset is safe only after the import.
- A model that has the link is left alone, so importing a project with the committed `.meta` files changes no file. This was checked with an empty
  `Library` folder (CR-0005-T2).
- A new FBX with a material of another name would keep its own material: the Blender build refuses a second material for Era I, and
  `ArtImportTests.EveryModel_Renderers_UseOnlyTheSharedMaterial` fails. A new era's palette needs a new source name and material here.

## How to extend
Another editor-only tool goes in this folder (recipe "New client screen or view" does not apply: this is not a view). The settings of the art are
described for artists in `art/README.md`; change both together.

## Tests
`Assets/_Project/Tests/EditMode/Art/ArtImportTests.cs` reads the imported assets, so the test assembly needs no reference to this one: the palette's
settings, the settings of every UI icon, the shared material (with its emission keyword, value and flag), the settings and the material of every model, `house_l1`'s size and anchors, and a new FBX without a `.meta` file getting all of it
on its first import. `Build/BuildSettingsTests.cs` checks the settings `DevBuild` builds from (scenes, IL2CPP, `link.xml`), also without a reference; `Presentation/Ui/KitGalleryTests.cs` reaches `KitGallery` by reflection (the gallery shows every kit block and template); `DevBuild` itself is proven by a build (`scripts/dev/build-client.sh`, macOS and Android in M0-82). Run with `scripts/dev/test-unity.sh` (`client/README.md` → Run the tests).

## Known limitations
- One palette only: the source material name and the material path are constants for Era I. Era II changes this.

The UI kit gallery includes fixed examples of press, focus, pending and insufficient stock alongside live controls.

Last updated: CR-0043-T1
