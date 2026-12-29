# Relay

Last updated: CR-0037-T2

Relay is a standalone .NET 10 service and desktop web UI for reading CityBuilder host metrics. See [Relay setup](../../server-monitoring/README.md).

## CPU series

`GET /api/cpu` requires the configured bearer token. Responses contain `sampleSeconds` and ordered `samples` with UTC `at` timestamps and nullable `busyPercent` values. A null value means no reliable interval could be measured. Reads use `Cache-Control: no-store`.

The collector uses the first row of Linux `/proc/stat`. Busy time is the delta of non-idle counters divided by the total delta. Idle and I/O wait contribute to the total only. Guest time is already counted by the kernel in the user counters. Missing input and counter resets start a fresh measurement interval. History is an in-process queue capped at 240 observations.

## Metric catalog

Authenticated clients can read `GET /api/metrics` for the registry's versioned definitions and `GET /api/metrics/{id}` for timestamped samples. Each definition advertises its source, live or sample mode, unit, cadence, supported aggregations, default chart and grid sizes. A series carries one of `available`, `missing`, `unavailable` or `stale`, with null values marking gaps. Unknown IDs return 404. The CPU widget continues to use its original `/api/cpu` contract.

To add a metric, follow `DbQueryMetric`. Define a stable ID and version, implement a reader that returns ordered observations, and register it as a `MetricModule` in the composition root. The picker discovers it from the registry. The query-time module returns a fixture and requires no database connection.
