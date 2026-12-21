#!/usr/bin/env bash
# Daily PostgreSQL backup script for CityBuilder (M1-13).
# Runs pg_dump --format=custom inside the postgres container, writes a timestamped dump and SHA-256 checksum to BACKUP_DIR, and
# prunes backups older than RETENTION_DAYS (default: 14).
#
# Usage:
#   bash scripts/ops/backup-db.sh [database_name]
#
# Optional environment variables:
#   COMPOSE_FILE     Path to docker-compose.prod.yml (default: /opt/citybuilder/deploy/docker-compose.prod.yml)
#   COMPOSE_ENV      Path to compose.env (default: /etc/citybuilder/compose.env)
#   BACKUP_DIR       Destination directory on host (default: /var/backups/citybuilder)
#   PG_ADMIN_USER    PostgreSQL superuser/dump role (default: postgres)
#   RETENTION_DAYS   Days to keep local dump files (default: 14)
set -euo pipefail

# Verifies that the generated dump archive is non-empty and readable by pg_restore --list.
verify_dump() {
  local compose_file="$1"
  local compose_env="$2"
  local dump_file="$3"
  [ -s "$dump_file" ] || { echo "[backup] ERROR: dump file is empty: ${dump_file}" >&2; return 1; }
  docker compose -f "$compose_file" --env-file "$compose_env" exec -T postgres pg_restore --list < "$dump_file" >/dev/null
}

db_name="${1:-citybuilder_prod}"
compose_file="${COMPOSE_FILE:-/opt/citybuilder/deploy/docker-compose.prod.yml}"
compose_env="${COMPOSE_ENV:-/etc/citybuilder/compose.env}"
backup_dir="${BACKUP_DIR:-/var/backups/citybuilder}"
pg_user="${PG_ADMIN_USER:-postgres}"
retention_days="${RETENTION_DAYS:-14}"

install -d -m 700 "$backup_dir"
stamp="$(date -u +%Y%m%dT%H%M%SZ)"
dump_file="${backup_dir}/${db_name}-${stamp}.dump"

echo "[backup] Dumping ${db_name} to ${dump_file}..."
docker compose -f "$compose_file" --env-file "$compose_env" exec -T postgres \
  pg_dump -U "$pg_user" -d "$db_name" --format=custom --no-owner --no-privileges > "$dump_file"
chmod 600 "$dump_file"

verify_dump "$compose_file" "$compose_env" "$dump_file"
sha256sum "$dump_file" > "${dump_file}.sha256"
chmod 600 "${dump_file}.sha256"

echo "[backup] Pruning backups older than ${retention_days} days in ${backup_dir}..."
find "$backup_dir" -maxdepth 1 -type f \( -name "${db_name}-*.dump" -o -name "${db_name}-*.dump.sha256" \) -mtime "+${retention_days}" -delete

size_bytes="$(wc -c < "$dump_file" | tr -d ' ')"
echo "[backup] OK: ${dump_file} (${size_bytes} bytes)"
