// Connects the Operations CPU block to the private Relay endpoint.
import { bindCatalog } from "./metric-catalog.mjs";
import { cpuState } from "./cpu-state.mjs";

const form = document.querySelector("#connect");
const input = document.querySelector("#token");
const connect = form.querySelector("button");
const connection = document.querySelector("#connection");
const status = document.querySelector("#cpu-status");
const value = document.querySelector("#cpu-value");
const observed = document.querySelector("#cpu-time");
const canvas = document.querySelector("#cpu-chart");
let token = "";
let series = { sampleSeconds: 15, samples: [] };
let disconnected = true;
const setCatalogConnected = bindCatalog(document.querySelector("#metric-catalog"), async path => {
    const response = await request(path);
    if (!response.ok) {
        throw new Error("Metric unavailable.");
    }

    return response.json();
});

form.addEventListener("submit", event => {
    event.preventDefault();
    token = input.value;
    input.value = "";
    connect.disabled = true;
    connection.textContent = "Connecting";
    void poll();
});

new ResizeObserver(render).observe(canvas);
input.disabled = false;
connect.disabled = false;

/// Sends a request through the signed-in Relay session.
function request(path) {
    return fetch(path, {
        headers: { Authorization: `Bearer ${token}` },
        signal: AbortSignal.timeout(5000)
    });
}

/// Loads the CPU series and schedules the next read after this request completes.
async function poll() {
    try {
        const response = await request("/api/cpu");
        if (response.status === 401) {
            token = "";
            setCatalogConnected(false);
            series = { sampleSeconds: 15, samples: [] };
            form.hidden = false;
            connect.disabled = false;
            connection.textContent = "Access denied";
            input.focus();
            render();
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
    } catch {
        disconnected = true;
        connection.textContent = "Connection lost · retrying";
        setCatalogConnected(false);
    }

    render();
    setTimeout(poll, series.sampleSeconds * 1000);
}

/// Updates the latest reading and draws the chart at its current display size.
function render() {
    const now = Date.now();
    const view = cpuState(series, now, disconnected);
    status.textContent = token ? view.status : "Disconnected";
    value.textContent = view.latest ? `${view.latest.busyPercent.toFixed(1)}%` : "—";
    if (view.latest) {
        observed.dateTime = view.latest.at;
        observed.title = view.latest.at;
        observed.textContent = new Date(view.latest.at).toLocaleTimeString();
    } else {
        observed.removeAttribute("datetime");
        observed.removeAttribute("title");
        observed.textContent = "No observation";
    }

    draw(view.segments, now);
}

/// Draws separate traces across the same one-hour axis, leaving missing intervals blank.
function draw(segments, now) {
    const ratio = window.devicePixelRatio || 1;
    const width = canvas.clientWidth;
    const height = canvas.clientHeight;
    canvas.width = width * ratio;
    canvas.height = height * ratio;
    const context = canvas.getContext("2d");
    context.scale(ratio, ratio);
    context.strokeStyle = "#74caff";
    context.fillStyle = "#74caff";
    for (const segment of segments) {
        context.beginPath();
        for (const [index, sample] of segment.entries()) {
            const x = Math.min(width - 1, (Date.parse(sample.at) - now + 3_600_000) / 3_600_000 * width);
            const y = 1 + (100 - sample.busyPercent) / 100 * Math.max(0, height - 2);
            if (index === 0) {
                context.moveTo(x, y);
                context.fillRect(x - 1, y - 1, 2, 2);
            } else {
                context.lineTo(x, y);
            }
        }

        context.stroke();
    }
}
