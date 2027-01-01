---
paths:
  - "shared/**"
  - "server/tests/CityBuilder.Simulation.Tests/**"
  - "tools/BalanceSim/**"
---

# Shared simulation engine rules

Spec: `core-instructions/04-simulation-model.md`. This code is compiled by **both** .NET 10 (server)
and Unity 6.3 (client, Mono/IL2CPP), and it must behave identically in both.

- Target `netstandard2.1`, `LangVersion 9.0`. Forbidden: file-scoped namespaces, global usings,
  `required`, records / `init` (unless an internal `IsExternalInit` shim exists), raw string literals.
- Add `#nullable enable` at the top of every file.
- Every type and member at every access level has an XML doc comment that says what it is or does, with units and the spec rule it
  implements (`core-instructions/14-coding-standards.md` → Documentation in code); a local function gets a `//` comment above it.
- Integers only: `long` for quantities, seconds and labor; `int` for building instance ids and permille. Content ids are typed
  structs over text with ordinal comparison, such as `ItemId` (decision 022 in `12`). No `float`, `double` or `decimal`.
- Durations use one shared helper, `IntegerMath.CeilDiv(long dividend, long divisor)` (dividend ≥ 0, divisor > 0), labor
  reductions use `IntegerMath.ApplyPermilleReduction`, and display estimates (`Display/`, never authority) round down with
  `IntegerMath.FloorDiv`. Use these helpers for game-value divisions. The crew rate validator may take an exact quotient after checking
  its remainder. Index arithmetic is unrestricted by the game-value rules.
- No `DateTime`, `TimeProvider`, `Random`, `Guid.NewGuid`, I/O, logging, or statics with mutable state.
- Never iterate a `Dictionary`/`HashSet` where order affects results. Sort keys with
  `StringComparer.Ordinal`, or use arrays indexed by sorted ids.
- `checked` arithmetic on quantities and labor. Validate inputs at the boundary (content loader, mutation entry points).
- Content enters the engine only as a `GameContent` made by `GameContentFactory`, so engine code may rely on the content rules of `04` §14 and
  never takes the `*Data` classes. A new content rule gets an error code, a failing test case and a line in `04` §14.
- Mutations return a result object (`Ok` or an error code); they never throw for business rules.
- Event sources in `Advance` (research timer, building timers, trip arrivals, courier arrivals; later mailbox deliveries) are gathered generically,
  so new sources are additive.
- `Simulator.Advance(city, content, elapsedSeconds, absentFrom)`: the absence start is the server's to derive (`04` §2,
  `PresencePolicy`); the client's display always passes null (present). There is no offline cap: production runs for the whole window.
- Era, research and effects are data. Never write `if (researchId == "…")` or `if (era == 2)` in engine code.
  Add an effect type instead.
- Keep `Advance` allocation-light (it can run ~200k steps).
- Inside `Advance`, the next due time and the due buildings come from the per-advance `BuildingTimerQueue` (one entry per building;
  `Set` adds or moves one), the trips from `TripArrivalSource` and the couriers from `CourierArrivalSource` (a `TimerHeap` keyed by
  station and slot), not from scans of every building. Anything that starts, ends or changes
  a timer or a cycle there keeps the queue in step. A store's room is derived from its building's own running cycle (CR-0008-T1
  decision 34): there is no reservations table to keep.
- Source lives in `shared/Simulation/Runtime/`. `shared/Simulation.Build/CityBuilder.Simulation.csproj` compiles it
  with `EnableDefaultCompileItems=false` and `<Compile Include="../Simulation/Runtime/**/*.cs" />`.
  Never put `bin/` or `obj/` inside `shared/Simulation/`.
- `Runtime/CityBuilder.Simulation.asmdef` must keep `"noEngineReferences": true`.
- Every rule change: update the spec file, add rule tests, keep the property tests green.
