<!-- Proposes drifting cloud shadows for the Era I town lighting cycle. -->
# CR-0027 — Drifting cloud shadows

- **Status:** In progress
- **Type:** Design change
- **Requested by:** owner · **Date:** 2026-12-23
- **Milestone / era:** M1 / Era I
- **Conflicts with pillars (`22`) or the era rule (`25`):** none. This is a cosmetic town effect.

## Problem / goal

The owner asked for the soft shadows of large, unseen clouds to drift across the whole map. The owner clarified that this is independent of the existing border cloud cover. They should move slowly in roughly the same direction, with small differences in speed, and follow the existing day–night cycle.

## Proposal

Let broad, irregular patches of shade pass over several tiles at a time and drift through the entire map, including the town center. Give the patches soft edges and clear gaps for sunlight. Anchor the motion to map coordinates so panning, zooming and normal city refreshes leave the same trail of shade moving across terrain and rooftops.

Use the town cycle from CR-0026-T1 to scale the effect with sunlight. Fade the shadows in at dawn and out at dusk. Keep moonlight and local light sources outside the effect so windows and lanterns can still brighten nearby surfaces.

Try a procedural mask on the existing URP sun light. A light cookie can dim direct sunlight across the map while keeping ambient fill and building shadows visible. Keep the drift in map coordinates as the sun rotates. Verify the effect with the mobile render profile before choosing the final strength and edge softness.

## Acceptance criteria

- [x] Large, soft-edged shadows are visible over sunlit terrain and building roofs throughout the map. The effect renders shade alone and runs independently of the border cloud cover.
- [x] The patches drift slowly along a shared heading with visibly different speeds. Camera movement and ordinary city updates preserve their location and phase. A full pass has no visible jump.
- [x] The shadows fade smoothly at dawn and dusk, disappear under moonlight, and leave nearby point and spot lights visible.
- [ ] Building shadows, roads, placements and status markers remain readable at near and far zoom. On the expanded town, the effect reaches the center and outer districts and meets the existing 33.3 ms p95 target on the reference Android phone. Mobile URP tests cover the center and outer districts. The Pixel 5 visual and frame-time checks are pending.

## Out of scope

- Visible overhead clouds, new art, weather mechanics and exploration mist changes.
- Changes to day–night timing, simulation and additional rendering dependencies.

## Impact analysis

| Area | Impact | Files / docs |
|---|---|---|
| Engine, content, API, data, security (`04`–`07`, `23`) | Client-only lighting | None |
| Client (`09`) | Procedural sunlight attenuation, drift and day–night fade | `Presentation/Life/`, `Presentation/City/`, existing URP sun |
| Docs (`19`) | Describe the effect and the device smoke check | `core-instructions/09-unity-client.md`, `core-instructions/21-game-vision.md`, `docs/modules/CityBuilder.Client.Presentation.md`, `docs/testing/README.md` |
| Tests (`08`) | Check shared heading, speed variation, seamless motion and daylight strength. Check shadows and local lighting in a rendered scene. | Focused Unity EditMode and PlayMode, Android smoke |

## Risks and alternatives

- Sun rotation can stretch or steer a light cookie near the horizon. Keep the movement stable in world space and fade it as direct sunlight weakens.
- A ground overlay can darken lit paths without shading roofs, and can hide local light. Prefer testing the sunlight mask first.
- Depends on CR-0026-T1 ([PR #142](https://github.com/Samurai-netizen/citybuild/pull/142)).

## Tasks

| ID | Title | Model | Status |
|---|---|---|---|
| CR-0027-T1 | Drifting cloud shadows | S | In review |

**Depends on:** CR-0026-T1 (town day–night lighting), [PR #142](https://github.com/Samurai-netizen/citybuild/pull/142).

**Read first:** `09` → City view, Life and performance; `21` → The look; `08` → Test-first loop and Test tiers; `14` → Unity and documentation.

**Part A:** Test first that the world-space mask drifts along a shared heading at different speeds, repeats seamlessly, fades with sunlight, and stays anchored when its light-space projection changes.

**Part B:** Test first that city refresh keeps the phase and teardown restores the sunlight settings. Verify in the mobile render profile that the mask dims direct sunlight on terrain and roofs and leaves local lights visible. Check road and marker readability at both zoom limits, coverage at the center and outer districts, and the 33.3 ms p95 budget on the reference Android phone.

## Owner approval

- Approved on 2026-12-23 in chat — “Proceed with CR-0027 and clouds task”
