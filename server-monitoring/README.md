# Relay server monitoring

Relay samples the Linux host's aggregate CPU counters every 15 seconds. The Operations deck shows the busy percentage, last observation time and up to an hour of history. Gaps appear in the chart when a reading is unavailable. The other tiles display labeled sample values until their live sources are configured.

After connecting, open **Metric catalog** to browse the registered CPU and DB query metrics. DB query values are labeled **Sample** and come from a built-in fixture.

## Edit the Operations deck

Select **Edit deck** to open a draft. Drag a widget by its body, use its bottom-right handle to resize, or adjust **Width** and **Height**. With the widget name focused, use the arrow keys to move it. Arrow keys on the resize handle change its size. A red outline and status message mark a blocked move.

Choose a metric and **Add widget** to place it in the first available space, or select a **+** cell to anchor it there. Each copy can use its own display, time range and accent. CPU data covers up to one hour today. Longer time ranges show the retained samples with empty space where older samples are unavailable.

**Undo** reverses the last change. **Cancel** discards the draft. **Save deck** keeps the named layout in this browser at the current Relay address. **Export layout** downloads the saved layout as versioned JSON. A widget whose metric is unavailable keeps its rectangle.

## Menus and server profiles

Use **Decks** to open Operations or Game activity, or create, rename, duplicate and delete your own layouts. Existing saved layouts migrate when Relay first opens this workspace. The deck editor prompts before leaving an open draft. In **Library**, filter the 22 metrics or favorite the ones you use. Open a tile's inspector to compare it in **History**, copy it to the deck, or start a live alert rule.

**Server profiles** can use separate loopback ports for existing SSH tunnels. The default profile uses the current Relay address. For a second Relay service, configure `Relay__UiOrigin` on that service to the workspace's exact browser origin, such as `http://127.0.0.1:7091`. Then add its forwarded address, such as `http://127.0.0.1:7092`. Each connection requires its own access token in the browser. The Sample data profile uses fixtures and can be reset independently from Settings.

Use **Alerts** to configure strict above or below thresholds on a live metric. Relay evaluates rules even when the browser is closed. **Inbox** and Recent events share acknowledgement state. Use `Relay__AlertFile` to point each service at its own private, writable file on persistent storage. Without this setting Relay writes `relay-alerts.json` in its working directory.

## First run on the existing VPS

On the VPS, publish from the CityBuilder checkout with the .NET 10 SDK.

```sh
dotnet publish server-monitoring/Relay -c Release -o "$HOME/relay-app"
cd "$HOME/relay-app"
```

Run it as an unprivileged user. Generate a dedicated token once and save it in your password manager. From the publish directory, enter it without echo and start Relay. Use Bash for this block.

```bash
openssl rand -hex 32
read -r -s -p 'Relay access token: ' Relay__AccessToken
printf '\n'
export Relay__AccessToken
dotnet Relay.dll
unset Relay__AccessToken
```

Relay binds to `127.0.0.1:7091`. Its working directory supplies the web assets. If the port is occupied, set `Relay__Port` and forward the new port. Stop with Ctrl+C. CPU history is kept in memory and restarts empty. Game activity and alerts use their configured persistent paths.

## Open Relay from macOS or Windows

Use Terminal on macOS or PowerShell on Windows with OpenSSH Client available. Replace `<user>@<vps>` with your SSH destination before running the command. Keep the terminal open while using Relay.

```sh
ssh -N -o ExitOnForwardFailure=yes -L 127.0.0.1:7091:127.0.0.1:7091 <user>@<vps>
```

Open `http://127.0.0.1:7091`, enter the Relay token and select **Connect**. The first interval needs two observations, so allow up to 30 seconds for the first chart value after opening the deck. Verify that the percentage updates during VPS activity and that closing the SSH tunnel shows a stale value and timestamp. Reopening the tunnel allows automatic reconnect.

## Enable game activity and history

Set `Relay__ActivityService` to a libpq service available to the Relay user. Run Relay where it can invoke the PostgreSQL `psql` client and reach the game database. Use a dedicated login with column-level read grants and store its credential in that user's PostgreSQL passfile. For a database using the standard `public` schema, grant access to the existing login as follows.

