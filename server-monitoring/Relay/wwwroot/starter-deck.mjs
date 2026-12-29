// Defines the Operations starter and metrics available before a connection is opened.

const supportedSizes = [{ width: 1, height: 1 }, { width: 2, height: 1 }, { width: 2, height: 2 }];
const fixtures = [
    ["players", "Players online", "1,284", 0, 0, 2, 2, "mint"],
    ["peak", "24h peak", "1,672", 2, 0, 2, 2, "mint"],
    ["average", "Avg request", "42 ms", 4, 0, 2, 2, "blue"],
    ["requests", "Requests/s", "318", 6, 0, 2, 2, "amber"],
    ["daily", "Daily peak players", "1,672", 0, 2, 5, 3, "mint"],
    ["latency", "API p95", "118 ms", 5, 2, 3, 3, "blue"],
    ["cpu", "CPU", "—", 0, 5, 2, 2, "blue"],
    ["memory", "Memory", "9.6 GB", 2, 5, 2, 2, "mint"],
    ["disk", "Disk", "47%", 4, 5, 2, 2, "amber"],
    ["network", "Network out", "18 Mb/s", 6, 5, 2, 2, "blue"],
    ["errors", "HTTP 5xx", "0.08%", 0, 7, 3, 2, "coral"],
    ["db-query", "DB query", "26 ms", 3, 7, 2, 2, "violet"]
];

const historyMetrics = new Set(["cpu", "db-query", "players", "peak", "daily"]);

export const starterDeck = {
    name: "Operations",
    widgets: fixtures.map(([metricId, , , column, row, width, height, accent]) =>
        ({ id: `${metricId}-starter`, metricId, column, row, width, height, accent,
            hours: 1, chart: historyMetrics.has(metricId) ? "line" : "value" }))
};

export const starterMetrics = fixtures.map(([id, name, sampleValue, , , , , accent]) => ({
    id, name, sampleValue, accent, supportedSizes,
    mode: id === "cpu" ? "live" : "sample",
    defaultChart: historyMetrics.has(id) ? "line" : "value",
    unit: id === "cpu" ? "%" : id === "db-query" ? "ms" : ""
}));
