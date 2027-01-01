// Presents each widget using shared per-metric readings and its own display settings.
import { cpuState } from "./cpu-state.mjs";

const numberFormat = new Intl.NumberFormat(undefined, { maximumFractionDigits: 1 });
const rangeLabels = { 1: "1h", 24: "24h", 720: "30d" };

/// Creates a tile and returns a renderer that can refresh it without moving keyboard focus.
export function createWidget(template, widget, metric, editing, read) {
    const tile = template.content.firstElementChild.cloneNode(true);
    const heading = tile.querySelector("h2 span");
    const select = tile.querySelector(".tile-select");
    const status = tile.querySelector(".tile-heading small");
    const value = tile.querySelector("strong");
    const chart = tile.querySelector(".chart");
    const canvas = chart.querySelector("canvas");
    const footer = tile.querySelector(".tile-footer");
    const observed = footer.querySelector("time");
    const resize = tile.querySelector(".resize-widget");
    const name = metric?.name ?? widget.metricId;
    if (!editing) {
        tile.tabIndex = 0;
        tile.setAttribute("role", "button");
        tile.setAttribute("aria-label", `Inspect ${name}`);
    }
    tile.dataset.widget = widget.id;
    tile.dataset.metric = widget.metricId;
    tile.classList.add(widget.accent);
    tile.classList.toggle("compact", widget.height === 1);
    tile.classList.toggle("wide-compact", widget.height === 1 && widget.width > 1);
    heading.textContent = select.textContent = name;
    heading.hidden = editing;
    select.hidden = resize.hidden = !editing;
    resize.setAttribute("aria-label", `Resize ${name}`);
    footer.firstElementChild.textContent = rangeLabels[widget.hours];
    const scaleLabel = metric?.unit === "%" ? ", 0 to 100 percent" : metric?.unit ? `, in ${metric.unit}` : "";
    canvas.setAttribute("aria-label", `${name} history over ${rangeLabels[widget.hours]}${scaleLabel}`);

    const axes = document.createElement("div");
    axes.className = "axis-labels";
    axes.hidden = true;
    if (widget.axes) {
        chart.after(axes);
    }

    // Updates the readings, observation time and trace without recreating the tile.
    function render() {
        const view = reading(metric, read(metric, widget.hours));
        value.textContent = view.value;
        status.textContent = view.status;
        tile.title = `${name} · ${view.status}${view.at ? ` · ${view.at}` : ""}`;
        chart.hidden = widget.chart === "value" || (widget.width === 1 && widget.height === 1) || !view.series;
        footer.hidden = widget.height === 1 || !view.at;
        if (view.at) {
            observed.dateTime = observed.title = view.at;
            observed.textContent = new Date(view.at).toLocaleTimeString();
        }

        if (!chart.hidden) {
            const scale = draw(canvas, widget, metric, view.series);
            if (widget.axes && scale) {
                axes.hidden = false;
                const end = new Date();
                const start = new Date(end.getTime() - widget.hours * 3_600_000);
                axes.textContent = `${start.toLocaleString()} – ${end.toLocaleString()} · ${numberFormat.format(scale.minimum)}–${numberFormat.format(scale.maximum)} ${metric.unit}`;
            }
        } else {
            axes.hidden = true;
        }
    }

    return { tile, render };
}

/// Adapts the original CPU endpoint and catalog series to the same tile display.
export function reading(metric, data) {
    if (!metric) {
        return { value: "—", status: "Metric unavailable" };
    }

    if (metric.id === "cpu" && metric.mode !== "sample") {
        const { series, disconnected, authenticated } = data;
        const view = cpuState(series, Date.now(), disconnected);
        return {
            value: view.latest ? `${view.latest.busyPercent.toFixed(1)}%` : "—",
            status: authenticated ? view.status : "Disconnected",
            at: view.latest?.at,
            series: view.segments.map(segment => segment.map(sample => ({ at: sample.at, value: sample.busyPercent })))
        };
    }

    if (!data) {
        return { value: metric.sampleValue ?? "—", status: metric.mode === "sample" && metric.sampleValue ? "Sample" : "No readings" };
    }

    const latest = data.samples.findLast(sample => sample.value !== null);
    const separator = metric.unit === "%" || !metric.unit ? "" : " ";
    const status = {
        available: metric.mode === "sample" ? "Sample" : "Live",
        missing: "No readings",
        stale: "Stale",
        unavailable: "Unavailable"
    }[data.state];
    return {
        value: latest ? `${numberFormat.format(latest.value)}${separator}${metric.unit}` : "—",
        status,
        at: latest?.at,
        series: splitSeries(data.samples, data.stepSeconds ?? metric.sampleSeconds)
    };
}

/// Keeps visible gaps where a sample is null or where more than two intervals are missing.
function splitSeries(samples, sampleSeconds) {
    const segments = [];
    let segment = [];
    for (const sample of samples) {
        const previous = segment.at(-1);
        if (sample.value === null || (previous && Date.parse(sample.at) - Date.parse(previous.at) > sampleSeconds * 2000)) {
            segment = [];
        }

        if (sample.value !== null) {
            if (segment.length === 0) {
                segments.push(segment);
            }
            segment.push(sample);
        }
    }
    return segments;
}

/// Draws the retained samples against the selected time axis in device pixels.
function draw(canvas, widget, metric, segments) {
    const width = canvas.clientWidth;
    const height = canvas.clientHeight;
    if (!width || !height) {
        return;
    }

    const ratio = window.devicePixelRatio || 1;
    canvas.width = width * ratio;
    canvas.height = height * ratio;
    const context = canvas.getContext("2d");
    context.scale(ratio, ratio);
    const accent = getComputedStyle(canvas).getPropertyValue("--accent");
    context.strokeStyle = context.fillStyle = accent;
    const now = Date.now();
    const windowMs = widget.hours * 3_600_000;
    const points = segments.flat();
    const maximum = metric.unit === "%" ? 100 : Math.max(1, ...points.map(point => point.value));
    const minimum = Math.min(0, ...points.map(point => point.value));
    for (const segment of segments) {
        context.beginPath();
        let first = true;
        for (const sample of segment) {
            const elapsed = now - Date.parse(sample.at);
            if (elapsed < 0 || elapsed > windowMs) {
                continue;
            }

            const x = Math.min(width - 1, (1 - elapsed / windowMs) * width);
            const y = 1 + (maximum - sample.value) / (maximum - minimum) * Math.max(0, height - 2);
            if (widget.chart === "bars") {
                context.fillRect(x - 1, y, 2, height - y);
            } else if (first) {
                context.moveTo(x, y);
                context.fillRect(x - 1, y - 1, 2, 2);
            } else {
                context.lineTo(x, y);
            }
            first = false;
        }
        context.stroke();
    }
    return { minimum, maximum };
}
