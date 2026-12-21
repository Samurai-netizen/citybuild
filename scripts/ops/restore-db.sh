#!/usr/bin/env bash
# Restores a custom-format PostgreSQL dump into a target database and prints post-restore row counts (M1-13).
# Refuses to overwrite citybuilder_prod unless --confirm-production is passed explicitly.
#
# Usage:
#   bash scripts/ops/restore-db.sh <dump_file> <target_database> [--confirm-production]
#
# Optional environment variables:
#   COMPOSE_FILE   Path to docker-compose.prod.yml (default: /opt/citybuilder/deploy/docker-compose.prod.yml)
#   COMPOSE_ENV    Path to compose.env (default: /etc/citybuilder/compose.env)
#   PG_ADMIN_USER  PostgreSQL superuser role (default: postgres)
#   TARGET_OWNER   Role that will own the restored database (default: same as target_database)
set -euo pipefail

# Prints usage instructions and exits with code 2.
usage() {
  echo "Usage: bash scripts/ops/restore-db.sh <dump_file> <target_database> [--confirm-production]" >&2
  exit 2
}

# Prints table row counts from the restored database to confirm data integrity.
print_row_counts() {
  local compose_file="$1"
  local compose_env="$2"
  local pg_user="$3"
  local db_name="$4"
  docker compose -f "$compose_file" --env-file "$compose_env" exec -T postgres \
    psql -U "$pg_user" -d "$db_name" -v ON_ERROR_STOP=1 -c "
SELECT 'players' AS table_name, COUNT(*) AS rows FROM players
UNION ALL SELECT 'cities', COUNT(*) FROM cities
UNION ALL SELECT 'city_buildings', COUNT(*) FROM city_buildings
UNION ALL SELECT 'ledger_entries', COUNT(*) FROM ledger_entries
UNION ALL SELECT 'command_receipts', COUNT(*) FROM command_receipts
UNION ALL SELECT 'player_events', COUNT(*) FROM player_events
UNION ALL SELECT 'client_error_reports', COUNT(*) FROM client_error_reports;"
}

[ $# -ge 2 ] && [ $# -le 3 ] || usage
dump_file="$1"
target_db="$2"
confirm="${3:-}"

[ -f "$dump_file" ] || { echo "[restore] ERROR: dump file not found: ${dump_file}" >&2; exit 1; }
if [ "$target_db" = "citybuilder_prod" ] && [ "$confirm" != "--confirm-production" ]; then
  echo "[restore] Refusing to overwrite citybuilder_prod without --confirm-production." >&2
  exit 2
fi

compose_file="${COMPOSE_FILE:-/opt/citybuilder/deploy/docker-compose.prod.yml}"
compose_env="${COMPOSE_ENV:-/etc/citybuilder/compose.env}"
pg_user="${PG_ADMIN_USER:-postgres}"
target_owner="${TARGET_OWNER:-$target_db}"

echo "[restore] Dropping and recreating ${target_db} (owner: ${target_owner})..."
docker compose -f "$compose_file" --env-file "$compose_env" exec -T postgres \
  psql -U "$pg_user" -d postgres -v ON_ERROR_STOP=1 \
  -c "SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE datname = '${target_db}' AND pid <> pg_backend_pid();" \
  -c "DROP DATABASE IF EXISTS \"${target_db}\";" \
  -c "CREATE DATABASE \"${target_db}\" OWNER \"${target_owner}\";"

echo "[restore] Restoring ${dump_file} into ${target_db} as role ${target_owner}..."
docker compose -f "$compose_file" --env-file "$compose_env" exec -T postgres \
  pg_restore -U "$pg_user" -d "$target_db" --role="$target_owner" --no-owner --no-privileges --exit-on-error < "$dump_file"

echo "[restore] Verifying row counts..."
print_row_counts "$compose_file" "$compose_env" "$pg_user" "$target_db"
echo "[restore] OK: restored ${dump_file} into ${target_db}"
