# Server panel

A small menu for starting and stopping the local database and API while you test the Unity client (`docs/testing/LOCAL-E2E.md`).

- **Open the menu:** double-click `Server Panel.command` (or run `bash server-panel/panel.sh`).
- **One command instead:** `bash server-panel/panel.sh start|stop|restart|status|logs|stop-all|uptime-once|uptime-start|uptime-stop`.
- The API runs in the background, so you can close the Terminal window and it keeps running. Its log is `server-panel/.run/api.log`.
- Needs Docker Desktop running, `.env` (from `.env.example`) and the two API secrets (`LOCAL-E2E.md` → What you need).
- Another port: `PORT=9090 bash server-panel/panel.sh start` (the Unity client's settings must match).

## Goods for the test account
Adds or removes coins or goods on the city of the player the Unity client plays as (the `devDisplayName` of `client/CityBuilder/Assets/_Project/Resources/Config/ApiClientSettings.asset`, `dev1`), for example to have planks in a warehouse for a build or an empty store. Since CR-0008 coins are the city's purse and every good lives in a building's store, so a good needs the id of the building that gets it (CR-0008-T1 decision 35).
- **Menu:** option 6, "Goods". It shows the purse and every store (`building <id> <type>`, item, quantity), then asks for an item (the list comes from `server/content/mvp-content.json`), `a` add, `r` remove or `s` set, an amount and, for a good, the building id.
- **One command instead:** `bash server-panel/panel.sh goods show` · `goods add planks 50 3` (into building 3's store) · `goods remove logs 10 2` · `goods set coins 0` (the purse; no building).
- A remove larger than the stock leaves 0. The script does not check the building's limits or that its level stores the good: goods above a limit stay (a limit only stops production and deliveries), and a good the building doesn't hold stays until a trip takes it.
- Another player: `PLAYER=devtest bash server-panel/panel.sh goods show` (any valid dev name). Every run prints `Player: <name>` first.
- Needs the database running and that player's city to exist (log in once with the Unity client or `docs/testing/LOCAL-E2E.md`). Needs `python3` to read the item ids.
- How it writes: `goods.sql` runs `psql` inside the database container, in one transaction. It locks the city, changes the purse or the store, adds a `DEV_ADJUST` row to the ledger (its balance the city's new total of the item) and raises `state_version`, so the running API and the client pick the change up at the next request or poll. No API restart. It touches no other player and the API has no endpoint for it.
- Tests: `bash server-panel/test-goods.sh` (arguments, no database) and `GoodsPanelScriptTests` (the SQL on PostgreSQL, `docs/testing/README.md`).

## Player metrics report
Writes the player metrics page of the local database and opens it in the browser (CR-0009-T2; what the page shows and how to read it:
`docs/modules/MetricsReport.md`; adding a checkpoint: `docs/how-to/add-checkpoint.md`).

- **Menu:** entry 7, Metrics (it asks for the dev names to leave out). **One command instead:** `bash server-panel/panel.sh metrics`,
  with the tool's arguments after it, for example `metrics --exclude devtest,dev1 --from 2026-11-01` (all of them: `metrics --help`).
- Needs the database running and `.env`; the API need not run. The connection string is built from `.env` (`POSTGRES_PORT`,
  `POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD`) and handed to the tool in the environment, never as an argument.
- The page is `server-panel/.run/metrics/report.html`, written over at every run. It is git-ignored: it holds player data (player ids
  only, no dev names). The panel picks the path, so `--out` is refused. The tool only reads the database.
- "Left" counts from the later of the machine's clock and the newest "last seen": a city played on a Development server with a fast
  clock moves that point ahead, and every other player then counts as left. Leave such players out with `--exclude`.
- Tests: `bash server-panel/test-metrics.sh` (arguments and `.env`, fakes, no database); the tool's own tests are in
  `docs/testing/README.md`.

## Remote VPS uptime check and Telegram daemon
Checks the deployed API's `/health` endpoint from this machine (outside the game VPS, so full-VPS outages trigger an alert) and sends results via Telegram (`docs/operations/README.md` → Uptime check and Telegram alerts).

- **Menu:** options 8–10 in `Server Panel.command` (`panel.sh menu`). The header shows `Uptime   : running` or `stopped`.
  - Option 8 (`panel.sh uptime-once`): checks right now, prints the result in the terminal, updates `server-panel/.run/uptime.state`, and sends the same result to Telegram.
  - Option 9 (`panel.sh uptime-start`): sends `STARTED` to Telegram and runs `scripts/ops/uptime-check.sh` in the background immediately and then every 5 minutes (sending `DOWN` / `RECOVERED` alerts on transitions). PID and log live in `server-panel/.run/uptime.pid` and `server-panel/.run/uptime.log`.
  - Option 10 (`panel.sh uptime-stop`): stops the background daemon and sends `STOPPED` to Telegram.
- **Config:** lives outside the repository in `~/.config/citybuilder/alerts.env` (`chmod 600`) with `HEALTH_URL`, `TELEGRAM_BOT_TOKEN`, and `TELEGRAM_CHAT_ID`. Override with `UPTIME_ENV_FILE`, `UPTIME_INTERVAL` (default `300`), or `UPTIME_TIMEOUT` (default `10`). The bot token is passed to `curl` via stdin (`-K -`) so it does not appear in process arguments.
- **Scope:** `stop-all` and `Quit` do not stop the uptime daemon; use option 10 (`uptime-stop`). It only runs while this machine is awake.
- **Tests:** `bash server-panel/test-uptime.sh` (fakes `curl`, no network or real Telegram bot).
