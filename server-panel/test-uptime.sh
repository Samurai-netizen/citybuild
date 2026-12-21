#!/usr/bin/env bash
# Tests of `panel.sh uptime-once|uptime-start|uptime-stop` that need no network or real Telegram bot: missing config is refused before
# calling curl; `uptime-once` prints the result to the terminal, sends it to Telegram (keeping the bot token out of curl's arguments),
# and updates the state file; `uptime-start` launches the background daemon, notifies Telegram once, and refuses duplicate starts;
# `uptime-stop` stops the daemon cleanly, removes its PID file, notifies Telegram once, and is a no-op when not running.
# A fake `curl` stands in for the real one and a fake alerts.env (UPTIME_ENV_FILE) for ~/.config/citybuilder/alerts.env.
# Usage: bash server-panel/test-uptime.sh   (exit 0 when every case passes)
set -u

PANEL_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
WORK="$(mktemp -d)"
FAILED=0
TEST_PID_FILE="$WORK/uptime.pid"
TEST_LOG_FILE="$WORK/uptime.log"
TEST_STATE_FILE="$WORK/uptime.state"

# Cleans up any daemon left behind if a test aborts early, then removes the temporary directory.
cleanup() {
  if [ -f "$TEST_PID_FILE" ]; then
    local pid; pid="$(cat "$TEST_PID_FILE" 2>/dev/null || true)"
    if [ -n "$pid" ]; then kill "$pid" 2>/dev/null || true; sleep 0.2; kill -9 "$pid" 2>/dev/null || true; fi
  fi
  rm -rf "$WORK"
}
trap cleanup EXIT

mkdir -p "$WORK/bin"

# Fake curl: handles Telegram POSTs (reading URL from stdin when -K - is given) and health GETs controlled by FAKE_HEALTH_MODE.
cat > "$WORK/bin/curl" <<'FAKE'
#!/usr/bin/env bash
stdin_data=""
want_code=0
prev=""
for arg in "$@"; do
  if [ "$prev" = "-K" ] && [ "$arg" = "-" ]; then
    stdin_data="$(cat)"
  fi
  if [ "$prev" = "-w" ]; then
    want_code=1
  fi
  prev="$arg"
done
if [ -n "$stdin_data" ] || printf '%s\n' "$*" | grep -q "api.telegram.org"; then
  printf 'ARGS:%s\nSTDIN:%s\n---\n' "$*" "$stdin_data" >> "$FAKE_TG_LOG"
  exit "${FAKE_TG_EXIT:-0}"
fi
printf '%s\n' "$*" >> "$FAKE_HEALTH_LOG"
case "${FAKE_HEALTH_MODE:-ok}" in
  ok)
    if [ "$want_code" -eq 1 ]; then printf 'Healthy\n200'; else printf 'Healthy'; fi
    ;;
  bad502)
    if [ "$want_code" -eq 1 ]; then printf 'Bad Gateway\n502'; else printf 'Bad Gateway'; fi
    ;;
  error) echo "curl: (6) Could not resolve host: example.test" >&2; exit 6 ;;
esac
FAKE
chmod +x "$WORK/bin/curl"

export FAKE_TG_LOG="$WORK/tg.log"
export FAKE_HEALTH_LOG="$WORK/health.log"

cat > "$WORK/alerts.env" <<'ENV'
HEALTH_URL="https://api.example.test/health"
TELEGRAM_BOT_TOKEN="123456:TEST_TOKEN_ABC"
TELEGRAM_CHAT_ID="987654321"
ENV
grep -v '^TELEGRAM_BOT_TOKEN=' "$WORK/alerts.env" > "$WORK/alerts-no-token"
sed 's/TELEGRAM_CHAT_ID=.*/TELEGRAM_CHAT_ID="not-a-number"/' "$WORK/alerts.env" > "$WORK/alerts-bad-chat"
sed 's/TELEGRAM_BOT_TOKEN=.*/TELEGRAM_BOT_TOKEN="bad"/' "$WORK/alerts.env" > "$WORK/alerts-bad-token"