```sql
GRANT USAGE ON SCHEMA public TO relay_reader;
GRANT SELECT (id, dev_name, deleted_at) ON public.players TO relay_reader;
GRANT SELECT (player_id, event_type, created_at) ON public.player_events TO relay_reader;
```

Set `Relay__ActivityDirectory` to a private, persistent directory writable only by Relay's service account. Keep one Relay writer per directory. The sampler uses one read-only query per minute with a two-second statement timeout. Run the query against the deployed database and check its runtime and plan before enabling continual sampling there. To turn collection off, remove `Relay__ActivityService` and restart Relay. Existing aggregate files remain available for a later restart with collection enabled.

The three Operations widgets switch from **Sample** to **Live** once they have an observation. Players online means distinct non-dev, non-deleted players who sent a game command in the previous five minutes. Background polling is excluded. Daily peak resets at UTC midnight, and 24h peak covers the trailing 1,440 one-minute slots. Failed or missed samples leave gaps. Relay retains at least 35 days and begins filling them after the collector starts. The 1h, 24h and 30d views use one-minute, five-minute and hourly resolution respectively.

## Update or roll back

On the VPS, publish each tested revision to a separate directory, such as `$HOME/relay-releases/<revision>`. Retain the previous directory and keep `Relay__ActivityDirectory` and `Relay__AlertFile` at stable absolute paths outside the release directories. Back up these files after stopping Relay and before switching versions.

1. Stop the Relay process. Keep the game API and PostgreSQL running.
2. Start the new version from its publish directory with the existing Relay configuration and loopback port. Check sign-in, a new CPU sample and the saved deck from the same browser address. Keeping the same scheme, host and port preserves browser-local layouts.
3. If the check fails, stop Relay and restart from the previous directory using the same port. Restore the backed-up aggregate and alert files if the version changed their format. If the previous version predates the workspace migration, it reads the old Operations deck. The newer workspace remains in browser storage for a later upgrade.

To disable only game activity, remove `Relay__ActivityService` and restart Relay. To disable Relay entirely, stop its process and close the SSH tunnel. The game database has no Relay migration to reverse. Export the active deck from Settings if you need a portable layout backup.

## Pilot checklist

- Compare Relay CPU observations with consecutive aggregate `/proc/stat` readings. Measure Relay process CPU and memory separately from the host CPU percentage shown in Monitor.
- Use synthetic command activity to check the five-minute count, then inspect the activity query plan with production-like row counts. Record query latency and the daily activity file size. Measure resource use on the target VPS and agree on budgets before enabling routine collection.
- Interrupt database access and verify that the next minute shows a gap. Restore access and check that sampling resumes, then stop Relay and confirm the game service still responds.
- Rotate the Relay token through the service configuration. The previous token should receive access denied, and the replacement should connect. With the new token active, interrupt the tunnel and confirm that Relay reconnects after it reopens.
- On both macOS and Windows, reopen a saved deck and repeat the update and rollback steps using the same browser origin.

## Worked example — add a metric

The DB query-time fixture shows the full registry path. Add a module modeled on `DbQueryMetric.cs` and give its `MetricDefinition` a stable ID, version, unit, source, sampling cadence and supported sizes. The reader returns ordered UTC `MetricSample` observations. Use a null value for an unavailable interval. Register the module as a `MetricModule` singleton in `Program.cs`, then use the private catalog and series checks in `Relay.Checks` to verify discovery and a gap. The Library finds registered modules automatically. Set fixture mode to `sample` so alerts apply only to live sources.

## Local verification

```sh
dotnet run --project server-monitoring/Relay.Checks
node --test server-monitoring/Relay.Checks/*.test.mjs
```

To inspect the layout on macOS or Windows, run the web project with the same token configuration. Live CPU sampling requires Linux, so the tile shows **Unavailable** on these hosts. The fixture checks verify the data and view states independently of the host.

The [Relay change request](../docs/changes/CR-0037-relay-monitoring.md) records the telemetry inventory and later scope.
