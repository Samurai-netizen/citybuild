#!/usr/bin/env bash
# Server panel: starts and stops the local dev database and API for testing the Unity client (docs/testing/LOCAL-E2E.md).
# Usage: panel.sh [start|stop|restart|status|logs|stop-all]   (no argument opens the menu)
#        panel.sh goods show | add|remove|set <item> <amount> [<building id>]   (the purse, or a building's store, of the player the Unity
#        client uses, or of $PLAYER; CR-0006; a good needs the building id, the currency goes to the purse, CR-0008 decision 35)
#        panel.sh metrics [arguments]   (the player metrics report of the local database, opened in the browser; CR-0009-T2;
#        the arguments are the tool's, see panel.sh metrics --help)
#        panel.sh uptime-once | uptime-start | uptime-stop   (remote VPS health check and 5-minute Telegram alert daemon;
#        config lives outside the repo in ~/.config/citybuilder/alerts.env)
set -u

PANEL_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ROOT="$(cd "$PANEL_DIR/.." && pwd)"
RUN_DIR="$PANEL_DIR/.run"
PID_FILE="$RUN_DIR/api.pid"
LOG_FILE="$RUN_DIR/api.log"
PORT="${PORT:-8080}"
HEALTH_URL="http://localhost:$PORT/health"
CONTENT_FILE="$ROOT/server/content/mvp-content.json"
GOODS_SQL="$PANEL_DIR/goods.sql"
CLIENT_SETTINGS="$ROOT/client/CityBuilder/Assets/_Project/Resources/Config/ApiClientSettings.asset"
ENV_FILE="${ENV_FILE:-$ROOT/.env}"
METRICS_PAGE="$RUN_DIR/metrics/report.html"
UPTIME_ENV_FILE="${UPTIME_ENV_FILE:-$HOME/.config/citybuilder/alerts.env}"
UPTIME_PID_FILE="${UPTIME_PID_FILE:-$RUN_DIR/uptime.pid}"
UPTIME_LOG_FILE="${UPTIME_LOG_FILE:-$RUN_DIR/uptime.log}"
UPTIME_STATE_FILE="${UPTIME_STATE_FILE:-$RUN_DIR/uptime.state}"
UPTIME_SCRIPT="${UPTIME_SCRIPT:-$ROOT/scripts/ops/uptime-check.sh}"
UPTIME_INTERVAL="${UPTIME_INTERVAL:-300}"
UPTIME_TIMEOUT="${UPTIME_TIMEOUT:-10}"

mkdir -p "$RUN_DIR"
cd "$ROOT" || exit 1

# Finds the Docker and dotnet binaries even when the shell was started without the user's profile (double-click launch).
export PATH="$PATH:/usr/local/bin:/opt/homebrew/bin:/usr/local/share/dotnet:$HOME/.dotnet:/Applications/Docker.app/Contents/Resources/bin"

# Prints its arguments as one line of output.
say() { printf '%s\n' "$*"; }

# Prints the process ids that listen on the API port.
port_pids() { lsof -ti "tcp:$PORT" -sTCP:LISTEN 2>/dev/null; }

# True when the API answers its health check.
api_healthy() { [ "$(curl -fsS -m 2 "$HEALTH_URL" 2>/dev/null)" = "Healthy" ]; }

# True when the Postgres container of docker-compose.yml is running.
db_running() { [ -n "$(docker compose ps --status running -q postgres 2>/dev/null)" ]; }

# Shows what is running right now.
status() {
  if db_running; then say "Database : running"; else say "Database : stopped"; fi
  if api_healthy; then say "API      : running and Healthy ($HEALTH_URL)"
  elif [ -n "$(port_pids)" ]; then say "API      : port $PORT is in use, but the health check fails (starting, or another program)"
  else say "API      : stopped"; fi
  local upid
  if upid="$(uptime_pid)"; then say "Uptime   : running (pid $upid, every $(uptime_interval_label))"
  else say "Uptime   : stopped"; fi
}

