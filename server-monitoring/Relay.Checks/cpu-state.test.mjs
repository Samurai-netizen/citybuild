// Verifies the CPU block’s state and history without a browser or wall clock.
import assert from "node:assert/strict";
import { readFile } from "node:fs/promises";
import test from "node:test";
import { cpuState } from "../Relay/wwwroot/cpu-state.mjs";

const now = Date.parse("2026-12-29T10:00:00Z");
// Returns the fixture time at a signed offset.
const at = seconds => new Date(now + seconds * 1000).toISOString();
// Builds a sample at a fixture time.
const reading = (seconds, busyPercent) => ({ at: at(seconds), busyPercent });

test("fresh data retains the timestamp and breaks the chart at missing samples", () => {
    const view = cpuState({ sampleSeconds: 15, samples: [
        reading(-60, 10), reading(-45, 20), reading(-30, null), reading(-15, 30), reading(0, 45)
    ] }, now);
    assert.equal(view.status, "Live");
    assert.equal(view.latest.busyPercent, 45);
    assert.equal(view.latest.at, at(0));
    assert.deepEqual(view.segments.map(segment => segment.length), [2, 2]);
});

test("disconnection retains an observed value, while a missing interval is unavailable", () => {
    const series = { sampleSeconds: 15, samples: [reading(-15, 0)] };
    assert.equal(cpuState(series, now, true).status, "Stale");
    assert.equal(cpuState(series, now + 31_000).status, "Stale");
    assert.equal(cpuState({ ...series, samples: [...series.samples, reading(0, null)] }, now).status, "Unavailable");
    assert.equal(cpuState({ ...series, samples: [] }, now).status, "Waiting for sample");
});

test("implicit gaps split the chart and expired readings cannot extend the window", () => {
    const series = { sampleSeconds: 15, samples: [reading(-3601, 25), reading(-90, 30), reading(0, 35)] };
    assert.deepEqual(cpuState(series, now).segments.map(segment => segment.length), [1, 1]);
});

test("the browser cannot submit credentials before the connection handler is ready", async () => {
    const page = await readFile(new URL("../Relay/wwwroot/index.html", import.meta.url), "utf8");
    assert.match(page, /<input id="token"[^>]*\bdisabled\b[^>]*>/);
    assert.match(page, /<button disabled>Connect<\/button>/);
});