# Runs panel.sh with the fake curl and isolated test paths; sets OUT and CODE.
run_panel() {
  OUT="$(
    UPTIME_ENV_FILE="${UPTIME_ENV_FILE:-$WORK/alerts.env}" \
    UPTIME_PID_FILE="$TEST_PID_FILE" \
    UPTIME_LOG_FILE="$TEST_LOG_FILE" \
    UPTIME_STATE_FILE="$TEST_STATE_FILE" \
    UPTIME_INTERVAL="${UPTIME_INTERVAL:-1}" \
    UPTIME_TIMEOUT=2 \
    PATH="$WORK/bin:$PATH" \
    bash "$PANEL_DIR/panel.sh" "$@" 2>&1
  )"
  CODE=$?
}

# Clears the fake curl logs before a test case.
reset_logs() { : > "$FAKE_TG_LOG"; : > "$FAKE_HEALTH_LOG"; }

# Records a failure message for a test case.
fail() { echo "FAIL: $1"; FAILED=1; }

# Asserts that a call fails with a message containing $2 and never invokes curl.
expect_refused() {
  local name="$1" expected="$2"; shift 2
  reset_logs
  run_panel "$@"
  [ "$CODE" -ne 0 ] || fail "$name: exit code was 0"
  case "$OUT" in *"$expected"*) ;; *) fail "$name: output '$OUT' lacks '$expected'" ;; esac
  [ ! -s "$FAKE_TG_LOG" ] || fail "$name: telegram curl ran"
  [ ! -s "$FAKE_HEALTH_LOG" ] || fail "$name: health curl ran"
}

# 1. Config validation
UPTIME_ENV_FILE="$WORK/missing" expect_refused "missing config" "Missing uptime config" uptime-once
UPTIME_ENV_FILE="$WORK/alerts-no-token" expect_refused "missing token" "TELEGRAM_BOT_TOKEN" uptime-once
UPTIME_ENV_FILE="$WORK/alerts-bad-chat" expect_refused "bad chat id" "TELEGRAM_CHAT_ID" uptime-once
UPTIME_ENV_FILE="$WORK/alerts-bad-token" expect_refused "bad token" "TELEGRAM_BOT_TOKEN" uptime-once
UPTIME_ENV_FILE="$WORK/missing" expect_refused "start missing config" "Missing uptime config" uptime-start

# 2. uptime-once when Healthy
reset_logs
FAKE_HEALTH_MODE=ok run_panel uptime-once
[ "$CODE" -eq 0 ] || fail "once ok: exit code $CODE ($OUT)"
case "$OUT" in *"OK"*"Healthy"*) ;; *) fail "once ok: terminal output '$OUT'" ;; esac
[ "$(cat "$TEST_STATE_FILE" 2>/dev/null)" = "up" ] || fail "once ok: state was '$(cat "$TEST_STATE_FILE" 2>/dev/null)'"
grep -q "Uptime check OK" "$FAKE_TG_LOG" || fail "once ok: telegram log missing OK: $(cat "$FAKE_TG_LOG")"
grep -q "987654321" "$FAKE_TG_LOG" || fail "once ok: telegram log missing chat id"
grep -q '^ARGS:.*TEST_TOKEN_ABC' "$FAKE_TG_LOG" && fail "once ok: bot token leaked in curl arguments"
grep -q '^STDIN:.*TEST_TOKEN_ABC' "$FAKE_TG_LOG" || fail "once ok: bot token missing from curl stdin config"

# 3. uptime-once when HTTP 502
reset_logs
FAKE_HEALTH_MODE=bad502 run_panel uptime-once
[ "$CODE" -eq 1 ] || fail "once bad502: exit code $CODE ($OUT)"
case "$OUT" in *"FAILED"*"502"*) ;; *) fail "once bad502: terminal output '$OUT'" ;; esac
[ "$(cat "$TEST_STATE_FILE" 2>/dev/null)" = "down" ] || fail "once bad502: state was '$(cat "$TEST_STATE_FILE" 2>/dev/null)'"
grep -q "Uptime check FAILED" "$FAKE_TG_LOG" || fail "once bad502: telegram log missing FAILED"