# Starts the database, then the API in the background, and waits until the API is Healthy.
start() {
  if api_healthy; then say "The API is already running."; return 0; fi
  if [ -n "$(port_pids)" ]; then say "Port $PORT is used by another program (pid $(port_pids | tr '\n' ' ')). Stop it first."; return 1; fi
  if ! docker info >/dev/null 2>&1; then say "Docker is not running. Start Docker Desktop and try again."; return 1; fi
  if [ ! -f .env ]; then say "No .env file. Run: cp .env.example .env   (then choose your own password)"; return 1; fi

  say "Starting the database..."
  docker compose up -d postgres >/dev/null || { say "The database did not start."; return 1; }

  say "Starting the API (log: $LOG_FILE)..."
  : > "$LOG_FILE"
  nohup dotnet run --project server/src/CityBuilder.Api >>"$LOG_FILE" 2>&1 &
  echo $! > "$PID_FILE"

  local i
  for i in $(seq 1 90); do
    if api_healthy; then say "Ready: the API is Healthy at $HEALTH_URL"; return 0; fi
    if ! kill -0 "$(cat "$PID_FILE")" 2>/dev/null; then
      say "The API stopped while starting. Last log lines:"; tail -n 15 "$LOG_FILE"; return 1
    fi
    sleep 1
  done
  say "The API did not become Healthy within 90 s. Check the log (option: logs)."
  return 1
}

# Stops the API: the dotnet run process, its children, and whatever still listens on the port.
stop() {
  local pids=""
  if [ -f "$PID_FILE" ]; then
    local parent; parent="$(cat "$PID_FILE")"
    pids="$parent $(pgrep -P "$parent" 2>/dev/null | tr '\n' ' ')"
  fi
  pids="$pids $(port_pids | tr '\n' ' ')"
  pids="$(echo "$pids" | tr ' ' '\n' | sort -u | grep -E '^[0-9]+$' | tr '\n' ' ')"
  rm -f "$PID_FILE"

  if [ -z "$pids" ]; then say "The API is not running."; return 0; fi
  say "Stopping the API (pid $pids)..."
  # shellcheck disable=SC2086
  kill $pids 2>/dev/null
  local i
  for i in $(seq 1 10); do
    [ -z "$(port_pids)" ] && { say "The API is stopped."; return 0; }
    sleep 1
  done
  # shellcheck disable=SC2086
  kill -9 $pids 2>/dev/null
  sleep 1
  if [ -z "$(port_pids)" ]; then say "The API is stopped (forced)."; else say "Could not stop the process on port $PORT."; return 1; fi
}

# Stops the API and the database container (the data stays in its volume).
stop_all() {
  stop
  say "Stopping the database..."
  docker compose stop postgres >/dev/null 2>&1 && say "The database is stopped." || say "The database was not running."
}

# Shows the end of the API log.
logs() {
  if [ -f "$LOG_FILE" ]; then tail -n 40 "$LOG_FILE"; else say "No log yet."; fi
}

# Prints the dev name of the player the goods commands work on: $PLAYER if set, else the name the Unity client logs in as
# (devDisplayName in ApiClientSettings.asset), so the stock changes in the city you are looking at. Fails with a message for an invalid name.
goods_player() {
  local name="${PLAYER:-}"
  [ -z "$name" ] && name="$(sed -n 's/^ *devDisplayName: *//p' "$CLIENT_SETTINGS" 2>/dev/null | head -n 1 | tr -d '\r"')"
  if [ -z "$name" ]; then say "No player: set PLAYER=<dev name>, or the client's $CLIENT_SETTINGS has no devDisplayName."; return 1; fi
  if ! [[ "$name" =~ ^[A-Za-z0-9_.-]{1,32}$ ]]; then say "'$name' is not a valid dev name (1 to 32 letters, digits, _ - .)."; return 1; fi
  printf '%s\n' "$name"
}

# Prints the item ids of the content file, one per line (the only list of items; no id is written in this script).
item_ids() {
  python3 -c 'import json,sys; print("\n".join(i["id"] for i in json.load(open(sys.argv[1]))["items"]))' "$CONTENT_FILE" 2>/dev/null
}

