// Verifies that catalog readings distinguish sample data and unavailable live values.
import assert from "node:assert/strict";
import test from "node:test";
import { describeReading } from "../Relay/wwwroot/metric-reading.mjs";

test("database query time is explicitly labeled as sample data", () => {
    assert.equal(describeReading({ mode: "sample", unit: "ms" }, {
        state: "available", samples: [{ value: 26 }]
    }), "Sample · 26 ms");
});

test("stale live metrics retain the last reading and missing metrics omit a value", () => {
    const cpu = { mode: "live", unit: "%" };
    assert.equal(describeReading(cpu, { state: "stale", samples: [{ value: 0 }, { value: null }] }), "Stale · 0%");
    assert.equal(describeReading(cpu, { state: "missing", samples: [] }), "No readings");
    assert.equal(describeReading(cpu, { state: "unavailable", samples: [{ value: 48 }, { value: null }] }), "Unavailable · 48%");
});
