// Formats a metric series for the catalog preview.

/// Returns the catalog's data status and most recent observation.
export function describeReading(metric, series) {
    const observation = series.samples.findLast(sample => sample.value !== null);
    const status = {
        available: metric.mode === "sample" ? "Sample" : "Live",
        missing: "No readings",
        stale: "Stale",
        unavailable: "Unavailable"
    }[series.state];
    if (!observation) {
        return status;
    }

    const separator = metric.unit === "%" ? "" : " ";
    const value = new Intl.NumberFormat(undefined, { maximumFractionDigits: 1 }).format(observation.value);
    return `${status} · ${value}${separator}${metric.unit}`;
}

/// Resolves one API path for the requested range, sharing the default for unwindowed metrics.
export function metricPath(metric, hours) {
    const path = `/api/metrics/${encodeURIComponent(metric.id)}`;
    return metric.historyHours?.includes(hours) ? `${path}?hours=${hours}` : path;
}

/// Plans one read per visible metric and range, leaving CPU on its dedicated poller.
export function metricRequests(widgets, definitions) {
    const byId = new Map(definitions.map(metric => [metric.id, metric]));
    const paths = new Set();
    for (const widget of widgets) {
        const metric = byId.get(widget.metricId);
        if (metric && metric.id !== "cpu") {
            paths.add(metricPath(metric, widget.hours));
        }
    }

    return [...paths];
}
