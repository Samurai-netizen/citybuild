# Relay server monitoring

Relay samples the Linux host's aggregate CPU counters every 15 seconds. The Operations deck shows the busy percentage, last observation time and up to an hour of history. Gaps appear in the chart when a reading is unavailable. The other tiles display labeled sample values.

After connecting, open **Metric catalog** to browse the registered CPU and DB query metrics. DB query values are labeled **Sample** and come from a built-in fixture.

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

## Local verification

```sh
dotnet run --project server-monitoring/Relay.Checks
node --test server-monitoring/Relay.Checks/*.test.mjs
```

To inspect the layout on macOS or Windows, run the web project with the same token configuration. Live CPU sampling requires Linux, so the tile shows **Unavailable** on these hosts. The fixture checks verify the data and view states independently of the host.

The [Relay change request](../docs/changes/CR-0037-relay-monitoring.md) records the telemetry inventory and later scope.
