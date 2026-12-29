// Keeps readings, authentication and alerts scoped to the current Relay profile.
import { bindCatalog } from "./metric-catalog.mjs";
import { metricPath, metricRequests } from "./metric-reading.mjs";
import { bindDeck } from "./deck-editor.mjs";
import { starterMetrics } from "./starter-deck.mjs";
import { openWorkspace, profileOrigin } from "./workspace.mjs";
import { createProfileSession } from "./profile-session.mjs";
import { bindMenus } from "./menus.mjs";
import { bindAlerts } from "./alert-menu.mjs";

const workspace = openWorkspace({
    // Accesses storage within the workspace's error boundary.
    getItem(key) { return localStorage.getItem(key); },
    // Persists only browser workspace data.
    setItem(key, value) { localStorage.setItem(key, value); }
});
const form = document.querySelector("#connect");
const input = document.querySelector("#token");
const connect = form.querySelector("button");
const connection = document.querySelector("#connection");
const session = createProfileSession();
const readings = new Map();
const pending = new Map();
const emptyCpu = { sampleSeconds: 15, samples: [] };
const demoMetrics = starterMetrics.map(metric => metric.id === "cpu"
    ? { ...metric, mode: "sample", sampleValue: "37.5%" } : metric);
let profile = workspace.state.profiles.find(item => item.id === workspace.state.profileId) ?? workspace.state.profiles[0];
let definitions;
let catalog = starterMetrics;
let token = "";
let series = emptyCpu;
let disconnected = true;
let timer;
let menus;
const setCatalogConnected = bindCatalog(document.querySelector("#metric-catalog"), requestData);
const deck = bindDeck(document.querySelector("main"), catalog, read, workspace,
    (id, hours) => menus.inspect(id, hours), anchored => menus.pick(anchored));
const alertMenu = bindAlerts(document, {
    request: session.request, generation: () => session.generation, connected,
    metrics: () => catalog
});
menus = bindMenus(document, workspace, deck, {
    profileChanged: selectProfile, getProfile: () => profile, alertMenu,
    loadReadings: () => { if (connected()) void refreshModules(session.generation); },
    read, metrics: () => catalog
});
selectProfile(profile);

form.addEventListener("submit", event => {
    event.preventDefault();
    token = input.value;
    input.value = "";
    session.reset(profile.origin, token);
    connect.disabled = true;
    connection.textContent = "Connecting";
    void poll(session.generation);
});

input.disabled = false;
connect.disabled = false;

/// Returns whether the active profile has an authenticated live connection.
function connected() {
    return Boolean(token && !disconnected);
}

/// Switches data scope and invalidates reads from the previous profile.
function selectProfile(next) {
    clearTimeout(timer);
    let origin = "";
    try {
        origin = next.origin ? profileOrigin(next.origin) : "";
    } catch (error) {
        connection.textContent = error.message;
    }
    profile = { ...next, origin };
    token = "";
    input.value = "";
    session.reset(origin, "");
    readings.clear();
    pending.clear();
    definitions = undefined;
    series = emptyCpu;
    disconnected = true;
    setCatalogConnected(false);
    form.hidden = profile.id === "demo";
    connect.disabled = false;
    connection.textContent = profile.id === "demo" ? "Sample data" : "Disconnected";
    catalog = profile.id === "demo" ? demoMetrics : starterMetrics;
    deck.setMetrics(catalog);
    alertMenu.reset();
    refreshViews();
}

/// Reads an authenticated response and rejects it if the session changed during decoding.
async function requestData(path) {
    const epoch = session.generation;
    const response = await session.request(path);
    if (!response.ok) throw new Error("Metric unavailable.");
    const data = await response.json();
    if (session.generation !== epoch) throw new Error("Relay session changed.");
    return data;
}

/// Supplies either the current profile's reading or a clearly labeled sample series.
function read(metric, hours) {
    if (!metric) return undefined;
    if (metric.mode === "sample" && (profile.id === "demo" || !definitions?.some(item => item.id === metric.id))) {
        return sampleSeries(metric, hours);
    }
    if (metric.id === "cpu") {
        return { series, disconnected, authenticated: Boolean(token) };
    }
    return readings.get(metricPath(metric, hours));
}

/// Builds deterministic illustrative traces for the sample library.
function sampleSeries(metric, hours) {
    const latest = Number.parseFloat(metric.sampleValue?.replaceAll(",", ""));
    if (!Number.isFinite(latest)) return undefined;
    const stepSeconds = hours * 360;
    const end = Math.floor(Date.now() / 60_000) * 60_000;
    const multipliers = [0.8, 0.95, 0.86, 0.92, null, 0.97, 0.83, 0.9, 0.94, 1];
    return { state: "available", stepSeconds, samples: multipliers.map((factor, index) => ({
        at: new Date(end - (multipliers.length - 1 - index) * stepSeconds * 1000).toISOString(),
        value: factor === null ? null : Number((factor * latest).toFixed(2))
    })) };
}

/// Refreshes visible views without switching menus or losing drafts.
function refreshViews() {
    deck.refresh();
    menus?.render();
}

/// Loads CPU independently of optional modules and retries the same live profile.
async function poll(epoch) {
    try {
        const response = await session.request("/api/cpu");
        if (response.status === 401) {
            selectProfile(profile);
            connection.textContent = "Access denied";
            input.focus();
            return;
        }
        if (!response.ok) throw new Error("Relay is unavailable.");
        const data = await response.json();
        if (epoch !== session.generation) return;
        series = data;
        disconnected = false;
        form.hidden = true;
        connection.textContent = "Connected";
        setCatalogConnected(true);
        refreshViews();
        await Promise.all([refreshModules(epoch), alertMenu.refresh()]);
    } catch {
        if (epoch !== session.generation) return;
        disconnected = true;
        definitions = undefined;
        for (const [path, data] of readings) {
            readings.set(path, { ...data, state: "stale" });
        }
        connection.textContent = "Connection lost · retrying";
        setCatalogConnected(false);
        alertMenu.render();
    }
    if (epoch === session.generation) {
        refreshViews();
        timer = setTimeout(() => void poll(epoch), series.sampleSeconds * 1000);
    }
}

/// Discovers modules in this profile and shares concurrent reads across the visible views.
async function refreshModules(epoch) {
    if (!definitions) {
        try {
            const found = await load("/api/metrics");
            if (epoch !== session.generation) return;
            definitions = found;
            const merged = new Map(starterMetrics.map(metric => [metric.id, metric]));
            for (const metric of found) {
                merged.set(metric.id, { category: "API & DB", ...merged.get(metric.id), ...metric });
            }
            catalog = [...merged.values()];
            deck.setMetrics(catalog);
        } catch {
            return;
        }
    }

    const paths = metricRequests([...deck.visibleWidgets(), ...menus.visibleWidgets()], definitions);
    const visible = new Set(paths);
    for (const path of readings.keys()) {
        if (!visible.has(path)) readings.delete(path);
    }
    await Promise.all(paths.map(async path => {
        try {
            const data = await load(path);
            if (epoch === session.generation) readings.set(path, data);
        } catch {
            if (epoch !== session.generation) return;
            const previous = readings.get(path);
            readings.set(path, previous ? { ...previous, state: "stale" } : { samples: [], state: "unavailable" });
        }
    }));
    if (epoch === session.generation) refreshViews();
}

/// Shares one in-flight request per path and releases it after completion.
function load(path) {
    if (!pending.has(path)) {
        const result = requestData(path).finally(() => {
            if (pending.get(path) === result) pending.delete(path);
        });
        pending.set(path, result);
    }
    return pending.get(path);
}
