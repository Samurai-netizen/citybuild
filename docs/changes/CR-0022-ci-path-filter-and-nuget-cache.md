# CR-0022 — Path-filter the CI server job and cache NuGet packages

- **Status:** Done
- **Type:** Process
- **Requested by:** owner · **Date:** 2026-12-21
- **Milestone / era:** M1 / Era I
- **Conflicts with pillars (`22`) or the era rule (`25`):** none

## Problem / goal
Every pull request currently runs the full `CI/server` job — uncached `dotnet restore`, `dotnet format`, Release build, all fast tests, all Testcontainers/Docker integration tests (including M1-13's `ContainerImageTests`), and `DocTools check` — even when the PR only changes `client/` or `docs/` files (such as PR #130). This adds several minutes of unnecessary wait time on client and documentation PRs and re-downloads NuGet packages on every server run.

## Proposal
Update `.github/workflows/ci.yml` (two changes, options 1 and 3 chosen by the owner):
1. **Path-filter inside the `server` job on pull requests:** Fetch full history (`fetch-depth: 0`) and inspect `git diff --name-only "origin/${{ github.base_ref }}...HEAD"`. If no server-relevant file changed (`server/`, `shared/`, `tools/`, `deploy/`, `scripts/ops/`, `docs/reference/generated/`, `Dockerfile`, `.dockerignore`, `global.json`, `.editorconfig`, `dotnet-tools.json`, `.github/workflows/ci.yml`), skip the .NET setup, build, test, and DocTools steps so the `server` job completes green in a few seconds while keeping branch protection (`main-protection` requires `docs` and `server`) satisfied. On non-PR events (`push` to `main`), always run the full `server` job.
2. **Cache NuGet packages:** Enable `cache: true` with `cache-dependency-path: '**/packages.lock.json'` on `actions/setup-dotnet@v6` so repeated server CI runs reuse cached NuGet packages.

## Acceptance criteria
- [x] On pull requests touching no server-relevant paths (e.g. client-only or docs-only PRs), `CI/server` skips .NET restore/build/tests and exits green.
- [x] On pull requests touching any server-relevant path (including `.github/workflows/ci.yml`), and on every push to `main`, `CI/server` runs the full restore, format check, build, fast tests, integration tests, and generated-docs check.
- [x] `actions/setup-dotnet@v6` enables NuGet caching keyed on `**/packages.lock.json`.
- [x] `core-instructions/18-git-and-ci.md` documents the path filter and NuGet cache behavior.

## Out of scope
- Splitting `Category=Integration` or `ContainerImageTests` off server-touching PRs (owner chose options 1 and 3 only).
- Changing branch protection rulesets on GitHub.

## Impact analysis
| Area | Impact | Files / docs |
|---|---|---|
| Engine (`04`) | none | — |
| Content (`23`, JSON) | none | — |
| API (`05`) | none | — |
| Data / migration (`06`) | none | — |
| Security (`07`) | none | — |
| Client (`09`) | none (client-only PRs get faster `CI/server` turnaround) | — |
| Docs (recipes in `19`) | CI workflow doc, CR index, build log, progress, changelog | `core-instructions/18-git-and-ci.md`, `docs/changes/README.md`, `docs/build-log/`, `13-progress.md`, `CHANGELOG.md` |
| Tests (`08`) | No test removed or weakened; `push` to `main` still runs the full server + repository suite unconditionally | `.github/workflows/ci.yml` |

## Risks and alternatives
- **Risk:** A `client/`-only PR that breaks a cross-repo guardrail checked by `CityBuilder.Repository.Tests` (XML docs, secret scan, `ApiErrorCodes`) or `DocTools` (`.asmdef` change) will not be caught until `push` to `main` unless run locally via `scripts/dev/test.sh repo` as required by the session protocol. Mitigated by running `test.sh` locally per task and unconditionally running the full `server` job on `main`.
- **Alternative:** Use workflow-level `paths:` filters. Rejected because `main-protection` requires the `server` status check to report success on every PR; a workflow-level skip leaves required checks permanently pending.

## Tasks (filled in after approval)
| ID | Title | Model | Status |
|---|---|---|---|
| CR-0022-T1 | Path-filter CI server job on PRs and cache NuGet packages | Gemini | Done |

## Owner approval
- Approved on: 2026-12-21 — owner asked "do we really need to run these long tests in github?", reviewed options 1–3, and replied: "do 1 and 3" (covering G-Scope and G-Rules for `.github/workflows/ci.yml`).