# Prints the content's currency item id (the one item with "currency": true), whose coins live in the purse.
currency_id() {
  python3 -c 'import json,sys; print(next(i["id"] for i in json.load(open(sys.argv[1]))["items"] if i.get("currency")))' "$CONTENT_FILE" 2>/dev/null
}

# Runs goods.sql for the player $GOODS_PLAYER in the database container. $1 mode, $2 item id ("" for show), $3 amount ("" for show),
# $4 building id ("" for the currency and show), $5 the currency id.
# The values travel as arguments of the container's shell, never inside a command line that is built from them.
goods_sql() {
  docker compose exec -T postgres sh -c \
    'psql -X -q -U "$POSTGRES_USER" -d "$POSTGRES_DB" -v ON_ERROR_STOP=1 -v "player=$1" -v "mode=$2" -v "item=$3" -v "amount=$4" -v "building=$5" -v "currency=$6" -f -' \
    sh "$GOODS_PLAYER" "$1" "${2:-x}" "${3:-0}" "${4:-0}" "$5" < "$GOODS_SQL"
}

# The goods commands: `goods show` or `goods add|remove|set <item> <amount> [<building id>]`. The currency goes to the purse; any other
# item needs the id of the building whose store gets it. Checks the arguments first, then changes the purse or the store.
goods() {
  local mode="${1:-}" item="${2:-}" amount="${3:-}" building="${4:-}"
  local usage="Usage: panel.sh goods show | add|remove|set <item> <amount> [<building id>]"
  GOODS_PLAYER="$(goods_player)" || { say "$GOODS_PLAYER"; return 1; }
  local currency; currency="$(currency_id)" || currency=""
  if [ -z "$currency" ]; then say "Could not read the currency from $CONTENT_FILE (python3 is needed)."; return 1; fi
  case "$mode" in
    show) [ $# -eq 1 ] || { say "Usage: panel.sh goods show"; return 2; } ;;
    add|remove|set) [ $# -eq 3 ] || [ $# -eq 4 ] || { say "$usage"; return 2; } ;;
    *) say "$usage"; return 2 ;;
  esac
  if [ "$mode" != "show" ]; then
    local ids; ids="$(item_ids)" || ids=""
    if [ -z "$ids" ]; then say "Could not read the item ids from $CONTENT_FILE (python3 is needed)."; return 1; fi
    if ! printf '%s\n' "$ids" | grep -qxF -- "$item"; then
      say "Unknown item '$item'. Items: $(printf '%s' "$ids" | tr '\n' ' ')"; return 2
    fi
    if ! [[ "$amount" =~ ^[0-9]{1,12}$ ]]; then say "The amount must be a whole number from 0 to 999999999999."; return 2; fi
    if [ "$item" = "$currency" ]; then
      [ -z "$building" ] || { say "$currency goes to the purse: give no building id."; return 2; }
    elif ! [[ "$building" =~ ^[1-9][0-9]{0,8}$ ]]; then
      say "A good lives in a building's store: give the building id (panel.sh goods show lists them)."; return 2
    fi
  fi
  if ! db_running; then say "The database is not running. Start it first (option 1 of the menu, or: panel.sh start)."; return 1; fi
  say "Player: $GOODS_PLAYER"
  local out; out="$(goods_sql "$mode" "$item" "$amount" "$building" "$currency" 2>&1)"; local code=$?
  say "$out"
  [ $code -eq 0 ] && ! printf '%s\n' "$out" | grep -q '^REFUSED' && return 0
  return 1
}

