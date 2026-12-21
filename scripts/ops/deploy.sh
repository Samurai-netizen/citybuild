#!/usr/bin/env bash
# One-command deploy script for CityBuilder.Api to staging or production on a Docker VPS (M1-13).
# Builds the local Dockerfile, streams the image over SSH (no container registry required), runs EF Core migrations explicitly via
# `--migrate`, swaps the target API container, verifies HTTPS /health, and rolls back automatically to the previous tag on failure.
#
# Usage:
#   DEPLOY_HOST=root@<vps-ip> bash scripts/ops/deploy.sh <staging|production> [tag]
#
# Optional environment variables:
#   DEPLOY_HOST      SSH target, e.g. deploy@203.0.113.10 (required)
#   DEPLOY_DIR       Remote directory holding deploy/ (default: /opt/citybuilder)
#   DEPLOY_PLATFORM  Docker target platform (default: linux/amd64)
#   HEALTH_TIMEOUT   Seconds to wait for /health after container swap (default: 45)
set -euo pipefail

# Prints usage instructions to stderr and exits with code 2.
usage() {
  echo "Usage: DEPLOY_HOST=user@host bash scripts/ops/deploy.sh <staging|production> [tag]" >&2
  exit 2
}

# Updates a KEY=VALUE line inside /etc/citybuilder/compose.env on the remote host.
set_remote_tag() {
  local host="$1"
  local key="$2"
  local value="$3"
  ssh "$host" "python3 -c '
import pathlib, re, sys
p = pathlib.Path(\"/etc/citybuilder/compose.env\")
key, val = sys.argv[1], sys.argv[2]
text = p.read_text() if p.exists() else \"\"
pattern = re.compile(rf\"^{re.escape(key)}=.*$\", re.M)
line = f\"{key}={val}\"
text = pattern.sub(line, text) if pattern.search(text) else (text.rstrip() + \"\n\" + line + \"\n\")
p.write_text(text)
' '$key' '$value'"
}

# Polls the HTTPS health endpoint until it returns HTTP 200 with body Healthy, or returns 1 on timeout.
wait_for_health() {
  local url="$1"
  local timeout="$2"
  local deadline=$((SECONDS + timeout))
  while [ "$SECONDS" -lt "$deadline" ]; do
    local body
    body="$(curl -fsS --max-time 5 "$url" 2>/dev/null || true)"
    if [ "$body" = "Healthy" ]; then
      return 0
    fi
    sleep 2
  done
  return 1
}

[ $# -ge 1 ] && [ $# -le 2 ] || usage
env_name="$1"
case "$env_name" in
  staging)
    service="api-staging"
    env_file="/etc/citybuilder/staging.env"
    tag_key="STAGING_IMAGE_TAG"
    domain_key="STAGING_DOMAIN"
    ;;
  production)
    service="api-prod"
    env_file="/etc/citybuilder/prod.env"
    tag_key="PROD_IMAGE_TAG"
    domain_key="PROD_DOMAIN"
    ;;
  *)
    usage
    ;;
esac

: "${DEPLOY_HOST:?Set DEPLOY_HOST (for example: DEPLOY_HOST=deploy@203.0.113.10)}"
deploy_dir="${DEPLOY_DIR:-/opt/citybuilder}"
platform="${DEPLOY_PLATFORM:-linux/amd64}"
health_timeout="${HEALTH_TIMEOUT:-45}"

root="$(git rev-parse --show-toplevel)"
cd "$root"

short_sha="$(git rev-parse --short HEAD)"
tag="${2:-$(date -u +%Y%m%d%H%M%S)-${short_sha}}"
image="citybuilder-api:${tag}"

echo "[deploy] Building ${image} (${platform})..."
docker build --platform "$platform" -f Dockerfile -t "$image" .

echo "[deploy] Syncing deploy/ configuration to ${DEPLOY_HOST}:${deploy_dir}/deploy/..."
ssh "$DEPLOY_HOST" "mkdir -p '${deploy_dir}/deploy'"
scp -q deploy/docker-compose.prod.yml deploy/Caddyfile "${DEPLOY_HOST}:${deploy_dir}/deploy/"

echo "[deploy] Streaming ${image} over SSH..."
docker save "$image" | gzip -1 | ssh "$DEPLOY_HOST" "gunzip -c | docker load"

prev_tag="$(ssh "$DEPLOY_HOST" "grep -E '^${tag_key}=' /etc/citybuilder/compose.env 2>/dev/null | cut -d= -f2- || true")"
target_domain="$(ssh "$DEPLOY_HOST" "grep -E '^${domain_key}=' /etc/citybuilder/compose.env | cut -d= -f2-")"
compose_cmd="docker compose -f '${deploy_dir}/deploy/docker-compose.prod.yml' --env-file /etc/citybuilder/compose.env"

echo "[deploy] Ensuring postgres is healthy..."
ssh "$DEPLOY_HOST" "${compose_cmd} up -d postgres"

network_name="$(ssh "$DEPLOY_HOST" "${compose_cmd} ps -q postgres | xargs docker inspect -f '{{range \$k, \$v := .NetworkSettings.Networks}}{{\$k}}{{end}}'")"

echo "[deploy] Running EF Core migrations (--migrate) for ${env_name}..."
ssh "$DEPLOY_HOST" "docker run --rm --network '${network_name}' --env-file '${env_file}' -e ASPNETCORE_ENVIRONMENT=Production '${image}' --migrate"

echo "[deploy] Updating ${service} to ${tag}..."
set_remote_tag "$DEPLOY_HOST" "$tag_key" "$tag"
ssh "$DEPLOY_HOST" "${compose_cmd} up -d --no-deps '${service}' && ${compose_cmd} up -d caddy"

health_url="https://${target_domain}/health"
echo "[deploy] Checking ${health_url} (timeout ${health_timeout}s)..."
if wait_for_health "$health_url" "$health_timeout"; then
  echo "[deploy] OK: ${env_name} is live on ${image} (${health_url} -> Healthy)"
  exit 0
fi

echo "[deploy] FAILED: ${health_url} did not return Healthy within ${health_timeout}s." >&2
if [ -n "$prev_tag" ] && [ "$prev_tag" != "$tag" ]; then
  echo "[deploy] Rolling back ${service} to previous tag ${prev_tag}..." >&2
  set_remote_tag "$DEPLOY_HOST" "$tag_key" "$prev_tag"
  ssh "$DEPLOY_HOST" "${compose_cmd} up -d --no-deps '${service}'"
fi
exit 1
