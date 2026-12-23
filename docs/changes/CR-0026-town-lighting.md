<!-- Specifies the approved Era I town lighting cycle. -->
# CR-0026 — Town day and night lighting

- **Status:** In progress
- **Type:** Design change
- **Requested by:** owner · **Date:** 2026-12-23
- **Milestone / era:** M1 / Era I
- **Conflicts with pillars (`22`) or the era rule (`25`):** none. This is a presentation change.

## Problem / goal

The town often looks like evening. Give it bright, colorful days, readable nights and a clear visual difference between daylight, moonlight and future warm local lights.

## Proposal

Start the town at bright midday and advance a 20-minute cycle on Unity's elapsed real-time clock. Give the sun 14 minutes above the horizon and the moon six. Rotate two separate directional lights through opposing arcs, with warm sunlight, cool moonlight and ambient fill through dawn and dusk. Let buildings cast shadows from the active light. Leave room in the night lighting for warm point and spot lights to illuminate nearby lit materials.

## Acceptance criteria

- [x] The city opens in daylight. A full cycle takes 1,200 seconds, with 840 seconds of daylight and 360 seconds of night, independently of local time and the simulation.
- [x] The sun and moon move through the sky and cast moving building shadows. Warm daylight, cool moonlight and the transitions read as distinct phases.
- [ ] At night, roads, buildings and map feedback remain readable, and a temporary warm point light visibly changes nearby ground and building surfaces on the mobile renderer. The mobile profile passed the Editor render check. Physical Android readability remains part of the smoke check.
- [ ] A reference Android phone meets the existing 33.3 ms p95 frame-time target.

## Out of scope

- Lanterns, window art, placed light sources, visible celestial meshes, weather and player-facing settings.
- Audio scheduling and simulation time.

## Impact analysis

| Area | Impact | Files / docs |
|---|---|---|
| Engine, content, API, data, security (`04`–`07`, `23`) | Cosmetic client lighting | None |
| Client (`09`) | Moving directional lights, ambient fill, building shadows and per-pixel local light compatibility | `Presentation/Life/`, `Presentation/City/`, tracked URP render profiles |
| Docs (`19`) | Update the look specification, client description and visual smoke check | `core-instructions/21-game-vision.md`, `core-instructions/09-unity-client.md`, `docs/modules/CityBuilder.Client.Presentation.md`, `docs/testing/README.md` |
| Tests (`08`) | Check timing, lighting profiles, scene wiring and architecture. Compare rendered night with a temporary local light. | `DayNightLightModelTests`, `LifeArchitectureTests`, `CityWorldTests` |

## Risks and alternatives

- Use one active shadow-casting directional light to avoid a second shadow pass during transitions.
- Tune sunlight, moonlight and ambient fill in the existing pipeline first. A full-screen grade adds a pass and can mute the contrast of local lights.

## Tasks

| ID | Title | Model | Status |
|---|---|---|---|
| CR-0026-T1 | Town day and night lighting | S | In review |

**Read first:** `09` → City view, Life and performance; `21` → The look; `08` → Test-first loop and Test tiers; `14` → Unity and documentation.

**Part A:** Add failing tests for elapsed cycle timing, opposite moving lights, warm and cool profiles, shadow setup and state restoration. Implement the cycle and add a reference-phone smoke check for readability, shadows, temporary local light and frame time.

## Owner approval

- Approved on 2026-12-23. “Okay. Do a full day-night cycle. One complete rotation should be 20 minutes. Daytime is 70% of the whole cycle. Buildings should cast shadows.” The owner asked for readable nights, separate moving sun and moon colors, and visible impact from future lanterns and windows.
