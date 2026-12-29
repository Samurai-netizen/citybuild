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

/// Plans shared history requests for the active deck.
export function metricRequests() {
    return [];
}
