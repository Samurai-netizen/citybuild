# CR-0035 — Worker-led tile discovery

- **Status:** In progress
- **Type:** Design change
- **Requested by:** owner · **Date:** 2026-12-29
- **Milestone / era:** M1 / Era I
- **Conflicts with pillars or era rule:** The proposal changes the protected terrain section in `22`. It extends Era I's existing Land Survey mechanic with ordinary building labor.

## Problem / goal

Land Survey and Open Fields expose whole areas at once. Let players decide which individual tiles to uncover and assign workers to discover them.

## Proposal

- Keep one hand-authored terrain layout shared by all cities. Preserve the current starter plot of 100 land tiles and its adjacent river frontage. Measure expansion from the starter land edge: 10 tiles north, south and west, and 30 east in the river direction.
- Replace the area unlock from Land Survey (`land_survey`, **Межевание**) with a two-level survey building unlock. Keep Open Fields as the Farm research and replace its area reveal with worker-led discovery.
- Place all fertile soil on the far bank. Require discovery and river access to use it. Make far-bank land valuable to later research branches through the goods they use. Research has no direct discovery or crossing prerequisite. Keep Land Survey and bridge research available before crossing.
- Add a content-defined minimum worker requirement. Assignments below the minimum are valid and pause discovery without losing work. At least three assigned workers are needed for progress. A tile requires 600 worker-seconds, with each assigned worker contributing one unit per second. Worker caps are four at level 1 and six at level 2.
- Add a courier-style building menu for selecting tiles on the map, ordering them in a queue, and seeing progress and staffing. Process one tile at a time in queue order. Proposed limits are five total entries at level 1 and eight at level 2, including the tile in progress.
- Use the existing bridge unlock to reach the far bank. Define eligible frontier tiles and how queued tiles may extend it so a queue cannot skip unreached terrain or strand the first far-bank tile.

## Acceptance criteria

- [ ] Every new city uses the same resource layout. The starter land count, asymmetric expansion bounds, and all fertile-soil coordinates match the approved map.
- [ ] Land Survey unlocks the survey building. Open Fields unlocks the Farm. Neither reveals an area by itself.
- [ ] Below three assigned workers no discovery work accrues. At three, four and six workers, an uninterrupted tile takes 200, 150 and 100 seconds respectively. A worker count change preserves elapsed work.
- [ ] The menu accepts player-selected tiles in the chosen order, enforces both level limits, and shows the active tile, progress and remaining queue. Duplicate, already open and unreachable selections are rejected.
- [ ] An authorized bridge crossing allows the player to discover far-bank land. Farming tiles stay closed to placement until individually discovered.
- [ ] The server owns queue and tile state. Retries do not duplicate work, and saves resume progress and reveal individual tiles in order.
- [ ] Existing cities retain buildings, routes and access to land they already opened. The migration handles coordinate shifts and terrain changes on occupied tiles.
- [ ] Run affected tests after the complete implementation and open the GitHub implementation PR with the results.

## Out of scope

- Random map generation, new asset production, or changes to later eras.

## Impact analysis

| Area | Impact | Files / docs |
|---|---|---|
| Engine (`04`) | Integer worker-time, queue completion, access and frontier validation | Shared simulation, placement, roads, routing and state queries |
| Content (`28`, `29`) | Survey building, staffing and queue limits, research effects, hand-authored terrain | Era I content, Chronicle, content readers and validation |
| API (`05`) | Queue commands and additive discovery state | Command pipeline, city snapshot, content response and client contracts |
| Data / migration (`06`) | Persist queue, work completed and discoveries. Convert existing area unlocks and address shifted coordinates | City persistence, old saves, and every stored tile coordinate |
| Security (`07`) | Check eligibility, level, city ownership and retry behavior on the server | Command validation and city transaction |
| Client (`09`) | Queue menu, tile selection, staffing feedback and per-tile fog | Building inspector, map targeting and mist |
| Docs (`19`) | Tile discovery, revised research and map, persistence and rollout | Protected `22` terrain section, `28`, `29`, module guides and generated reference |
| Tests (`08`) | Timing, queue, expansion, crossing, migration, API and Unity menu | Affected simulation, server and Unity tests |

## Risks and alternatives

- The bridge must have a valid landing and discovery path even though the far bank starts closed. Verify the complete crossing in a new city.
- The larger western and northern extents can shift stored coordinates. Preserve existing positions relative to terrain and protect occupied tiles and routes during migration.
- Review queue frontier rules, migration policy for already-open areas and survey-building balance at intake before implementation. Existing area-reveal tests and protected golden fixtures may require targeted updates.

## Tasks

| ID | Title | Model | Status |
|---|---|---|---|
| CR-0035-T1 | Survey building, map discovery and far-bank progression | O | In progress |

Read first: simulation, map, commands, migrations, tests and client sections named in the impact table. Test queue eligibility, worker time, map bounds, crossing and persisted progress first.

## Owner input

- 2026-12-29. Requested a research-gated discovery building, worker and queue limits, far-bank resources and asymmetric expansion. Requested tests and a GitHub PR after the complete implementation.
- 2026-12-29. “Keep the layout pre-determined. Continue with the rest of the prompt.”

- 2026-12-29. Clarified that the later-research requirement should be soft.

## Owner approval

- 2026-12-29. “Approved. I mean the other research too. I want to force player to use the other side of the river, it should be mandatory for progression to discover the map. Continue with the implementation, tests and PR.”
