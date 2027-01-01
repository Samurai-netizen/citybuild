// Verifies deck geometry, independent widget settings and persistence boundaries.
import assert from "node:assert/strict";
import test from "node:test";
import {
    canPlace, findPlacement, snapRectangle, createDeckDraft, encodeDeck, decodeDeck
} from "../Relay/wwwroot/deck-layout.mjs";

const origin = { column: 0, row: 0, width: 2, height: 2 };
const sizes = [{ width: 1, height: 1 }, { width: 2, height: 1 }, { width: 2, height: 2 }];
const cpu = { ...origin, id: "cpu-1", metricId: "cpu", chart: "line", hours: 1, accent: "blue" };
const saved = { name: "Operations", widgets: [cpu] };

test("accepts all four edges and edge contact while rejecting overlap and fractional cells", () => {
    for (const [column, row] of [[0, 0], [6, 0], [0, 8], [6, 8]]) {
        assert.equal(canPlace([], { ...origin, column, row }), true);
    }

    for (const [column, row] of [[-1, 0], [7, 0], [0, -1], [0, 9], [0.5, 0]]) {
        assert.equal(canPlace([], { ...origin, column, row }), false);
    }

    assert.equal(canPlace([cpu], { ...origin, column: 1 }), false);
    assert.equal(canPlace([cpu], { ...origin, column: 2 }), true);
    assert.equal(canPlace([cpu], { ...cpu }), true);
});

test("tries each allowed size in order and searches rows from left to right", () => {
    assert.deepEqual(findPlacement([cpu], sizes), { ...origin, column: 2 });
    assert.deepEqual(findPlacement([], sizes, { column: 6, row: 9 }),
        { column: 6, row: 9, width: 2, height: 1 });
    assert.deepEqual(findPlacement([], sizes, { column: 7, row: 9 }),
        { column: 7, row: 9, width: 1, height: 1 });
    assert.equal(findPlacement([], [origin], { column: 7, row: 9 }), undefined);
    assert.equal(findPlacement([cpu], sizes, { column: 1, row: 1 }), undefined);
});

test("finds no placement after exactly eighty cells are occupied", () => {
    const widgets = [];
    for (let index = 0; index < 80; index++) {
        const cell = findPlacement(widgets, sizes.slice(0, 1));
        assert.deepEqual(cell, { column: index % 8, row: Math.floor(index / 8), width: 1, height: 1 });
        widgets.push(cell);
    }
    assert.equal(findPlacement(widgets, sizes), undefined);
});

test("snaps movement and corner resizing proportionally across display scales", () => {
    for (const scale of [0.75, 1, 2]) {
        const distance = { x: 148 * scale, y: 82 * scale };
        const steps = { x: 100 * scale, y: 50 * scale };
        assert.deepEqual(snapRectangle(origin, distance, steps, false), { ...origin, column: 1, row: 2 });
        assert.deepEqual(snapRectangle(origin, distance, steps, true), { ...origin, width: 3, height: 4 });
    }

    const steps = { x: 10, y: 10 };
    assert.deepEqual(snapRectangle(origin, { x: 1000, y: 1000 }, steps, false), { ...origin, column: 6, row: 8 });
    assert.deepEqual(snapRectangle(origin, { x: -1000, y: -1000 }, steps, false), origin);
    assert.deepEqual(snapRectangle(origin, { x: -1000, y: 1000 }, steps, true), { ...origin, width: 1, height: 10 });
});

test("undo and cancel restore draft snapshots and reject a collision without moving neighbors", () => {
    const copy = { ...cpu, id: "cpu-2", column: 2, chart: "bars", hours: 24, accent: "amber" };
    const draft = createDeckDraft(saved);
    assert.equal(draft.apply({ ...saved, widgets: [cpu, copy] }), true);
    assert.equal(draft.apply({ ...saved, widgets: [{ ...cpu, column: 1 }, copy] }), false);
    assert.deepEqual(draft.current.widgets, [cpu, copy]);
    assert.equal(draft.apply({ ...draft.current, name: "Night shift" }), true);
    draft.undo();
    assert.equal(draft.current.name, "Operations");
    draft.cancel();
    assert.deepEqual(draft.current, saved);
    assert.equal(draft.canUndo, false);
});

test("round-trips an unknown module and exports only a versioned layout", () => {
    const widget = { ...cpu, metricId: "missing-module", token: "secret" };
    const json = encodeDeck({ name: "Night shift", widgets: [widget], connection: "private" });
    assert.equal(JSON.parse(json).version, 1);
    assert.equal(json.includes("secret"), false);
    assert.equal(json.includes("private"), false);
    assert.deepEqual(decodeDeck(json), { name: "Night shift", widgets: [{ ...cpu, metricId: "missing-module" }] });
    assert.equal(decodeDeck(json.replace('"version": 1', '"version": 2')), undefined);
    assert.equal(decodeDeck(json.replace('"column": 0', '"column": 7')), undefined);
    assert.equal(decodeDeck("{"), undefined);
    assert.equal(decodeDeck(encodeDeck({ ...saved, widgets: [cpu, { ...cpu, id: "cpu-2" }] })), undefined);
});
