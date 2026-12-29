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

Relay binds to `127.0.0.1:7091`. Its working directory supplies the web assets. If the port is occupied, set `Relay__Port` and forward the new port. Stop with Ctrl+C. History is kept in memory and restarts empty.

From macOS Terminal or Windows OpenSSH, forward the port through your existing SSH account. Keep the SSH session open.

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

## Local verification

```sh
dotnet run --project server-monitoring/Relay.Checks
node --test server-monitoring/Relay.Checks/*.test.mjs
```

To inspect the layout on macOS or Windows, run the web project with the same token configuration. Live CPU sampling requires Linux, so the tile shows **Unavailable** on these hosts. The fixture checks verify the data and view states independently of the host.

The [Relay change request](../docs/changes/CR-0037-relay-monitoring.md) records the telemetry inventory and later scope.