# 4. uptime-once when curl errors (DNS / timeout)
reset_logs
FAKE_HEALTH_MODE=error run_panel uptime-once
[ "$CODE" -eq 1 ] || fail "once error: exit code $CODE ($OUT)"
case "$OUT" in *"FAILED"*) ;; *) fail "once error: terminal output '$OUT'" ;; esac
[ "$(cat "$TEST_STATE_FILE" 2>/dev/null)" = "down" ] || fail "once error: state was '$(cat "$TEST_STATE_FILE" 2>/dev/null)'"
grep -q "Uptime check FAILED" "$FAKE_TG_LOG" || fail "once error: telegram log missing FAILED"

# 5. uptime-once reports telegram failure
reset_logs
FAKE_HEALTH_MODE=ok FAKE_TG_EXIT=22 run_panel uptime-once
[ "$CODE" -ne 0 ] || fail "once tg fail: exit code was 0"
case "$OUT" in *"Telegram"*) ;; *) fail "once tg fail: output '$OUT' lacks Telegram error" ;; esac

# 6. uptime-start launches daemon, notifies Telegram, runs check, and ignores duplicate start
reset_logs
echo "up" > "$TEST_STATE_FILE"
FAKE_HEALTH_MODE=ok run_panel uptime-start
[ "$CODE" -eq 0 ] || fail "start: exit code $CODE ($OUT)"
[ -f "$TEST_PID_FILE" ] || fail "start: PID file missing"
DAEMON_PID="$(cat "$TEST_PID_FILE" 2>/dev/null || true)"
kill -0 "$DAEMON_PID" 2>/dev/null || fail "start: daemon PID $DAEMON_PID is not alive"
grep -q "STARTED" "$FAKE_TG_LOG" || fail "start: telegram log missing STARTED: $(cat "$FAKE_TG_LOG")"

# Wait briefly for the daemon's first check to run and write to the log.
for _ in $(seq 1 20); do
  grep -q "Check" "$TEST_LOG_FILE" 2>/dev/null && break
  sleep 0.1
done
grep -q "Check OK" "$TEST_LOG_FILE" 2>/dev/null || fail "start: daemon did not log first check: $(cat "$TEST_LOG_FILE" 2>/dev/null)"

# Status reports running
run_panel status
case "$OUT" in *"Uptime   : running"*) ;; *) fail "status running: '$OUT'" ;; esac

# Duplicate start sends no second STARTED message
reset_logs
run_panel uptime-start
[ "$CODE" -eq 0 ] || fail "start dup: exit code $CODE ($OUT)"
case "$OUT" in *"already running"*) ;; *) fail "start dup: '$OUT'" ;; esac
[ ! -s "$FAKE_TG_LOG" ] || fail "start dup: sent duplicate telegram message"

# 7. uptime-stop stops daemon cleanly, notifies Telegram, and ignores duplicate stop
reset_logs
run_panel uptime-stop
[ "$CODE" -eq 0 ] || fail "stop: exit code $CODE ($OUT)"
[ ! -f "$TEST_PID_FILE" ] || fail "stop: PID file was not removed"
sleep 0.2
kill -0 "$DAEMON_PID" 2>/dev/null && fail "stop: daemon PID $DAEMON_PID is still running"
grep -q "STOPPED" "$FAKE_TG_LOG" || fail "stop: telegram log missing STOPPED: $(cat "$FAKE_TG_LOG")"

# Status reports stopped
run_panel status
case "$OUT" in *"Uptime   : stopped"*) ;; *) fail "status stopped: '$OUT'" ;; esac

# Duplicate stop sends no second STOPPED message
reset_logs
run_panel uptime-stop
[ "$CODE" -eq 0 ] || fail "stop dup: exit code $CODE ($OUT)"
case "$OUT" in *"not running"*) ;; *) fail "stop dup: '$OUT'" ;; esac
[ ! -s "$FAKE_TG_LOG" ] || fail "stop dup: sent duplicate telegram message"

# 8. Stale PID file is ignored cleanly
echo "999999" > "$TEST_PID_FILE"
reset_logs
run_panel uptime-stop
[ "$CODE" -eq 0 ] || fail "stale pid: exit code $CODE ($OUT)"
[ ! -f "$TEST_PID_FILE" ] || fail "stale pid: file not cleaned up"
[ ! -s "$FAKE_TG_LOG" ] || fail "stale pid: sent telegram message"

if [ "$FAILED" -eq 0 ]; then echo "test-uptime: OK"; else echo "test-uptime: FAILED"; exit 1; fi