# The goods part of the menu: shows the purse and the stores, then asks for an item, add / remove / set, an amount and, for a good, the
# building whose store gets it.
goods_menu() {
  local ids i=0 item choice mode amount building
  ids="$(item_ids)" || ids=""
  [ -z "$ids" ] && { say "Could not read the item ids from $CONTENT_FILE (python3 is needed)."; return 1; }
  goods show || return 1
  say ""
  while read -r item; do i=$((i + 1)); say " $i) $item"; done <<< "$ids"
  read -r -p "Item number (Enter to go back): " choice
  [ -z "$choice" ] && return 0
  [[ "$choice" =~ ^[0-9]+$ ]] || { say "Unknown choice."; return 1; }
  item="$(printf '%s\n' "$ids" | sed -n "${choice}p" 2>/dev/null)"
  [ -z "$item" ] && { say "Unknown choice."; return 1; }
  read -r -p "a = add, r = remove, s = set: " mode
  case "$mode" in a) mode=add ;; r) mode=remove ;; s) mode=set ;; *) say "Unknown choice."; return 1 ;; esac
  read -r -p "Amount: " amount
  if [ "$item" = "$(currency_id)" ]; then
    goods "$mode" "$item" "$amount"
  else
    read -r -p "Building id (its store gets the goods): " building
    goods "$mode" "$item" "$amount" "$building"
  fi
}

# Prints the value of a KEY=value line of the .env file (the last one wins), without running the file as a script.
env_value() { sed -n "s/^$1=//p" "$ENV_FILE" | tail -n 1 | tr -d '\r'; }

# Prints the connection string of the dev database from the .env file, as docs/getting-started.md → Database builds it. Each value is
# quoted, a ' doubled, so a ; in the password stays in the password. Fails, naming the key, when a required value is missing.
metrics_connection() {
  local key value q="'" result="Host=localhost"
  value="$(env_value POSTGRES_PORT)"; result="$result;Port='${value:-5432}'"
  for key in POSTGRES_DB:Database POSTGRES_USER:Username POSTGRES_PASSWORD:Password; do
    value="$(env_value "${key%%:*}")"
    [ -n "$value" ] || { say "$ENV_FILE has no ${key%%:*}."; return 1; }
    result="$result;${key#*:}=$q${value//$q/$q$q}$q"
  done
  say "$result"
}

# Opens a file in the browser: open (macOS), else xdg-open (Linux), else prints where it is.
open_page() {
  if command -v open >/dev/null 2>&1; then open "$1"
  elif command -v xdg-open >/dev/null 2>&1; then xdg-open "$1" >/dev/null 2>&1
  else say "Open it in a browser: $1"; fi
}

# The metrics report (CR-0009-T2): runs tools/MetricsReport on the local database with the user's arguments, writes the page to
# $METRICS_PAGE (git-ignored: it holds player data) and opens it. The connection string goes in the environment, never in the arguments
# (the process list shows those). `--help` needs no database.
metrics() {
  local arg
  for arg in "$@"; do
    case "$arg" in
      --help) dotnet run --project tools/MetricsReport -- --help; return $? ;;
      --out) say "The panel writes the page to $METRICS_PAGE; leave out --out (or run the tool itself: tools/README.md)."; return 2 ;;
    esac
  done
  if [ ! -f "$ENV_FILE" ]; then say "No .env file. Run: cp .env.example .env   (then choose your own password)"; return 1; fi
  local connection; connection="$(metrics_connection)" || { say "$connection"; return 1; }
  if ! db_running; then say "The database is not running. Start it first (option 1 of the menu, or: panel.sh start)."; return 1; fi
  ConnectionStrings__CityBuilder="$connection" dotnet run --project tools/MetricsReport -- --out "$METRICS_PAGE" "$@" || return $?
  say "Report: $METRICS_PAGE"
  open_page "$METRICS_PAGE"
}

# The metrics part of the menu: asks for the dev names to leave out, then writes and opens the report.
metrics_menu() {
  local exclude
  read -r -p "Dev names to leave out, comma-separated (for example devtest; Enter for none): " exclude
  if [ -n "$exclude" ]; then metrics --exclude "$exclude"; else metrics; fi
}

