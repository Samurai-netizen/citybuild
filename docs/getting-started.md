# Getting Started

How to get from a clean machine to a running project. Every command here must work. Tasks that add commands update this page.

## Prerequisites
| Tool | Version | Notes |
|---|---|---|
| Git | any recent | On Windows: Git for Windows (provides Git Bash, which the scripts and hooks need) |
| GitHub CLI `gh` | any recent | For opening PRs from the terminal; optional but recommended |
| .NET SDK | 10.0.401 or a newer 10.0 SDK | `global.json` pins 10.0.401 (`rollForward: latestFeature`); with an older SDK, SDK commands such as `dotnet build` fail with "A compatible .NET SDK was not found" (`dotnet --list-sdks` shows what is installed) |
| Docker Desktop | current | PostgreSQL and integration tests (Testcontainers) |
| Unity Hub + Unity | 6.3 LTS; the project is on 6000.3.25f1 (`client/CityBuilder/ProjectSettings/ProjectVersion.txt`) | Android Build Support for device builds |
| Node.js | 20 or newer (CI uses 24) | Only for the handbook site (`website/`); `npm` comes with it |
| Blender | 5.2 | Only to rebuild the art (`art/README.md`); the game, CI and the tests do not need it |
| Claude Code | current | Or any AI coding tool that reads `AGENTS.md` |

## First-time setup (owner, Day 0)
1. Create a GitHub repository (public, owner directive OD-7) and clone it.
2. Copy the instruction kit into the clone's root (`AGENTS.md` must sit at the top level, next to `.github/` and `.claude/`).
3. `bash scripts/dev/setup-hooks.sh`: enables the git hooks.
4. `bash scripts/dev/check-docs.sh` should print `check-docs: OK`.
5. First commit on `main` (owner-only override): `ALLOW_MAIN_COMMIT=1 git commit -m "chore(kit): add instruction kit"`, then `git push`.
6. GitHub → Settings: the `main` ruleset, squash-only merges and security settings (`core-instructions/18-git-and-ci.md`).
   After this step, `main` changes only through PRs, including the owner's own `chore(kit)` changes.
7. Start Claude Code in the folder (`claude`) and run `/context` to check that `CLAUDE.md` loaded `AGENTS.md`,
   `02-principles.md` and `13-progress.md`. Accept the workspace trust prompt, so the project's permission rules apply.

