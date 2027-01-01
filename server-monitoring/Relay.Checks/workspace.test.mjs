// Exercises browser persistence, migration, and loopback profile validation.
import test from "node:test";
import assert from "node:assert/strict";
import { openWorkspace, profileOrigin, filterMetrics } from "../Relay/wwwroot/workspace.mjs";

test("migrates the previous deck, reopens saved decks and keeps the last deck", () => {
    const data = new Map([["relay.deck", JSON.stringify({ version: 1, name: "Previous", widgets: [] })]]);
    const storage = { getItem: key => data.get(key) ?? null, setItem: (key, value) => data.set(key, value) };
    const workspace = openWorkspace(storage);
    assert.equal(workspace.activeDeck.name, "Previous");
    workspace.addDeck("Second", workspace.activeDeck.widgets);
    assert.equal(openWorkspace(storage).activeDeck.name, "Second");
    assert.throws(() => workspace.addDeck(" second ", []));
    workspace.removeDeck(workspace.activeId);
    assert.equal(workspace.activeDeck.name, "Previous");
    assert.throws(() => workspace.removeDeck(workspace.activeId));
});

test("leaves the active saved deck intact if a write fails", () => {
    const workspace = openWorkspace({ getItem: () => null, setItem() { throw new Error("Quota"); } });
    assert.throws(() => workspace.addDeck("Unsaved", []));
    assert.equal(workspace.activeDeck.name, "Operations");
});

test("accepts only bare loopback HTTP origins with explicit ports", () => {
    assert.equal(profileOrigin(" http://127.0.0.1:7095/ "), "http://127.0.0.1:7095");
    for (const address of ["https://example.com:7091", "http://127.1:7091", "http://localhost",
        "http://admin@localhost:7091", "http://localhost:7091/?secret=x", "http://localhost:7091/api"]) {
        assert.throws(() => profileOrigin(address));
    }
});

test("combines category or favorites with case-insensitive search", () => {
    const metrics = [{ id: "cpu", name: "CPU", category: "VPS" }, { id: "db", name: "DB CPU", category: "API & DB" }];
    assert.deepEqual(filterMetrics(metrics, "cpu", "VPS", []), [metrics[0]]);
    assert.deepEqual(filterMetrics(metrics, "cpu", "Favorites", ["db"]), [metrics[1]]);
    assert.deepEqual(filterMetrics(metrics, "missing", "All", []), []);
});