# Prints the value of a KEY=value line from a key-value file (the last one wins), stripping optional surrounding quotes, without running it.
uptime_env_value() {
  local key="$1" file="$2" val
  val="$(sed -n "s/^${key}=//p" "$file" | tail -n 1 | tr -d '\r')"
  case "$val" in
    \"*\") val="${val#\"}"; val="${val%\"}" ;;
    \'*\') val="${val#\'}"; val="${val%\'}" ;;
  esac
  printf '%s' "$val"
}

# Loads and validates HEALTH_URL, TELEGRAM_BOT_TOKEN, TELEGRAM_CHAT_ID, and interval settings for the uptime checks.
uptime_load_config() {
  if [ ! -f "$UPTIME_ENV_FILE" ]; then
    say "Missing uptime config: $UPTIME_ENV_FILE (expected HEALTH_URL, TELEGRAM_BOT_TOKEN, TELEGRAM_CHAT_ID)."
    return 1
  fi
  UPTIME_URL="$(uptime_env_value HEALTH_URL "$UPTIME_ENV_FILE")"
  UPTIME_TOKEN="$(uptime_env_value TELEGRAM_BOT_TOKEN "$UPTIME_ENV_FILE")"
  UPTIME_CHAT_ID="$(uptime_env_value TELEGRAM_CHAT_ID "$UPTIME_ENV_FILE")"
  if [ -z "$UPTIME_URL" ]; then say "$UPTIME_ENV_FILE has no HEALTH_URL."; return 1; fi
  if ! [[ "$UPTIME_TOKEN" =~ ^[0-9]+:[A-Za-z0-9_-]+$ ]]; then say "$UPTIME_ENV_FILE has a missing or invalid TELEGRAM_BOT_TOKEN."; return 1; fi
  if ! [[ "$UPTIME_CHAT_ID" =~ ^-?[0-9]+$ ]]; then say "$UPTIME_ENV_FILE has a missing or invalid TELEGRAM_CHAT_ID."; return 1; fi
  if ! [[ "$UPTIME_INTERVAL" =~ ^[1-9][0-9]*$ ]]; then say "UPTIME_INTERVAL must be a positive integer (got '$UPTIME_INTERVAL')."; return 1; fi
}

# Formats $UPTIME_INTERVAL for display (for example 300 -> "5 min", 90 -> "90 s").
uptime_interval_label() {
  if [[ "$UPTIME_INTERVAL" =~ ^[1-9][0-9]*$ ]] && [ "$((UPTIME_INTERVAL % 60))" -eq 0 ]; then
    printf '%s min' "$((UPTIME_INTERVAL / 60))"
  else
    printf '%s s' "$UPTIME_INTERVAL"
  fi
}

# Sends a plain-text Telegram message via the Bot API, reading the URL from stdin so the token never appears in process arguments.
telegram_send() {
  local token="$1" chat_id="$2" message="$3"
  printf 'url = "https://api.telegram.org/bot%s/sendMessage"\n' "$token" | \
    curl -fsS --max-time "$UPTIME_TIMEOUT" -K - -X POST \
      --data-urlencode "chat_id=$chat_id" \
      --data-urlencode "text=$message" >/dev/null
}

# Prints the PID of the running uptime daemon, or returns 1 when stopped (cleaning up any stale PID file).
uptime_pid() {
  [ -f "$UPTIME_PID_FILE" ] || return 1
  local pid cmd
  pid="$(cat "$UPTIME_PID_FILE" 2>/dev/null)"
  if [[ "$pid" =~ ^[0-9]+$ ]] && kill -0 "$pid" 2>/dev/null; then
    cmd="$(ps -p "$pid" -o command= 2>/dev/null || true)"
    case "$cmd" in
      *_uptime-loop*) printf '%s\n' "$pid"; return 0 ;;
    esac
  fi
  rm -f "$UPTIME_PID_FILE"
  return 1
}

