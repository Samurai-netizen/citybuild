<!-- Proposes tuning Era I town shadows so building silhouettes read clearly. -->
# CR-0033 — Building shadow clarity

- **Status:** In progress
- **Type:** Bug
- **Requested by:** owner · **Date:** 2026-12-27
- **Milestone / era:** M1 / Era I
- **Conflicts with pillars (`22`) or the era rule (`25`):** none

## Problem / goal

The owner reports that shadows from buildings and other town objects look muddy and are hard to distinguish. Give their silhouettes moderately sharp edges with a narrow, soft transition.

## Proposal

Reproduce the issue at the normal town zoom levels using the mobile and desktop URP profiles. The tracked mobile profile uses one 1024-pixel shadow map over a 96-unit distance, with soft filtering disabled. Check how shadow-map coverage, filtering, and bias affect the result. Tune the settings that improve visible contact with the ground and readable silhouettes within the existing mobile performance budget.

## Acceptance criteria

- [ ] At close and far town zoom, building outlines are recognizable in cast shadows on terrain and roads, with slight edge softness.
- [ ] At the town center and outer districts, panning and zooming show no obvious crawling or abrupt shadow cutoffs. Check midday, low sun, and moonlight with the existing cloud effect.
- [ ] The Pixel 5 stays within the existing 33.3 ms p95 frame-time target in the largest finished Era I town.

Unity verified cast-shadow contact, contrast, and a soft edge at two camera scales. Full-town visual checks and Pixel 5 performance are pending.

## Out of scope

New art, day–night timing changes, and changes to the drifting cloud effect.

## Impact analysis

| Area | Impact | Files / docs |
|---|---|---|
| Engine, content, API, data, security (`04`–`07`, `23`) | Client-only rendering | None |
| Client (`09`) | Tune the shadow settings used by the town | Tracked URP profiles and town lighting where needed |
| Docs (`19`) | Record the tuning and device checks | Client presentation guide and release smoke checklist |
| Tests (`08`) | Compare matched views at representative zoom levels and light angles. Run focused Unity checks for any changed lighting behavior and verify frame time on the reference handset. | Town lighting checks and Android smoke |

## Risks and alternatives

- Larger shadow maps or additional cascades can raise GPU cost. Measure on the Pixel 5 before settling on a mobile configuration.
- Shorter shadow distances concentrate detail near the camera and can cut off shadows at far zoom. Lower bias can restore contact at the cost of visible surface artifacts.

## Tasks

| ID | Title | Model | Status |
|---|---|---|---|
| CR-0033-T1 | Improve cast shadow definition | S | Done |
| CR-0033-T2 | Smooth directional-light motion and test a 4096 mobile shadow map | S | In progress |

Read first: `09` → City view and Android budgets; `08` → Test-first loop; `14` → Unity client; `19` → UI / client feature.

- **A.** Tune the mobile and desktop shadow profiles. Verify mobile shadow rendering and the existing cloud and local light checks.
- **[MANUAL]** Compare normal town views at both zoom limits and record the Pixel 5 frame time using the release smoke checklist.

## Owner approval

- Approved on 2026-12-27. Owner: “I approve CR-0033, proceed with the fix.”

## CR-0033-T2 follow-up

- Owner approved on 2026-12-29: “Okay, let’s try updating the sun and moon every frame and test the 4096 shadow map.”
- Make sun and moon rotation follow render frames, and compare the 2048 and 4096 mobile maps at the same coverage and filter. Verify with a stationary camera at low sun and apply the existing Pixel 5 frame-time target.
