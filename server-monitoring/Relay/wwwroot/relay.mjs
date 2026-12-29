// Keeps the private Relay session and shares each metric reading across the deck.
import { bindCatalog } from "./metric-catalog.mjs";
import { metricPath, metricRequests } from "./metric-reading.mjs";
import { bindDeck } from "./deck-editor.mjs";
import { starterMetrics } from "./starter-deck.mjs";

const form = document.querySelector("#connect");
const input = document.querySelector("#token");
const connect = form.querySelector("button");
const connection = document.querySelector("#connection");
const readings = new Map();
let definitions;
let token = "";
let series = { sampleSeconds: 15, samples: [] };
let disconnected = true;
const setCatalogConnected = bindCatalog(document.querySelector("#metric-catalog"), requestData);
const deck = bindDeck(document.querySelector("main"), starterMetrics, (metric, hours) => {
    if (metric?.id === "cpu") {
        return { series, disconnected, authenticated: Boolean(token) };
    }

    return metric ? readings.get(metricPath(metric, hours)) : undefined;
});

form.addEventListener("submit", event => {
    event.preventDefault();
    token = input.value;
    input.value = "";
    connect.disabled = true;
    connection.textContent = "Connecting";
    void poll();
});

input.disabled = false;
connect.disabled = false;

/// Sends a request through the signed-in Relay session.
function request(path) {
    return fetch(path, {
        headers: { Authorization: `Bearer ${token}` },
        signal: AbortSignal.timeout(5000)
    });
}

/// Reads private JSON or rejects when the endpoint cannot provide it.
async function requestData(path) {
    const response = await request(path);
    if (!response.ok) {
        throw new Error("Metric unavailable.");
    }

    return response.json();
}

/// Loads CPU independently of optional modules and schedules the next read.
async function poll() {
    try {
        const response = await request("/api/cpu");
        if (response.status === 401) {
            token = "";
            definitions = undefined;
            readings.clear();
            setCatalogConnected(false);
            deck.setMetrics(starterMetrics);
            series = { sampleSeconds: 15, samples: [] };
            form.hidden = false;
            connect.disabled = false;
            connection.textContent = "Access denied";
            input.focus();
            deck.refresh();
            return;
        }

        if (!response.ok) {
            throw new Error("Relay is unavailable.");
        }

        series = await response.json();
        disconnected = false;
        form.hidden = true;
        connection.textContent = "Connected";
        setCatalogConnected(true);
        deck.refresh();
        await refreshModules();
    } catch {
        disconnected = true;
        definitions = undefined;
        for (const [id, data] of readings) {
            readings.set(id, { ...data, state: "stale" });
        }
        connection.textContent = "Connection lost · retrying";
        setCatalogConnected(false);
    }

    deck.refresh();
    setTimeout(poll, series.sampleSeconds * 1000);
}

/// Discovers registered modules and refreshes each displayed non-CPU metric once.
async function refreshModules() {
    if (!definitions) {
        try {
            definitions = await requestData("/api/metrics");
            const merged = new Map(starterMetrics.map(metric => [metric.id, metric]));
            for (const metric of definitions) {
                merged.set(metric.id, { ...merged.get(metric.id), ...metric });
            }
            deck.setMetrics([...merged.values()]);
        } catch {
            return;
        }
    }

    const paths = metricRequests(deck.visibleWidgets(), definitions);
    const visible = new Set(paths);
    for (const path of readings.keys()) {
        if (!visible.has(path)) {
            readings.delete(path);
        }
    }
    await Promise.all(paths.map(async path => {
        try {
            readings.set(path, await requestData(path));
        } catch {
            const previous = readings.get(path);
            readings.set(path, previous ? { ...previous, state: "stale" } : { samples: [], state: "unavailable" });
        }
    }));
}
