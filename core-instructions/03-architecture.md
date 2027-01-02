# Architecture

## System view

```
Unity client ──HTTPS/JSON──▶ ASP.NET Core API ──▶ Application ──▶ Domain + Simulation
   │  renders snapshots                 │  auth, DTOs     │ use cases,      │ pure rules,
   │  runs Simulation for display only  │  ProblemDetails │ transactions    │ no I/O
   ▼                                    ▼                 ▼
 local view state                  rate limiter      Infrastructure ──▶ PostgreSQL 18
                                                    (EF Core, locks)    (source of truth)
```

There is no realtime connection. The client polls `GET /city` on start, on resume, after a reconnect,
and every 2 minutes in the foreground. Every command response carries the full authoritative snapshot.

## Request lifecycle (every city request)
1. Authenticate → `PlayerId` from the token.
2. Validate the request shape (before touching the database).
3. `BEGIN` → `SELECT … FOR UPDATE` on the player's own city row → load buildings, stores, needs, research, roads, trips, couriers with their loads, routes and delivery lines (CR-0008)
   (`ICityTransactionRunner`, the only way a use case reaches a city; `06` → write transaction pattern).
4. Commands only: look up `(PlayerId, requestId)`. If found with the same payload hash, return the stored
   response and roll back. If found with a different hash → `IDEMPOTENCY_CONFLICT`. Steps 2 and 4 to 8 of a command are
   `CommandPipeline` (M0-26), the only thing that runs a command.
5. **Settle:** Select the catalog for the locked city's stored version. Advance the city to the current server second with that catalog.
   (Later: mailbox deliveries are passed in as timed events, see `04` §13.) Since CR-0008 the advance also gets the absence start the
   server derives from the city's last-seen second (`PresencePolicy`), and the request's own second becomes the new last-seen one (`04` §2).
6. Commands only: apply the mutation via engine rules. On a rule failure, return the error code;
   the settlement from step 5 is still committed, because time passing is never undone.
7. Zero-length advance → canonical state.
8. Write the city (with its purse), buildings, stores, needs, research, roads, trips, couriers, their loads, routes, delivery lines, ledger entries and command receipt; increment `StateVersion`.
   The player events recorded so far go with it (`player_events`, CR-0009). When nothing changed, the city is not written; any event
   recorded without a save, or after it, is inserted alone after the work (`StateVersion` stays).
9. `COMMIT` → map to DTO → respond with the snapshot (+ settlement report).

## Projects and dependency direction

| Project | May reference | Must not reference |
|---|---|---|
| `shared/Simulation` (`CityBuilder.Simulation`) | the BCL only (netstandard2.1) | Unity, ASP.NET, EF Core |
| `CityBuilder.Domain` | Simulation | ASP.NET, EF Core |
| `CityBuilder.Application` | Domain, Simulation | ASP.NET, EF Core |
| `CityBuilder.Infrastructure` | Application, Domain, Simulation, EF Core, Npgsql | ASP.NET endpoint types |
| `CityBuilder.Api` | Application, Infrastructure (composition root only) | — |
| `tools/DocTools` (developer tool, never deployed) | Api, Infrastructure, Simulation (it reads what they define) | — ; nothing references it but its tests |
| `tools/BalanceSim` (developer tool, never deployed) | Simulation, Infrastructure (its content loader only) | Api; nothing references it but its tests |
| `telegram-time-skip/` (local developer tool) | Infrastructure and Application settlement | Game API, Unity and production deployments do not reference it |
| `tools/MetricsReport` (developer tool, never deployed) | Infrastructure (the EF Core model, the content loader), Simulation | Api; nothing references it but its tests and the PostgreSQL tests of its loader |
| `server-monitoring/Relay` | .NET 10 and ASP.NET Core | Game projects and game database |
| Unity `CityBuilder.Client.*` | Simulation package; Newtonsoft (`Client.Net` only); Input System and `Unity.Notifications.Android` (`Client.Presentation` only); the test runner (test assemblies only). `Client.Editor` runs only in the Editor and references none of them. Per assembly: `09` | server projects |

