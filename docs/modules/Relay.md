# Relay

Last updated: CR-0037-T5

Relay is a standalone .NET 10 service and desktop web UI for reading CityBuilder host metrics. See [Relay setup](../../server-monitoring/README.md).

## CPU series

`GET /api/cpu` requires the configured bearer token. Responses contain `sampleSeconds` and ordered `samples` with UTC `at` timestamps and nullable `busyPercent` values. A null value means no reliable interval could be measured. Reads use `Cache-Control: no-store`.

The collector uses the first row of Linux `/proc/stat`. Busy time is the delta of non-idle counters divided by the total delta. Idle and I/O wait contribute to the total only. Guest time is already counted by the kernel in the user counters. Missing input and counter resets start a fresh measurement interval. History is an in-process queue capped at 240 observations.

## Metric catalog

Authenticated clients can read `GET /api/metrics` for the registry's versioned definitions and `GET /api/metrics/{id}` for timestamped samples. Each definition advertises its source, live or sample mode, unit, cadence, supported aggregations, default chart and grid sizes. A series carries one of `available`, `missing`, `unavailable` or `stale`, with null values marking gaps. Unknown IDs return 404. The CPU widget continues to use its original `/api/cpu` contract.

To add a metric, follow `DbQueryMetric`. Define a stable ID and version, implement a reader that returns ordered observations, and register it as a `MetricModule` in the composition root. The picker discovers it from the registry. The query-time module returns a fixture and requires no database connection.

## Deck editor

The Monitor opens the built-in Operations deck or the saved layout for this browser origin. `deck-layout.mjs` defines the 8×10 grid in zero-based integer cells, including clamping, collision rejection, row-major placement and draft undo. Browser storage uses `relay.deck` with schema version 1. Its export contains the deck name and each widget's ID, metric ID, rectangle, chart, history window in hours and accent. Unknown metric IDs remain valid and keep their rectangles. The browser validates the entire saved layout on load.

`deck-editor.mjs` binds pointer and keyboard controls to the draft. `widget-view.mjs` applies per-widget display settings to shared metric readings, and CPU views continue to read the original CPU endpoint through one poller.

## Game activity history

With `Relay:ActivityService` configured, the background sampler uses a read-only PostgreSQL connection. It counts distinct non-dev, non-deleted actors with a game command event in the previous five minutes. The shared database provides one count across API instances. Background city reads do not contribute. The three registered metrics are `players`, `peak` and `daily`.

Relay stores aggregate minute counts in versioned UTC day files and keeps at least 35 days. Restarts reload the saved counts. Failed or missed samples are gaps. The rolling peak uses the latest 1,440 minute slots, and the daily peak resets at midnight UTC. The existing private route accepts `hours=1`, `24` or `720`. Activity series report their display step in `stepSeconds`. The two longer ranges return maxima in five-minute and hourly buckets plus the latest exact reading.

## Menus and private server profiles

The browser stores shared layouts and appearance preferences in version 1 of `relay.workspace` and reads the old `relay.deck` format on first open. Favorites are scoped by profile. Server profiles accept only local HTTP SSH forwards. Bearer tokens stay in memory and each profile switch aborts requests and clears the previous readings, rules and inbox from the UI.

Monitor, Library, Inspect and History use the same registry and request cache. The library includes 22 explicitly labeled sample or live definitions. Activity ranges and CPU history retain their original source limits.

## Alerts

`GET /api/alerts` returns the installation's rules and recent events. The authenticated rule endpoints are `POST /api/alerts/rules`, `PUT /api/alerts/rules/{id}` and `DELETE /api/alerts/rules/{id}`. `POST /api/alerts/events/{id}/acknowledge` marks an event read.

The sampler evaluates registered live metrics every five seconds using their observation timestamps. Duplicate samples cannot extend a breach. Equality is a recovery for strict above and below rules, and missing observations interrupt an untriggered interval. The service persists each fired breach, so a restart or acknowledgement cannot trigger it again before recovery. A restart resets the in-progress duration of any untriggered interval. Rule count is capped at 100 and recent events at 250.