# Checks the remote health URL once, updates the state file, prints the result in the terminal, and sends the same result to Telegram.
uptime_once() {
  uptime_load_config || return 1
  local raw code=0 http_code="" body="" now_utc state message ok=0
  now_utc="$(date -u +%Y-%m-%dT%H:%M:%SZ)"
  raw="$(curl -sS --max-time "$UPTIME_TIMEOUT" -w '\n%{http_code}' "$UPTIME_URL" 2>&1)" || code=$?
  if [ "$code" -eq 0 ]; then
    http_code="$(printf '%s\n' "$raw" | tail -n 1)"
    body="$(printf '%s\n' "$raw" | sed '$d' | tr -d '\r')"
  else
    body="$(printf '%s' "$raw" | tr '\r\n' ' ' | sed 's/  */ /g')"
  fi
  if [ "$code" -eq 0 ] && [ "$http_code" = "200" ] && [ "$body" = "Healthy" ]; then
    state="up"
    message="[CityBuilder] Uptime check OK: $UPTIME_URL returned HTTP 200 Healthy at $now_utc"
  else
    state="down"
    ok=1
    message="[CityBuilder] Uptime check FAILED: $UPTIME_URL at $now_utc (HTTP ${http_code:-error}, body: ${body:-<empty/error>})"
  fi
  mkdir -p "$(dirname "$UPTIME_STATE_FILE")"
  printf '%s' "$state" > "$UPTIME_STATE_FILE"
  say "$message"
  if ! telegram_send "$UPTIME_TOKEN" "$UPTIME_CHAT_ID" "$message"; then
    say "Failed to send result to Telegram."
    return 1
  fi
  return "$ok"
}

# Background loop that runs scripts/ops/uptime-check.sh immediately and then every $UPTIME_INTERVAL seconds until stopped.
uptime_loop() {
  uptime_load_config || return 1
  if [ ! -f "$UPTIME_SCRIPT" ]; then
    say "[$(date -u +%Y-%m-%dT%H:%M:%SZ)] Missing uptime check script: $UPTIME_SCRIPT"
    return 1
  fi
  local sleep_pid=""
  trap 'if [ -n "$sleep_pid" ]; then kill "$sleep_pid" 2>/dev/null || true; fi; exit 0' TERM INT
  say "[$(date -u +%Y-%m-%dT%H:%M:%SZ)] Uptime daemon started (url: $UPTIME_URL, interval: ${UPTIME_INTERVAL}s)."
  while true; do
    if HEALTH_URL="$UPTIME_URL" \
      TELEGRAM_BOT_TOKEN="$UPTIME_TOKEN" \
      TELEGRAM_CHAT_ID="$UPTIME_CHAT_ID" \
      STATE_FILE="$UPTIME_STATE_FILE" \
      TIMEOUT_SECONDS="$UPTIME_TIMEOUT" \
      bash "$UPTIME_SCRIPT"; then
      say "[$(date -u +%Y-%m-%dT%H:%M:%SZ)] Check OK ($UPTIME_URL)."
    else
      say "[$(date -u +%Y-%m-%dT%H:%M:%SZ)] Check FAILED ($UPTIME_URL)."
    fi
    sleep "$UPTIME_INTERVAL" &
    sleep_pid=$!
    wait "$sleep_pid" || true
    sleep_pid=""
  done
}

# Starts the background uptime daemon (every $UPTIME_INTERVAL seconds) and notifies Telegram.
uptime_start() {
  local pid now_utc label message
  if pid="$(uptime_pid)"; then
    say "Uptime daemon is already running (pid $pid)."
    return 0
  fi
  uptime_load_config || return 1
  if [ ! -f "$UPTIME_SCRIPT" ]; then
    say "Missing uptime check script: $UPTIME_SCRIPT"
    return 1
  fi
  mkdir -p "$(dirname "$UPTIME_PID_FILE")" "$(dirname "$UPTIME_LOG_FILE")"
  now_utc="$(date -u +%Y-%m-%dT%H:%M:%SZ)"
  label="$(uptime_interval_label)"
  message="[CityBuilder] Uptime daemon STARTED: checking $UPTIME_URL every $label (at $now_utc)"
  if ! telegram_send "$UPTIME_TOKEN" "$UPTIME_CHAT_ID" "$message"; then
    say "Failed to send STARTED notification to Telegram; daemon not started."
    return 1
  fi
  nohup bash "$PANEL_DIR/panel.sh" _uptime-loop >>"$UPTIME_LOG_FILE" 2>&1 </dev/null &
  pid=$!
  echo "$pid" > "$UPTIME_PID_FILE"
  sleep 0.2
  if ! kill -0 "$pid" 2>/dev/null; then
    rm -f "$UPTIME_PID_FILE"
    say "Uptime daemon stopped while starting. Check $UPTIME_LOG_FILE."
    return 1
  fi
  say "Uptime daemon started (pid $pid, every $label). Log: $UPTIME_LOG_FILE"
}

