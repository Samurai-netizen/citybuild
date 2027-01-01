// Populates the Operations metric picker from Relay's registered definitions.
import { describeReading } from "./metric-reading.mjs";

/// Binds the picker to the existing signed-in session and returns a connection-state callback.
export function bindCatalog(details, request) {
    const picker = details.querySelector("select");
    const description = details.querySelector("p");
    const reading = details.querySelector("output");
    let definitions = [];
    let generation = 0;

    details.addEventListener("toggle", () => {
        if (details.open && !details.hidden) {
            void load();
        }
    });
    picker.addEventListener("change", () => void inspect());

    /// Refreshes the list on open and retains the selected metric when possible.
    async function load() {
        const requested = ++generation;
        const selected = picker.value;
        picker.disabled = true;
        reading.textContent = "Loading metrics";
        try {
            const catalog = await request("/api/metrics");
            if (requested !== generation) {
                return;
            }

            definitions = catalog;
            picker.replaceChildren(...definitions.map(metric => new Option(metric.name, metric.id)));
            if (definitions.some(metric => metric.id === selected)) {
                picker.value = selected;
            }

            picker.disabled = definitions.length === 0;
            await inspect();
        } catch {
            if (requested === generation) {
                reading.textContent = "Metric catalog unavailable";
            }
        }
    }

    /// Reads the selected module, discarding results overtaken by a selection or connection change.
    async function inspect() {
        const requested = ++generation;
        const metric = definitions.find(item => item.id === picker.value);
        description.textContent = metric?.description ?? "";
        reading.textContent = metric ? "Loading reading" : "No metrics";
        if (!metric) {
            return;
        }

        try {
            const series = await request(`/api/metrics/${encodeURIComponent(metric.id)}`);
            if (requested === generation) {
                reading.textContent = describeReading(metric, series);
            }
        } catch {
            if (requested === generation) {
                reading.textContent = "Reading unavailable";
            }
        }
    }

    return connected => {
        if (!connected) {
            generation++;
            definitions = [];
            picker.replaceChildren();
            description.textContent = "";
            reading.textContent = "";
            details.open = false;
        }

        details.hidden = !connected;
    };
}