## A new clone
The order that takes a fresh clone to a running, tested project (checked on a clean clone in M0-77). Prerequisites above first.
1. `git clone https://github.com/Samurai-netizen/citybuild.git` and `cd citybuild`.
2. `bash scripts/dev/setup-hooks.sh`, then `bash scripts/dev/check-docs.sh` prints `check-docs: OK`.
3. `dotnet tool restore` (the pinned `dotnet-ef`), then `dotnet build server/CityBuilder.slnx`.
4. The database, steps 1 to 3 of [Database](#database): `.env`, the API's secrets, `docker compose up -d postgres`.
5. `dotnet run --project server/src/CityBuilder.Api`: it applies the migrations; `curl http://localhost:8080/health` prints `Healthy`,
   and the dev login of the Run table answers a token.
6. Tests: `bash scripts/dev/test.sh fast`, then `bash scripts/dev/test.sh int-db` (Docker running).
7. Unity (Editor closed): `<UNITY> -batchmode -quit -projectPath client/CityBuilder -logFile -` resolves the packages, the engine among
   them (`file:../../../shared/Simulation`), and compiles; exit code 0 and no `error CS` (`client/README.md`).

**A second clone on the same machine** shares two things with the first unless you change them:
- the API's user-secrets: they are stored per `UserSecretsId` (`citybuilder-api`), not per folder, so `dotnet user-secrets set` in the
  second clone overwrites the first one's connection string and signing key. Give the second clone its values as environment variables
  instead: `ConnectionStrings__CityBuilder` and `Auth__SigningKey`, set in the shell that runs `dotnet run`.
- the database: compose names the container and the volume after the folder (`citybuild-postgres-1`, `citybuild_postgres-data`). Clone
  into another folder name (or set `COMPOSE_PROJECT_NAME` in its `.env`) and pick another `POSTGRES_PORT`.
Also only one API can listen on port 8080 (Troubleshooting).

## Run (filled in as tasks make commands real)
| What | Command | Since |
|---|---|---|
| Docs and process checks | `bash scripts/dev/check-docs.sh` | Day 0 |
| Validate delivered assets against an asset request and `LICENSES.md` (`core-instructions/27-asset-pipeline.md`) | `bash scripts/dev/check-assets.sh docs/assets/requests/AR-M1-09.md` (tests: `bash scripts/dev/test-check-assets.sh`) | M1-09 |
| Build the handbook as CI does (fails on broken links, anchors, pages missing from the sidebar) | `bash scripts/dev/docs-site.sh build` (first run installs the pinned packages) | CR-0002-T1 |
| Preview the handbook while editing (live reload) | `bash scripts/dev/docs-site.sh start` → http://localhost:3000/citybuild/ (published: https://samurai-netizen.github.io/citybuild/) | CR-0002-T1 |
| Print a task spec | `bash scripts/dev/show-task.sh M0-01` | Day 0 |
| Set up a cloud coding session (installs the .NET SDK of `global.json` if `dotnet` is missing, enables the hooks, restores the server packages) | paste or run `bash scripts/dev/cloud-setup.sh` as the session's setup step | repo (PR #83) |
| Test the Claude Code Bash guard (after changing `.claude/hooks/guard-bash.sh`; `core-instructions/18-git-and-ci.md`) | `bash scripts/dev/test-guard-bash.sh` | KIT-AUDIT-FIXES |
| Build server | `dotnet build server/CityBuilder.slnx` | M0-02 |
| Fast tests | `dotnet test server/CityBuilder.slnx --filter "Category!=Integration"` | M0-02 |
| Integration tests (Docker running; `docs/testing/README.md`) | `dotnet test server/CityBuilder.slnx --filter "Category=Integration"` (one `postgres:18.6` container per run, removed afterwards) | M0-21 |
| Format check (as CI) | `dotnet format server/CityBuilder.slnx --verify-no-changes` | M0-02 |
| Restore exactly the locked package versions (as CI) | `dotnet restore server/CityBuilder.slnx --locked-mode` | M0-02 |
| Database (Docker running; once: `.env` from `.env.example`) | `docker compose up -d postgres`; stop it with `docker compose stop postgres` (section Database below) | M0-19 |
| Restore the pinned `dotnet-ef` tool (once per clone) | `dotnet tool restore` | M0-19 |
| Add a migration | `dotnet ef migrations add <Name> --project server/src/CityBuilder.Infrastructure --startup-project server/src/CityBuilder.Api --output-dir Persistence/Migrations` (`docs/how-to/add-migration.md`) | M0-19 |
| Run API (needs the connection string; in Development it applies pending migrations, so the database must be running) | `dotnet run --project server/src/CityBuilder.Api` → http://localhost:8080 (Development) | M0-02 |
| Is the API up? | `curl http://localhost:8080/health` prints `Healthy`; OpenAPI (Development only): http://localhost:8080/openapi/v1.json | M0-02 |
| Log in (Development; the API running) | `curl -X POST http://localhost:8080/api/v1/auth/dev-login -H 'Content-Type: application/json' -d '{"displayName":"dev1"}'` → `{"accessToken":"…","expiresAtUtc":"…"}`; the first login of a name creates the player and the starter city. Send the token as `Authorization: Bearer <accessToken>` | M0-25 |
| Read the game content and your city (Development; after the login) | `curl http://localhost:8080/api/v1/content -H "Authorization: Bearer $TOKEN"` (the same for every player) and `curl http://localhost:8080/api/v1/city -H "Authorization: Bearer $TOKEN"` (settles your city to now, then shows it). Without a valid token both answer 401 `AUTHENTICATION_REQUIRED` | M0-28 |
| Place a building (Development; after the login) | `curl http://localhost:8080/api/v1/commands/place-building -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" -d "{\"requestId\":\"$(uuidgen)\",\"buildingTypeId\":\"house\",\"x\":0,\"y\":0}"`: answers with the snapshot; the same `requestId` again answers the same; a refusal is Problem Details with a `code` (`05` → Commands) | M0-29 |
| Upgrade a building (Development; after the login) | `curl http://localhost:8080/api/v1/commands/upgrade-building -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" -d "{\"requestId\":\"$(uuidgen)\",\"buildingId\":1}"`: the `id` is the building's in the snapshot; answers with the snapshot (the building `Upgrading`), or Problem Details such as `BUILDING_BUSY` while it is still being built | M0-31 |
| Assign workers (Development; after the login) | `curl http://localhost:8080/api/v1/commands/assign-workers -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" -d "{\"requestId\":\"$(uuidgen)\",\"buildingId\":2,\"workers\":1}"`: an absolute count, 0 pauses; answers with the snapshot (the building `Producing` with its new `phaseEndsAt`), or Problem Details such as `INSUFFICIENT_WORKERS` or `WORKER_LIMIT` | M0-32 |
| Start research (Development; after the login) | `curl http://localhost:8080/api/v1/commands/start-research -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" -d "{\"requestId\":\"$(uuidgen)\",\"researchId\":\"trade_charter\"}"`: the ids are in `GET /content` → `research`; answers with the snapshot (`research.activeId` and `endsAt`, the cost paid), or Problem Details such as `RESEARCH_LOCKED` or `RESEARCH_IN_PROGRESS`; it completes on its own in a later request at `endsAt` | M0-33 |
| Try every endpoint by hand (Development; the API running) | open `docs/api/smoke.http` in a REST client (VS Code's REST Client: "Send Request" above each request): the login, the content, the city, golden scenario #1 command by command, a replay and refusals; its header says how to start from the starter city | M0-36 |
| Run the API with another content file (a draft) | `dotnet run --project server/src/CityBuilder.Api -- --Content:FilePath=/path/to/draft.json` | M0-07b |
| Run the client against the dev API (API running, Editor) | Press Play in `Bootstrap`: the client logs in as the dev player named in `client/CityBuilder/Assets/_Project/Resources/Config/ApiClientSettings.asset` (`devDisplayName`, default `dev1`) and displays the town. Open **i** beside Settings to see the era and connection (`client/README.md`; the whole check, with the server stopped and started: `docs/testing/LOCAL-E2E.md`) | M0-38 |
| Open the Unity project | Unity Hub → Add → `client/CityBuilder` (editor 6000.3.25f1); details and the Bootstrap scene steps: `client/README.md` | M0-04 |
| Does the Unity project compile? (Editor closed) | `<UNITY> -batchmode -quit -projectPath client/CityBuilder -logFile -`, exit code 0 and no `error CS` (`client/README.md`) | M0-04 |
| Make a development player (Editor closed; set `UNITY_EDITOR` first): macOS, Windows, Android or iOS, into `client/CityBuilder/Builds/` | `bash scripts/dev/build-client.sh macos` (`docs/BUILD.md`: running it, Android with `adb reverse`, `-server-url`) | M0-82 |
| Make and verify a signed Android release APK (Editor closed; env vars for `PROD_SERVER_URL` and keystore) | `bash scripts/dev/build-android-release.sh` (`docs/BUILD.md`) | M1-14 |
| Check release build guards and optional built APK manifest (self-tests: `test-check-release-build.sh`) | `bash scripts/dev/check-release-build.sh [--manifest <file>]` | M1-14 |
| Unity tests (Editor closed; set `UNITY_EDITOR` first, `client/README.md` → Run the tests) | `bash scripts/dev/test-unity.sh` (Windows: `pwsh scripts/dev/test-unity.ps1`) | M0-05 |
| Rebuild the Era I models, palette and previews (Blender 5.2; writes the FBX files into the Unity project) | `blender -b --factory-startup --python art/blender/build_all.py` from the repository root (`art/README.md`) | CR-0005-T1 |
| Regenerate the reference pages in `docs/reference/generated/` (after a change to content, errors, endpoints, options, the EF model or the projects) | `dotnet run --project tools/DocTools -- generate` (`docs/modules/DocTools.md`) | M0-61 |
| What does the content do to the economy? (before and after a content change) | `dotnet run --project tools/BalanceSim` writes `artifacts/balance-sim/index.md` and a summary and timeline per strategy × check-in pattern; `--help` lists the options (`docs/how-to/run-balance-simulator.md`) | M0-67 |
| Where do players stop? The player metrics page of the local database (database running; `.env`) | `bash server-panel/panel.sh metrics` (or menu entry 7) writes `server-panel/.run/metrics/report.html` and opens it; the tool's options after it, for example `--exclude devtest`; the tool alone: `dotnet run --project tools/MetricsReport -- --help` (`server-panel/README.md`, `docs/modules/MetricsReport.md`) | CR-0009-T2 |
| Are the committed reference pages current? (as CI) | `dotnet run --project tools/DocTools -- check`: exit 1 lists each page that differs | M0-61 |
| Tests while working: one area or one class, quiet (one line per area, only failures shown; `core-instructions/08-testing-strategy.md` → Test tiers) | `bash scripts/dev/test.sh sim CourierRouteTests` · `bash scripts/dev/test.sh changed` (the areas of the files you changed) · `bash scripts/dev/test.sh fast` | CR-0010 |
| Everything CI runs, locally (docs checks, commit subjects, handbook, format, build, fast and integration tests, DocTools check, Unity tests); a step that cannot run here is skipped with a message and named in the summary (no Docker, no Node.js, `UNITY_EDITOR` unset) | `bash scripts/dev/quality.sh` (PowerShell: `pwsh scripts/dev/quality.ps1`); a quick run: `--only format,build` or `--skip integration,unity` (`-Only` / `-Skip` in PowerShell); exit 1 = a step failed | M0-62 |
| Deploy API to staging or production (`docs/operations/README.md`) | `DEPLOY_HOST=root@<vps-ip> bash scripts/ops/deploy.sh <staging\|production>` (builds `Dockerfile`, runs `--migrate`, swaps container, verifies HTTPS `/health`, auto-rolls back on failure) | M1-13 |
| Back up / restore PostgreSQL or run external Telegram uptime check (`docs/operations/README.md`) | `bash scripts/ops/backup-db.sh`, `bash scripts/ops/restore-db.sh <dump> <db>`, `bash scripts/ops/uptime-check.sh` | M1-13 |

## Configuration
The API reads `server/src/CityBuilder.Api/appsettings.json`, and `dotnet run` applies the launch profile `http`
(`Properties/launchSettings.json`): http://localhost:8080 and `ASPNETCORE_ENVIRONMENT=Development`. Logs are JSON lines on the console; what each line means and how to find a request's lines:
`docs/api/logs-and-correlation.md`.
Any key can be overridden with an environment variable (`:` becomes `__`) or a command-line argument (`-- --Key=value` after `dotnet run`).

Every key with its type, default, the values in `appsettings.json` and `appsettings.Development.json`, its meaning and its allowed range
is in the generated [configuration reference](reference/generated/configuration.md) (from the options classes and their doc comments;
`docs/modules/DocTools.md`). The other generated pages: [content](reference/generated/content.md), [endpoints](reference/generated/endpoints.md),
[error codes](reference/generated/errors.md), [database schema](reference/generated/db-schema.md) and the [project map](reference/generated/project-map.md).

Two keys need care beyond their range:
- `Simulation:DevTimeScale` (Development only): **reset the dev database after changing the scale** (`docker compose down -v`, then start
  again). A higher scale jumps every city years ahead, a lower one leaves them all behind the clock, frozen. Access tokens age at the same
  speed (12 hours last 12 minutes at 60), so the client logs in more often.
- `Content:FilePath` selects the catalog for new cities. To make another catalog available to cities already saved with it, list it
  under `Content:AdditionalFilePaths`. For example, `-- --Content:AdditionalFilePaths:0=content/era1-founding-content.json` loads
  the founding catalog while keeping the configured creation default. The paths are absolute or relative to the app directory. An
  invalid file or duplicate version stops startup. Register every saved version when using more than one catalog.

Secrets come from user-secrets or the environment, never a committed file: the connection string and the signing key.

## Database
PostgreSQL 18.6 runs in Docker (`docker-compose.yml` at the repo root; `core-instructions/06-data-model.md`). Once per clone:
1. `cp .env.example .env` and set your own `POSTGRES_PASSWORD` in `.env` (gitignored; compose refuses to start without
   `POSTGRES_USER`, `POSTGRES_PASSWORD` and `POSTGRES_DB`). `POSTGRES_PORT` (optional, default 5432) is the port on this machine; if 5432 is
   taken, pick another and use it in the connection string below.
2. Give the API the same values (in one line):
   `dotnet user-secrets set ConnectionStrings:CityBuilder "Host=localhost;Port=5432;Database=citybuilder;Username=citybuilder;Password=<your password>" --project server/src/CityBuilder.Api`
   (with the user and database from your `.env`), and a signing key of your own for the access tokens:
   `dotnet user-secrets set Auth:SigningKey "$(openssl rand -base64 48)" --project server/src/CityBuilder.Api`.
3. `docker compose up -d postgres`; `docker compose ps` shows it `healthy` after a few seconds.
4. `dotnet run --project server/src/CityBuilder.Api`: in Development it applies the pending migrations and logs which ones
   ("Database migrated at startup: …").

The data lives in the Docker volume `citybuild_postgres-data` and survives `docker compose down`; `docker compose down -v` deletes it.
A shell in the database: `docker compose exec postgres psql -U citybuilder -d citybuilder`. Schema changes: `docs/how-to/add-migration.md`.

**The test player.** Hand runs against the dev database (a task's check of the real server, a curl try) log in as one player, dev name
`devtest`, instead of a new player per task (owner directive OD-14 in `core-instructions/15-change-control.md`). Its city carries over
from run to run; a run that needs the starter city deletes the player first, which removes its city, rows, ledger and receipts:
```
docker compose exec -T postgres sh -c 'psql -U "$POSTGRES_USER" -d "$POSTGRES_DB" -v ON_ERROR_STOP=1' <<'SQL'
begin;
delete from ledger_entries where city_id in (select c.id from cities c join players p on p.id = c.player_id where p.dev_name = 'devtest');
delete from command_receipts where player_id in (select id from players where dev_name = 'devtest');
delete from cities where player_id in (select id from players where dev_name = 'devtest');
delete from players where dev_name = 'devtest';
commit;
SQL
```
The next dev login as `devtest` creates the player and a starter city again.

To give or take coins or goods instead of starting over (it works on the player the Unity client logs in as, `dev1`; `PLAYER=devtest` for this one): `bash server-panel/panel.sh goods add planks 50 <building id>` (a good goes into that building's store; coins into the purse without an id; also `remove`, `set` and `show`; menu option 6; `server-panel/README.md`).

**The CR-0008 reset (D10).** The migration `LogisticsStoresTripsAndReset` (CR-0008-T1) moves the city-wide stock into building stores and
the purse, and it first deletes every player, city, receipt and ledger row of the database it runs on: the owner's decision D10 in
`docs/changes/CR-0008-logistics-rework.md`. The first `dotnet run` of the API after it (Development applies pending migrations) leaves
an empty dev database; the next dev login creates the player and a starter city of the new model (800 coins, no goods). Tasks that need a
city of the old model can't get one back.
The tables, columns, keys and constraints as built: the generated [database schema](reference/generated/db-schema.md).

## Troubleshooting
Added whenever a setup problem is solved (the build log entry links here).
- **The API stops at startup with "ConnectionStrings:CityBuilder must hold the database connection string":** set it (Database, step 2).
- **The API stops at startup with "Auth:SigningKey must hold the token signing key":** set it (Database, step 2; M0-42).
- **The API stops at startup with an `NpgsqlException`:** the database isn't running (`docker compose up -d postgres`) or the
  connection string doesn't match `.env` (M0-19).
- **`docker compose up` says "required variable POSTGRES_PASSWORD is missing a value":** create `.env` from `.env.example` (M0-19).
- **The API stops at startup with "address already in use" for port 8080:** another API (another clone, the server panel) is running.
  Stop it, or run this one on another port: `dotnet run --project server/src/CityBuilder.Api -- --urls http://localhost:8090`, and point
  curl and the client (`ApiClientSettings.asset`) at that port (M0-77).
- **Unity's batch log prints ".. is not a valid directory name" twice:** harmless; the packages resolve and the project compiles (M0-77).
