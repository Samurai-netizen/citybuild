// Binds the rule editor and inbox to the active Relay installation.

import { action, card, fillSelect } from "./menu-dom.mjs";

/// Connects private alert and acknowledgement operations to the active profile.
export function bindAlerts(root, { request, generation, connected, metrics }) {
    // Looks up a control within the workspace.
    const element = selector => root.querySelector(selector);
    const dialog = element("#rule-dialog");
    const form = element("#rule-form");
    let rule;
    let snapshot = { rules: [], events: [] };
    let problem = "";
    let rendered = "";

    element("#new-alert").addEventListener("click", () => openRule());
    form.addEventListener("submit", async event => {
        event.preventDefault();
        const epoch = generation();
        const selected = rule;
        const body = {
            metricId: form.elements.metricId.value, direction: form.elements.direction.value,
            threshold: Number(form.elements.threshold.value), durationMinutes: Number(form.elements.durationMinutes.value),
            enabled: selected?.enabled ?? true
        };
        if (await mutate(selected ? `/api/alerts/rules/${selected.id}` : "/api/alerts/rules",
            selected ? "PUT" : "POST", body) && epoch === generation()) {
            dialog.close();
        } else if (epoch === generation()) {
            element("#rule-error").textContent = problem;
        }
    });

    return {
        render, refresh, connected, openRule,
        // Drops rules, unread counts and network errors from the previous profile.
        reset() {
            snapshot = { rules: [], events: [] };
            problem = "";
            if (dialog.open) dialog.close();
            render();
        }
    };

    // Opens a rule form for an existing rule or a preselected live metric.
    function openRule(metricId, existing) {
        if (!connected()) return;
        rule = existing;
        const live = metrics().filter(metric => metric.mode === "live");
        fillSelect(form.elements.metricId, live);
        if (live.some(metric => metric.id === (existing?.metricId ?? metricId))) {
            form.elements.metricId.value = existing?.metricId ?? metricId;
        }
        form.elements.direction.value = existing?.direction ?? "above";
        form.elements.threshold.value = existing?.threshold ?? "";
        form.elements.durationMinutes.value = existing?.durationMinutes ?? 5;
        element("#rule-title").textContent = existing ? "Edit alert rule" : "New alert rule";
        element("#rule-error").textContent = "";
        dialog.showModal();
    }

    // Reads the current installation's rules and recent events.
    async function refresh() {
        if (!connected()) {
            render();
            return;
        }
        const epoch = generation();
        try {
            const response = await request("/api/alerts");
            if (!response.ok) throw new Error("Alert data unavailable.");
            const next = await response.json();
            if (epoch !== generation()) return;
            snapshot = next;
            problem = "";
        } catch {
            if (epoch !== generation()) return;
            problem = "Could not read rules and events.";
        }
        render();
    }

    // Saves one authenticated operation, then reloads the same profile.
    async function mutate(path, method, body) {
        const epoch = generation();
        try {
            const response = await request(path, body === undefined ? { method } :
                { method, headers: { "Content-Type": "application/json" }, body: JSON.stringify(body) });
            if (!response.ok) throw new Error("Could not save this alert change.");
            if (epoch !== generation()) return false;
            await refresh();
            return epoch === generation();
        } catch (error) {
            if (epoch === generation()) {
                problem = error.message;
                render();
            }
            return false;
        }
    }

    // Renders shared acknowledgement state in both alert views.
    function render() {
        const ready = connected();
        const renderKey = JSON.stringify([ready, problem, snapshot]);
        element("#new-alert").disabled = !ready;
        if (renderKey === rendered) return;
        rendered = renderKey;
        element("#alert-status").textContent = problem || (ready ? "" : "Connect to a live server to manage alert rules.");
        const unread = snapshot.events.filter(event => !event.acknowledged).length;
        element("#unread").textContent = unread ? String(unread) : "";
        const rules = element("#alert-list");
        rules.replaceChildren(...snapshot.rules.map(item => card(name(item.metricId),
            `${item.direction} ${item.threshold} for ${item.durationMinutes} min · ${item.enabled ? "Enabled" : "Paused"}`, [
                ruleAction("Edit", () => openRule(item.metricId, item)),
                ruleAction(item.enabled ? "Pause" : "Resume", () => void mutate(`/api/alerts/rules/${item.id}`, "PUT",
                    { ...item, enabled: !item.enabled })),
                ruleAction("Delete", () => {
                    if (window.confirm("Delete this rule?")) void mutate(`/api/alerts/rules/${item.id}`, "DELETE");
                })
            ])));
        if (!rules.children.length && ready) rules.textContent = "No alert rules.";
        for (const selector of ["#recent-events", "#inbox-list"]) {
            const list = element(selector);
            list.replaceChildren(...snapshot.events.map(item => card(name(item.metricId),
                `${item.value} · ${new Date(item.at).toLocaleString()} · ${item.acknowledged ? "Acknowledged" : "Unread"}`,
                item.acknowledged ? [] : [ruleAction("Acknowledge", () => void mutate(`/api/alerts/events/${item.id}/acknowledge`, "POST"))])));
            if (!list.children.length) list.textContent = "No alert events.";
        }
    }

    // Creates an alert action disabled while the private service is disconnected.
    function ruleAction(label, run) {
        const button = action(label, run);
        button.disabled = !connected();
        return button;
    }

    // Resolves labels from the same registry used by Monitor.
    function name(id) {
        return metrics().find(metric => metric.id === id)?.name ?? id;
    }
}
