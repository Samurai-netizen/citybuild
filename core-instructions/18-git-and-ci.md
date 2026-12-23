# Git, GitHub and CI

The repository on GitHub is the single place where all work and all context live.

## Branches
- `main` is protected (ruleset `main-protection`): always green and always releasable. Nobody pushes to it directly. Changes arrive only through PRs.
- One branch per task: `task/<ID>-<short-slug>`, e.g. `task/M0-15-invariant-properties` or `task/CR-0007-T1-cancel-research`.
- `rescue/<date>-<ID>` holds unexplained leftovers found during recovery (`16` §F).
- Start every task from an up-to-date `main`. Stacking a branch on an unmerged PR needs the owner's OK.

## Commits
- Format (checked by `.githooks/commit-msg`): `<type>(<ID>): <summary>`
  - `type` ∈ `feat fix test docs refactor perf build ci chore wip`; `ID` = task or CR id (`M0-15`, `CR-0007`, `CR-0007-T1`); a plan task
    that the owner split carries a letter (`M0-07a`, `M0-07b`); a group of plan tasks the owner merged into one carries a capital
    letter (`M0-A`, `docs/plan/M1-PLAN.md` §3); CI checks the same pattern
  - the owner may use `repo` or `kit` as the ID for maintenance
  - example: `feat(M0-32): keep labor progress when workers are reassigned`
- Each commit leaves the build green, except `wip(...)` checkpoint commits on task branches, which say what's broken in the body.
- Push at every checkpoint (`16` §D). Unpushed work is lost if the next coder runs elsewhere.
- Never: `--no-verify`, force-push, amending or rebasing pushed commits, committing secrets, or committing on `main`.

## Pull requests
- One PR per task, opened by the AI at the end of `/finish-task` with `gh pr create`.
  The title is the commit format (`feat(M0-15): …`), and the body fills `.github/pull_request_template.md`.
- To be mergeable, the PR needs: CI green, review findings resolved (the self-review of `16` §E, for `[O]` tasks), and the owner's OK, which is the merge itself
  (the ruleset requires 0 approvals, see GitHub settings).
- **The owner merges** with "Squash and merge"; GitHub deletes the branch automatically. The AI never merges.
  The build log keeps the step-by-step history that squashing removes from `main`.

## Post-merge cleanup

After each owner-merged task, update the owner’s primary local checkout. Fetch and prune `origin`, switch the primary checkout to `main` and fast-forward it to `origin/main`. Preserve the owner’s working files. If Git would overwrite them or `main` cannot fast-forward, report the blocker.

Delete the finished local task branch once the merge is confirmed and the branch has no work beyond the merged PR. For a squash merge, verify that the local branch tip matches the merged PR’s recorded head and that the squash commit is in `origin/main`. Keep open PR branches, branches with local-only work and branches checked out in other worktrees.

## Git hooks (any tool, local)
Run `bash scripts/dev/setup-hooks.sh` once per clone. It sets `core.hooksPath=.githooks`.
- `pre-commit`: blocks commits on `main` (the owner can override with `ALLOW_MAIN_COMMIT=1`, local only: such a commit can't be pushed, see GitHub settings)
  and runs `scripts/dev/check-docs.sh`.
- `commit-msg`: enforces the commit format.
AI coders must never bypass hooks or set `ALLOW_MAIN_COMMIT`.

## Claude Code guardrails (`.claude/settings.json`)
- **Deny:** force-push, pushing to `main`, hand-editing generated docs, reading `.env`.
- **Ask:** destructive git (`reset --hard`, `clean`, `rebase`, `merge`), `gh pr merge`, `rm -rf`, dropping databases or volumes, and edits to protected files.
- **Hooks:**
  - session start prints the repo state;
  - a Bash guard (`.claude/hooks/guard-bash.sh`) blocks `--no-verify`, commits on `main`, pushes to `main`, force-pushes and the
    owner's `ALLOW_MAIN_COMMIT` override. It ignores quoted text, comments and here-document bodies, and tests each command of an
    `&&` / `;` / `|` chain on its own. It is best effort: it catches mistakes, it does not stop a determined bypass.
    After changing it, run `bash scripts/dev/test-guard-bash.sh`;
  - a Stop hook refuses to end a turn while code changes are not checkpointed in the resume point and build log.

## CI (`.github/workflows/ci.yml`, runs on every PR and on `main`)
| Job | Steps | Active from |
|---|---|---|
| `docs` | `check-docs.sh` (+ PR checks against the base branch) → commit subjects (PRs) → the handbook builds (`docs-site.sh build`: links, anchors, sidebar) | Day 0; the site build CR-0002 |
| `detect` | path check on PRs (skips if nothing changed under `server/`, `shared/`, `tools/`, `deploy/`, `scripts/ops/`, `docs/reference/generated/`, `Dockerfile`, `.dockerignore`, `global.json`, `.editorconfig`, `dotnet-tools.json`, or `.github/workflows/ci.yml`; always runs on `main`) | CR-0022 |
| `fast` | Release build and fast tests | CR-0025 |
| `integration` | Format check, Release build, integration tests (Docker) and generated docs check (`dotnet run --project tools/DocTools -c Release -- check`) | CR-0025 |
| `server` | Required result. Detection must succeed and both jobs must pass or both skip as directed by detection. | CR-0025 |

After detection, `fast` and `integration` run in parallel. Each uses a locked restore and the NuGet cache keyed on `**/packages.lock.json`.
The handbook runs independently of server detection.

The workflow `.github/workflows/docs-site.yml` ("Handbook site") builds the handbook again on every push to `main` and publishes it to
GitHub Pages (https://samurai-netizen.github.io/citybuild/); it has a `workflow_dispatch` trigger for a manual rerun.
Unity tests are not in CI (they need a Unity license on the runner). They run locally via `scripts/dev/test-unity.sh`
and their results go in the build log. Revisit in M3.

## GitHub settings (Day 0; applied by M0-01 via `gh api`)
- Ruleset `main-protection` on the default branch (Settings → Rules → Rulesets):
  - require a pull request before merging (0 approvals, because the owner's account opens the AI's PRs), squash only;
  - require status checks `docs` and `server` to pass;
  - block force pushes and deletions; require linear history.
  - No bypass actors, so even the owner changes `main` through a PR. `ALLOW_MAIN_COMMIT` only lifts the local hook.
- Settings → General → Pull Requests: squash merging only (title = PR title); automatically delete head branches.
- Security: secret scanning with push protection, Dependabot alerts and security updates. Dependabot (`.github/dependabot.yml`) also
  proposes monthly updates of the CI actions and of the handbook's npm packages (one group); the owner decides (G-Dependency).
- Pages: source "GitHub Actions" (turned on in CR-0002 with `gh api -X POST repos/{owner}/{repo}/pages -f build_type=workflow`); the
  `github-pages` environment deploys only from `main`.
- The repository is **public** (owner directive OD-7 in `15`). Never commit secrets, tokens or personal data;
  local configuration stays in ignored files (`.env`, `*.local.json`).
- Check the current state: `gh api repos/{owner}/{repo}/rules/branches/main` and `gh api repos/{owner}/{repo}`.

## Line endings and large files
`.gitattributes` normalizes text to LF (`.ps1` and `.bat` stay CRLF) and marks binaries. Unity scenes and assets are
text (Force Text). Large art and audio will use Git LFS from M1 (decision when the first real art arrives).
