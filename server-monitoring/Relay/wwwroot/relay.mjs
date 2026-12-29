// Keeps the private Relay session and shares each metric reading across the deck.
import { bindCatalog } from "./metric-catalog.mjs";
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
const deck = bindDeck(document.querySelector("main"), starterMetrics, metricId =>
    metricId === "cpu" ? { series, disconnected, authenticated: Boolean(token) } : readings.get(metricId));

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

    const displayed = new Set(deck.metricIds());
    await Promise.all(definitions.filter(metric => metric.id !== "cpu" && displayed.has(metric.id)).map(async metric => {
        try {
            readings.set(metric.id, await requestData(`/api/metrics/${encodeURIComponent(metric.id)}`));
        } catch {
            const previous = readings.get(metric.id);
            readings.set(metric.id, previous ? { ...previous, state: "stale" } : { samples: [], state: "unavailable" });
        }
    }));
}
