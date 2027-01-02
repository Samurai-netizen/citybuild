# Backup and Restore Drill Log

This page records executed backup and restore drills for CityBuilder's PostgreSQL 18.6 database (`docs/operations/README.md` → Backups and restore).

## Drill #1 — 2026-12-21 (M1-13 verification)

- **Environment:** Local Docker `postgres:18.6` (same image pinned in `deploy/docker-compose.prod.yml` and `core-instructions/06-data-model.md`).
- **Source database:** `citybuilder_prod` (owned by non-superuser role `citybuilder_prod`), seeded from `server/tests/CityBuilder.IntegrationTests/Fixtures/release-before-m1-12-dump.sql`, migrated to the current schema via `ASPNETCORE_ENVIRONMENT=Production ... dotnet run --project server/src/CityBuilder.Api -- --migrate`, plus 1 row inserted into `client_error_reports`.
- **Target database:** Empty `citybuilder_restore_drill` (owned by non-superuser role `citybuilder_restore_drill`).
- **Commands executed:**
  1. Backup: `pg_dump -U postgres -d citybuilder_prod --format=custom --no-owner --no-privileges > drill.dump`
  2. Archive check: `pg_restore --list < drill.dump` → **129 entries**, **51,895 bytes**, elapsed **< 1 s**, SHA-256 `512b67e255bf953148f0df243c02cd056092411ccde0657cece0c9dfd2aafa36`.
  3. Restore: `pg_restore -U postgres -d citybuilder_restore_drill --role=citybuilder_restore_drill --no-owner --no-privileges --exit-on-error < drill.dump` → elapsed **< 1 s**, exit code **0**.
- **Issue caught and fixed during drill:** The initial draft of `scripts/ops/restore-db.sh` attempted `REASSIGN OWNED BY postgres TO <target_owner>` after `pg_restore`, which PostgreSQL 18 rejects because `postgres` owns system objects. Replaced it with `pg_restore --role=<target_owner>` so all 25 restored public tables are natively owned by the application role.
- **Post-restore verification (queried as non-superuser `citybuilder_restore_drill`):**
  - `pg_tables` ownership: **25 / 25** public tables owned by `citybuilder_restore_drill`.
  - Row counts: `players=1`, `cities=1`, `city_buildings=2`, `city_stores=1`, `ledger_entries=1`, `command_receipts=1`, `player_events=1`, `client_error_reports=1`.
  - Spot check: `cities` row preserved (`town_name = 'Old Crossing'`, `purse = 1250`, `state_version = 7`).
- **Outcome:** **PASS.** Repeat on the live f3cloud VPS into `citybuilder_staging` after the first production backup runs.

## Drill #2 — CR-0042-T15 legacy cities

`LegacyCityRestoreDatabaseTests` runs in a disposable PostgreSQL 18.6 container. It settles three synthetic towns to the cutover
second with `era1-15`.

| Fixture | State checked |
|---|---|
| Packed town | Ten cottages, no Town Hall and every eligible starting tile occupied |
| Working town | Full log warehouse, six assigned scribes, active and queued construction, and a walking courier carrying logs |
| Chartered town | Completed `town_charter`, a previously claimed goal and a claim receipt with its original reward |

The drill takes a custom archive at the `StaffedResearch` schema boundary and restores it into two separate empty databases.
The first copy receives `FoundingCityState` and runs with `era1-founding-1` as the creation default and `era1-15` available for
existing towns. It checks the stored catalog, exact city state, ledger, receipts and events against a checksum recorded at cutover.
It replays the pre-upgrade reward, interrupts a write between save and commit, and retries the same request ID. Each replay keeps
the checksum unchanged. The second copy verifies the recovered migration history and reproduces the cutover checksum after
applying the additive migration again.

Before moving real towns to founding rules, agree how to handle cottages above the new limit, paid queues, and towns without a
free Hall tile. Keep existing towns on their saved catalog until the conversion can preserve their buildings, paid work, stock and
claimed rewards and can be reversed. The synthetic drill covers recovery from the pre-upgrade archive. A live recovery that
follows new player writes needs a plan for those writes.

Run the rehearsal from the repository root with Docker running.

```bash
bash scripts/dev/test.sh int-db LegacyCityRestoreDatabaseTests
```
