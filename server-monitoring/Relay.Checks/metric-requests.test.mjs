// Verifies that duplicate widgets share fetches and larger history is requested only when visible.
import assert from "node:assert/strict";
import test from "node:test";
import { metricRequests } from "../Relay/wwwroot/metric-reading.mjs";

test("requests one series per supported metric and range, ignoring absent modules and the CPU poller", () => {
    const widgets = [
        { metricId: "players", hours: 24 },
        { metricId: "players", hours: 24 },
        { metricId: "players", hours: 720 },
        { metricId: "db-query", hours: 24 },
        { metricId: "db-query", hours: 720 },
        { metricId: "cpu", hours: 1 },
        { metricId: "missing", hours: 1 }
    ];
    const definitions = [{ id: "players", historyHours: [1, 24, 720] }, { id: "db-query" }, { id: "cpu" }];
    assert.deepEqual(metricRequests(widgets, definitions), [
        "/api/metrics/players?hours=24",
        "/api/metrics/players?hours=720",
        "/api/metrics/db-query"
    ]);
});
