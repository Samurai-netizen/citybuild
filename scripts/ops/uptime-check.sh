#!/usr/bin/env bash
# External uptime probe for CityBuilder.Api with Telegram Bot API alerting on state transitions (M1-13).
# Checks HEALTH_URL (expects HTTP 200 and body "Healthy") and sends a Telegram message when the service goes DOWN or RECOVERS.
# Run every 5 minutes from a machine outside the game VPS (or cron) so full-VPS outages trigger an alert.
#
# Usage:
#   HEALTH_URL=https://api.example/health TELEGRAM_BOT_TOKEN=... TELEGRAM_CHAT_ID=... bash scripts/ops/uptime-check.sh
#   TELEGRAM_BOT_TOKEN=... TELEGRAM_CHAT_ID=... bash scripts/ops/uptime-check.sh --test-alert
#
# Optional environment variables:
#   STATE_FILE       Path recording the last known state (default: /tmp/citybuilder-uptime.state)
#   TIMEOUT_SECONDS  HTTP request timeout in seconds (default: 10)
set -euo pipefail

# Sends a plain-text notification to the configured Telegram chat via the Bot API.
send_telegram() {
  local message="$1"
  : "${TELEGRAM_BOT_TOKEN:?Set TELEGRAM_BOT_TOKEN}"
  : "${TELEGRAM_CHAT_ID:?Set TELEGRAM_CHAT_ID}"
  curl -fsS --max-time 10 \
    -X POST "https://api.telegram.org/bot${TELEGRAM_BOT_TOKEN}/sendMessage" \
    --data-urlencode "chat_id=${TELEGRAM_CHAT_ID}" \
    --data-urlencode "text=${message}" >/dev/null
}

if [ "${1:-}" = "--test-alert" ]; then
  send_telegram "[CityBuilder] Test alert OK ($(date -u +%Y-%m-%dT%H:%M:%SZ))"
  echo "[uptime] Test Telegram alert sent."
  exit 0
fi

: "${HEALTH_URL:?Set HEALTH_URL (for example: https://citybuild-api.duckdns.org/health)}"
state_file="${STATE_FILE:-/tmp/citybuilder-uptime.state}"
timeout_seconds="${TIMEOUT_SECONDS:-10}"
now_utc="$(date -u +%Y-%m-%dT%H:%M:%SZ)"

prev_state="up"
if [ -f "$state_file" ]; then
  prev_state="$(cat "$state_file")"
fi

body="$(curl -fsS --max-time "$timeout_seconds" "$HEALTH_URL" 2>/dev/null || true)"
if [ "$body" = "Healthy" ]; then
  if [ "$prev_state" != "up" ]; then
    send_telegram "[CityBuilder] RECOVERED: ${HEALTH_URL} returned Healthy at ${now_utc}"
  fi
  printf '%s' "up" > "$state_file"
  exit 0
fi

if [ "$prev_state" != "down" ]; then
  send_telegram "[CityBuilder] DOWN: ${HEALTH_URL} failed health check at ${now_utc} (body: ${body:-<empty/error>})"
fi
printf '%s' "down" > "$state_file"
exit 1
