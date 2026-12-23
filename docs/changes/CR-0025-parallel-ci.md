# CR-0025 — Run server checks in parallel

- **Status:** In progress
- **Type:** Process
- **Requested by:** owner · **Date:** 2026-12-23
- **Milestone / era:** M1 / engineering
- **Conflicts with pillars (`22`) or the era rule (`25`):** none

## Problem / goal
Shorten GitHub CI feedback without dropping checks. In [run 51207529673](https://github.com/Samurai-netizen/citybuild/actions/runs/51207529673)
the handbook ran alongside the server. The server ran format (61 s), build (45 s), fast tests (520 s),
integration tests (207 s) and generated docs (10 s) in sequence.

## Proposal
Detect relevant changes once. Start two independent jobs on separate runners when required.
One builds and runs fast tests. The other checks format, builds, runs integration tests and checks
generated docs. Both use the existing SDK, NuGet cache, locked restore and Release configuration.
Keep `docs` independent and report the combined server result as `server`.

## Acceptance criteria
- [ ] Preserve triggers, cancellation, path rules, and the full run on main. Unrelated PRs skip both expensive jobs.
- [ ] Both test filters remain intact and the jobs can overlap. Keep all existing documentation and format checks.
- [ ] The server check passes only on an intentional skip or successful detection and both required jobs succeeding.
      Detection errors, failures, cancellations and unexpected skips cannot produce a passing check.
- [ ] Verify the job graph and result handling, then compare elapsed time on a full PR run with the baseline.

## Out of scope
Changing test coverage, local commands, dependencies, branch protection or handbook publishing.

## Impact analysis
| Area | Impact | Files / docs |
|---|---|---|
| Engine (`04`) | None | — |
| Content (`23`, JSON) | None | — |
| API (`05`) | None | — |
| Data / migration (`06`) | None | — |
| Security (`07`) | No new permissions or secrets | `.github/workflows/ci.yml` |
| Client (`09`) | None | — |
| Docs (recipes in `19`) | Describe scheduling and required checks | `core-instructions/18-git-and-ci.md` |
| Tests (`08`) | Verify scheduling and failure handling | `.github/workflows/ci.yml` |

## Risks and alternatives
The baseline suggests up to 4m38s saved before scheduling overhead. Repeating setup and build costs
about one extra runner-minute plus detection and reporting. Queue delays may reduce savings.
Sharing one runner risks resource contention during timing-sensitive tests.

## Tasks (filled in after approval)
| ID | Title | Model | Status |
|---|---|---|---|
| CR-0025-T1 | Run server checks in parallel | O | In progress |

Read first: `.github/workflows/ci.yml`, `core-instructions/18-git-and-ci.md` (CI), `docs/testing/README.md` (test groups).
Part A splits the jobs and preserves the required result. Test first for independent jobs, path selection and failure propagation.

## Owner approval
- Approved on 2026-12-23 in chat — “Approve CR-0025 and the workflow edit”