# Stops the background uptime daemon, removes its PID file, and notifies Telegram.
uptime_stop() {
  local pid i now_utc message
  if ! pid="$(uptime_pid)"; then
    say "Uptime daemon is not running."
    return 0
  fi
  kill "$pid" 2>/dev/null || true
  for i in $(seq 1 25); do
    kill -0 "$pid" 2>/dev/null || break
    sleep 0.2
  done
  if kill -0 "$pid" 2>/dev/null; then
    kill -9 "$pid" 2>/dev/null || true
    sleep 0.2
  fi
  rm -f "$UPTIME_PID_FILE"
  say "Uptime daemon stopped (pid $pid)."
  if ! uptime_load_config; then
    say "Daemon stopped, but could not notify Telegram (missing or invalid $UPTIME_ENV_FILE)."
    return 1
  fi
  now_utc="$(date -u +%Y-%m-%dT%H:%M:%SZ)"
  message="[CityBuilder] Uptime daemon STOPPED: stopped checking $UPTIME_URL (at $now_utc)"
  if ! telegram_send "$UPTIME_TOKEN" "$UPTIME_CHAT_ID" "$message"; then
    say "Daemon stopped, but failed to send STOPPED notification to Telegram."
    return 1
  fi
}

# The interactive menu.
menu() {
  while true; do
    clear
    say "=== CityBuilder server panel ==="
    status
    say ""
    say " 1) Start    (database + API)"
    say " 2) Stop     (API)"
    say " 3) Restart  (API)"
    say " 4) Log      (last 40 lines)"
    say " 5) Stop all (API + database)"
    say " 6) Goods     (add or remove items of the player "$(goods_player 2>/dev/null || echo '?')")"
    say " 7) Metrics   (the player metrics report, opened in the browser)"
    say " 8) Uptime check now    (once; shows result here and in Telegram)"
    say " 9) Start uptime daemon (checks every $(uptime_interval_label); sends alerts to Telegram)"
    say "10) Stop uptime daemon  (stops checking; notifies Telegram)"
    say " 0) Quit     (the server and uptime daemon keep running)"
    say ""
    read -r -p "Choose: " choice
    say ""
    case "$choice" in
      1) start ;;
      2) stop ;;
      3) stop; start ;;
      4) logs ;;
      5) stop_all ;;
      6) goods_menu ;;
      7) metrics_menu ;;
      8) uptime_once ;;
      9) uptime_start ;;
      10) uptime_stop ;;
      0|q|Q) exit 0 ;;
      *) say "Unknown choice." ;;
    esac
    say ""
    read -r -p "Press Enter to continue..." _
  done
}

case "${1:-menu}" in
  start) start ;;
  stop) stop ;;
  restart) stop; start ;;
  status) status ;;
  logs) logs ;;
  stop-all) stop_all ;;
  goods) shift; goods "$@" ;;
  metrics) shift; metrics "$@" ;;
  uptime-once) uptime_once ;;
  uptime-start) uptime_start ;;
  uptime-stop) uptime_stop ;;
  _uptime-loop) uptime_loop ;;
  menu) menu ;;
  *) say "Usage: panel.sh [start|stop|restart|status|logs|stop-all|goods ...|metrics ...|uptime-once|uptime-start|uptime-stop]"; exit 2 ;;
esac
