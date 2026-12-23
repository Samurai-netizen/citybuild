<!-- Proposes brighter daytime lighting and richer world colors for the Era I town. -->
# CR-0026 — Bright daylight for the town

- **Status:** Proposed
- **Type:** Design change
- **Requested by:** owner · **Date:** 2026-12-23
- **Milestone / era:** M1 / Era I
- **Conflicts with pillars (`22`) or the era rule (`25`):** none. This is a presentation change.

## Problem / goal

The town looks like evening during play. The owner wants it to look like a bright, colorful day and suggested a color filter across the scene.

## Proposal

Give the city a consistent daytime look at every device hour. Use a higher sun angle, gently warm sunlight and brighter ambient fill so shaded buildings stay readable. Tune the existing lighting first, then try a subtle grade on the world camera to lift the midtones and bring out the greens and blues. Keep the HUD and menus outside the grade.

## Acceptance criteria

- [ ] The city opens in bright daylight and keeps the same lighting across device hours and after returning from the background.
- [ ] Grass, water and buildings have distinct colors. Roofs and clouds retain visible detail in the brightest areas.
- [ ] Roads, tile selection, placement feedback, progress rings and status bubbles remain readable at near and far zoom. The HUD and menus retain their existing colors.
- [ ] The reference Android phone meets the existing 33.3 ms p95 frame-time target with the chosen look.
- [ ] Focused Unity tests cover the lighting's independence from device time and keep it confined to Presentation.

## Out of scope

- Audio scheduling, game mechanics and simulation time.
- New art, weather, player-facing lighting settings and new rendering dependencies.

## Impact analysis

| Area | Impact | Files / docs |
|---|---|---|
| Engine (`04`) | Presentation only | None |
| Content (`23`, JSON) | Existing game data and art | None |
| API (`05`) | None | None |
| Data / migration (`06`) | None | None |
| Security (`07`) | None | None |
| Client (`09`) | Replace device-time world lighting with a daytime setup and evaluate camera grading in the existing URP pipeline | `Presentation/City/CityWorld.cs`, `Presentation/Life/`, city camera setup |
| Docs (recipes in `19`) | Update the look specification and describe the implemented lighting and mobile verification | `core-instructions/21-game-vision.md`, `core-instructions/09-unity-client.md`, `docs/modules/CityBuilder.Client.Presentation.md`, `docs/testing/README.md` |
| Tests (`08`) | Update the affected lighting coverage and check the look and frame time on the reference phone | `DayNightLightModelTests`, `LifeArchitectureTests`, Android smoke |

## Risks and alternatives

- Extra exposure can wash out clouds and roofs. Extra saturation can reduce the contrast of map markers. Compare those areas in the same camera views before and after the change.
- A full-screen pass can add GPU cost on phones. Use the tuned sun and ambient fill alone if they deliver the desired look or if the grade exceeds the frame-time budget.
- Brightening only the existing daytime phase would retain the evening look at some device hours.

## Tasks (filled in after approval)

## Owner approval

- Approved on: —
