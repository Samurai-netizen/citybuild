# CR-0036 — Offline time skip through Telegram

- **Status:** In progress
- **Type:** Feature
- **Requested by:** owner · **Date:** 2026-12-29
- **Milestone / era:** Development tooling / Era I
- **Conflicts with pillars (`22`) or the era rule (`25`):** none. This tool is limited to isolated development cities.

## Problem / goal

Developers need to test hours of offline production, construction, research and courier behavior without waiting in real time or resetting a development database to change its clock speed.

## Proposal

Create a standalone `telegram-time-skip/` project at the repository root. A developer sends an offline skip command in a private bot chat and chooses a bounded duration preset. The owner edits a local, untracked file mapping permitted numeric Telegram user IDs to their eligible development cities. Use the Telegram sender ID and resolve the target from this mapping. Keep the bot token outside the repository. Include a setup guide and an example configuration without real IDs or credentials.

The bot runs against an isolated development database. The tool has a private server-side entry point and uses the existing city settlement and persistence code. There is no player API route for the operation. For each skip, settle real elapsed time using the existing presence rules. Then simulate the selected duration with absence starting at the beginning of the additional interval. Resume tracking real elapsed time from the actual settlement timestamp. Return a result with the amount applied and the resulting city clock.

## Acceptance criteria

- [ ] A configured Telegram user can advance their assigned eligible development city from a private chat. Other cities and the server clock are unaffected.
- [ ] Unknown IDs, group messages, malformed or missing allowlist configuration, and ineligible targets cannot trigger a skip. The operator cannot select a different city in chat.
- [ ] Production, construction, research, courier stamina and storage follow the regular offline simulation rules throughout the skipped interval. The next normal city request sees the new state and accounts only for real time since the skip.
- [ ] The city transaction persists the result, ledger entries, snapshot version and a durable command receipt. Replaying a Telegram update applies the skip at most once, including after a bot restart.
- [ ] Production deployments and regular player credentials provide no access to the feature. The game client is unchanged.

## Out of scope

- Active mode, live multipliers, event targeting, restoring snapshots, Unity controls and Server Panel controls.
- Progression in live player cities or the shared economy.

## Impact analysis

| Area | Impact | Files / docs |
|---|---|---|
| Engine (`04`) | Reuse offline advance with a server-chosen elapsed interval. | Simulation model and existing settlement code |
| Content (`23`, JSON) | Existing content and rates apply. | No content edits |
| API (`05`) | Private tool entry point. | No public route or contract changes |
| Data / migration (`06`) | Keep the wall-clock settlement anchor distinct from the simulated city clock. Persist skip receipts with city updates. | Application and persistence, data model if changed |
| Security (`07`) | Isolated development database, explicit authenticated sender mapping and fail-closed authorization. | Bot configuration and security model |
| Client (`09`) | Existing snapshots carry resulting state. | No Unity edits |
| Docs (`19`) | Add operator setup and document the new project and clock semantics. | Bot README, architecture map and operator docs |
| Tests (`08`) | Cover authorization, absence and stamina, replays, concurrent normal settlement, rollback and regular player isolation. | Focused bot and settlement integration tests |

## Risks and alternatives

- Large skips can run many events while holding a city lock. Start with short presets and a maximum duration validated against busy development cities.
- Real time continues between skips. Persist the real settlement anchor and test the next city read so the simulated interval cannot be lost or counted twice.
- The existing global speed setting remains available for accelerated whole-server playtests.

## Tasks

| ID | Title | Status |
|---|---|---|
| CR-0036-T1 | Implement Telegram offline time skip | In progress |

### CR-0036-T1 — Implement Telegram offline time skip

**Read first:** `core-instructions/04-simulation-model.md` §§1–2 and 7, `06-data-model.md` (city persistence and command receipts), `07-security-model.md` (trust boundaries and logging), `08-testing-strategy.md` (test-first loop and tiers), and `19-change-recipes.md` (new project and database change).

- **Part A — Offline settlement.** Tests first for normal elapsed settlement, the offline interval, post-skip wall-clock settlement, ledger and snapshot updates, transaction failure and replay.
- **Part B — Telegram controls.** Tests first for private chat and sender authorization, invalid configuration, fixed duration presets, target eligibility and production isolation. Add the separate project and document configuration and operation.

## Owner approval

- **2026-12-29** — “I approve CR-0036. Go ahead and implement it.”
