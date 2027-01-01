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
    unit: ({ cpu: "%", "db-query": "ms", average: "ms", latency: "ms", memory: "GB", disk: "%",
        network: "Mb/s", errors: "%" })[id] ?? ""
}));

const extra = [
    ["new-cities", "New cities", "12", "Game", ""],
    ["city-saves", "City saves/min", "218", "Game", ""],
    ["sessions", "Sessions", "646", "Game", ""],
    ["research", "Research starts", "58", "Game", ""],
    ["upgrades", "City upgrades", "94", "Game", ""],
    ["api-p99", "API p99", "180 ms", "API & DB", "ms"],
    ["db-connections", "DB connections", "18", "API & DB", ""],
    ["network-in", "Network in", "11 Mb/s", "VPS", "Mb/s"],
    ["uptime", "Uptime", "14 d", "VPS", "d"],
    ["disk-writes", "Disk writes", "3 MB/s", "VPS", "MB/s"]
];

const groups = {
    Game: ["players", "peak", "daily"],
    "API & DB": ["average", "requests", "latency", "errors", "db-query"],
    VPS: ["cpu", "memory", "disk", "network"]
};

for (const metric of starterMetrics) {
    metric.category = Object.keys(groups).find(group => groups[group].includes(metric.id));
}

for (const [id, name, sampleValue, category, unit] of extra) {
    starterMetrics.push({ id, name, sampleValue, category, unit, mode: "sample", supportedSizes, defaultChart: "line" });
}

export const gameDeck = {
    name: "Game activity",
    widgets: starterMetrics.filter(metric => metric.category === "Game").map((metric, index) => ({
        id: `game-${metric.id}`, metricId: metric.id, column: index % 4 * 2, row: Math.floor(index / 4) * 2,
        width: 2, height: 2, hours: 1, chart: "line", accent: "mint"
    }))
};