- **Simulation:** content definitions (items, buildings, recipes, research, eras), city state, the `Simulator`, and pure mutation rules.
- **Domain:** server-only concepts — player, ledger entry, command receipt (later: market order, mailbox delivery).
- **Application:** use cases (`SettleCity`, `DevLogin`, one command per player action in `Commands/`, the `LedgerAuditor`), the settlement
  record (`Cities/Settlement`), ports (`ICityRepository`, `INewCityRepository`, `IPlayerRepository`, `ICommandReceiptRepository`, `IUnitOfWork`,
  `IContentProvider`, `ILedgerAuditSource`), the city transaction (`ICityTransactionRunner`, which alone uses `ICityRepository`), and the
  command pipeline.
- Architecture tests enforce this table by inspecting assembly references. Which cells are tested, and where, is listed in
  `docs/architecture/overview.md`.

## Cross-player rule (for the future market and guilds)
A transaction locks and writes only the **acting player's** city. Anything that must reach another player
goes into a mailbox table that the other player's next settle applies. Shared aggregates (market order books,
guild projects) are locked in a fixed order: own city → shared aggregate → rows by ascending id. See `26`.

## Repository layout

```
CityBuilder/
├── AGENTS.md · CLAUDE.md        # AI entry points (any tool · Claude Code)
├── README.md · CONTRIBUTING.md · CHANGELOG.md
├── global.json                  # pinned .NET SDK (M0-02)
├── dotnet-tools.json            # pinned local .NET tools: dotnet-ef (M0-19)
├── .claude/                     # settings (permissions, hooks), hooks/, rules/, skills/, agents/
├── .githooks/ · .github/        # git hooks · CI workflow, PR template, dependabot
├── core-instructions/           # this folder (normative)
├── docs/                        # descriptive: plan/, build-log/, changes/, adr/, architecture/, modules/,
│                                #   how-to/, api/, reference/(generated/), testing/, security/, balance/
├── shared/
│   ├── Simulation/              # Unity local package: package.json, Runtime/*.asmdef, Runtime/**/*.cs
│   └── Simulation.Build/        # CityBuilder.Simulation.csproj (compiles ../Simulation/Runtime/**/*.cs)
├── server/
│   ├── CityBuilder.slnx
│   ├── content/mvp-content.json
│   ├── src/  CityBuilder.Api · .Application · .Domain · .Infrastructure
│   └── tests/ CityBuilder.Simulation.Tests · .Domain.Tests · .Application.Tests · .IntegrationTests · .Repository.Tests
├── tools/DocTools/              # generates and checks docs/reference/generated (M0-61); tools/DocTools.Tests
├── tools/BalanceSim/            # headless economy simulator (M0-67); tools/BalanceSim.Tests
├── telegram-time-skip/         # offline development time skip through Telegram (CR-0036)
├── tools/MetricsReport/         # player metrics page from player_events, read-only (CR-0009-T2); tools/MetricsReport.Tests
├── server-monitoring/          # standalone Relay operations service, desktop web client and checks
├── website/                     # the handbook: Docusaurus site over core-instructions/ and docs/ (CR-0002)
├── client/CityBuilder/          # Unity project: Assets/_Project/{Core,Net,Presentation,Editor,Art,Resources/UI,Tests}
├── docker-compose.yml · .env.example   # PostgreSQL for development; .env (gitignored) holds its credentials (M0-19)
└── scripts/dev/                 # check-docs, docs-site, show-task, new-log-entry, setup-hooks, test-guard-bash, test-unity, quality
```

Why the split under `shared/`: Unity imports every file inside a package folder, including `bin/` and `obj/`.
Keeping the `.csproj` in a sibling folder keeps build output out of Unity.

## Content pipeline
`server/content/*.json` (items, buildings, recipes, research tree, eras, rules) → loaded and validated at
server start (fail fast) → served by `GET /content` with a `contentVersion` → the client renders names,
costs, recipes and the research tree from it. The client never bundles its own game numbers for logic.
Adding an era later means adding content plus the code for that era's major mechanics, not changing the engine core.

## Future seams (do not build yet)
Market service and mailbox (M2), guild service (M2), real accounts (M1), push notifications, Redis, background
jobs (order expiry, receipt cleanup), cloud hosting. Each plugs in behind an Application port and uses the same command pipeline.
