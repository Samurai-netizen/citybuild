# Documentation Map

Everything about this project is written down, for people and for AI coders. Start with the row that matches your question.
To read it as a book, with search, open the **handbook**: https://samurai-netizen.github.io/citybuild/. It shows these same files,
in chapters, with every backticked path and spec number as a link (`website/README.md`).

| I want to… | Read |
|---|---|
| see the art style or rebuild the models | `art/README.md` |
| understand the game | `core-instructions/22-game-mechanics.md` (pillars + mechanics), `21-game-vision.md`, `25-eras-and-research.md`; Era I content (M1): `28-era1-content.md`, `29-era1-chronicle.md`, names `32-era1-names.md` |
| see where the project stands right now | `core-instructions/13-progress.md` (resume point), `docs/plan/M0-PLAN.md` (task board), [owner-queue.md](owner-queue.md) (questions waiting for the owner) |
| see what comes after M0 | `docs/plan/M1-PLAN.md` (proposed: what the game lacks, 18 tasks, owner decisions) |
| ask for a model, picture, sound or font | `core-instructions/27-asset-pipeline.md`, [assets/](assets/README.md) (asset requests) |
| set up and run the project | [getting-started.md](getting-started.md) |
| make a development build of the client (desktop, Android, iOS) | [BUILD.md](BUILD.md) (M0-82) |
| understand the architecture as built | [architecture/overview.md](architecture/overview.md), [modules/](modules/README.md) |
| start M1: what M0 built, how to run it, its guarantees and known issues, the M1 backlog and M2 readiness | [HANDOFF-M0.md](HANDOFF-M0.md) (M0-84) |
| add character dialogue, poses or a tutorial action | [Character guide](how-to/add-character-guide.md) |
| see how each link of a player action is held, from a tap to the screen, and M0's Definition of Done with evidence | [MVP-AUDIT.md](MVP-AUDIT.md) (M0-83) |
| see how well the architecture holds up, and every package with why it exists | [ARCHITECTURE-FITNESS-REVIEW.md](ARCHITECTURE-FITNESS-REVIEW.md) (M0-66) |
| understand the intended architecture and rules | `core-instructions/README.md` (index of all specs) |
| know why something is the way it is | [build-log/](build-log/README.md) (every decision), [adr/](adr/README.md), `core-instructions/12-decisions.md` |
| follow the approved Era I redesign | [Owner brief](changes/CR-0042-era1-progression.md), [first week](changes/CR-0042/week.md), [city rules](changes/CR-0042/systems.md), [balance](changes/CR-0042/balance.md), [AI implementation plan](changes/CR-0042/ai-plan.md) |
| propose a new feature | [changes/](changes/README.md) (change requests) |
| make a common change | `core-instructions/19-change-recipes.md`, [how-to/](how-to/README.md) |
| check what affects the economy and progression | [Founding economy trial](balance/REPORT-era1-founding.md), [Era I pacing controls](balance/REPORT-era1-cr0042-controls.md), [Era I balance report](balance/REPORT-era1-1.md), [simulator guide](how-to/run-balance-simulator.md), [strategy rules](modules/BalanceSim.md) |
| see what players did and where the ones who left stop (player metrics) | [how-to/add-checkpoint.md](how-to/add-checkpoint.md), [modules/MetricsReport.md](modules/MetricsReport.md), `server-panel/README.md` |
| look up API, errors, content, config, schema | [reference/](reference/README.md) |
| find a request in the logs, or what a log line means | [api/](api/README.md) |
| deploy, roll back, back up/restore, rotate secrets, or set up the hosted VPS and Telegram alerts | [operations/](operations/README.md) |
| try the API by hand, request by request | `docs/api/smoke.http` |
| work on this repo as an AI coder | `AGENTS.md` (entry point), `core-instructions/16-session-protocol.md` |
| work on this repo as a person | `CONTRIBUTING.md` |
| add or move a documentation page | `core-instructions/19-change-recipes.md` → "New documentation page", `website/README.md` |

## Normative vs descriptive
- `core-instructions/` says what **must** be true (rules, design, contracts).
- `docs/` says what **is** (the system as built, how to use it, what happened and why).
- When they disagree, one of them is wrong. Fix it in the same PR (`core-instructions/17-documentation-system.md`).

## Folders
| Folder | Contents | Written by |
|---|---|---|
| `plan/` | Milestone plans with task specs and the task board | owner + AI (board updates) |
| `build-log/` | One entry per task: sessions, decisions, verification | AI coders, append-only |
| `changes/` | Change requests (CRs) | AI drafts, owner approves |
| `adr/` | Architecture decision records | AI, accepted with the owner |
| `architecture/` | The system as built, with diagrams | AI, kept current |
| `modules/` | One doc per project or assembly | AI, kept current (enforced) |
| `how-to/` | Worked guides for common changes | AI, kept current |
| `reference/` | Generated reference: content, endpoints, errors, configuration, DB schema, project map | `tools/DocTools` |
| `api/` | Running the API: logs and correlation (`traceId` vs `requestId`, every event id), requests to try by hand (`smoke.http`) | AI, kept current |
| `operations/` | Hosting runbook (deploy, roll back, backups & restore, secret rotation, Telegram uptime alerts), VPS setup checklist, restore drill log (M1-13) | AI, kept current |
| `testing/` | How to run the test suites (integration tests need Docker), test checklists, the coverage matrix of invariants, error codes and threats | AI, kept current |
| `balance/` | Balance reports: simulator runs against the economy goals, proposed number changes (`balance/README.md`) | AI, per task |
| [Era I security report](SECURITY-REPORT-M1.md) | Tested safeguards, deletion window and rooted-device limits | AI, M1-16 |
| `security/` | Security reports: what the system protects and which tests show it (`security/README.md`) | AI, per task |
