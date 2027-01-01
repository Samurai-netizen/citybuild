// Connects the Relay menus to the shared workspace, editor and registry.
import { action, card, fillSelect } from "./menu-dom.mjs";
import { filterMetrics, profileOrigin } from "./workspace.mjs";
import { createWidget, reading } from "./widget-view.mjs";

/// Binds the menu views and exposes their active reading requests.
export function bindMenus(root, workspace, deck, { profileChanged, getProfile, alertMenu, loadReadings, read, metrics }) {
    // Looks up a control within the workspace.
    const element = selector => root.querySelector(selector);
    const status = element("#menu-status");
    const pickerDialog = element("#picker-dialog");
    const inspectDialog = element("#inspect-dialog");
    const confirmDialog = element("#discard-dialog");
    const deckDialog = element("#deck-dialog");
    const deckForm = element("#deck-form");
    const historyFields = [element("#history-first"), element("#history-second")];
    const range = element("#history-hours");
    const template = element("#widget-template");
    let page = "monitor";
    let inspecting;
    let pending;
    let deckCommand;
    let charts = [];
    let chartKey = "";
    let renderedDecks;
    let renderedProfiles;

    root.addEventListener("click", event => {
        const link = event.target.closest("[data-page]");
        if (link) {
            navigate(link.dataset.page);
        }
        if (event.target.closest(".close-dialog")) {
            event.target.closest("dialog").close();
        }
    });
    confirmDialog.addEventListener("close", () => {
        const next = pending;
        pending = undefined;
        if (confirmDialog.returnValue === "discard") {
            deck.discard();
            next?.();
        } else if (confirmDialog.returnValue === "save" && deck.save()) {
            next?.();
        }
    });
    element("#quick-add").addEventListener("click", () => pick());
    element("#picker-search").addEventListener("input", renderPicker);
    element("#picker-filter").addEventListener("change", renderPicker);
    element("#new-deck").addEventListener("click", () => promptDeck("New deck", "", name => workspace.addDeck(name)));
    deckForm.addEventListener("submit", event => {
        event.preventDefault();
        if (attempt(() => deckCommand(deckForm.elements.name.value), "#deck-dialog-status")) {
            deckDialog.close();
            deck.redraw();
            render();
        }
    });
    element("#library-search").addEventListener("input", renderLibrary);
    element("#library-filter").addEventListener("change", renderLibrary);
    for (const select of [...historyFields, range]) {
        select.addEventListener("change", () => {
            renderCharts();
            loadReadings();
        });
    }
    element("#inspect-compare").addEventListener("click", () => {
        const { metricId, hours } = inspecting;
        inspectDialog.close();
        navigate("history", () => {
            historyFields[0].value = metricId;
            range.value = hours;
        });
    });
    element("#inspect-add").addEventListener("click", () => {
        const { metricId, hours } = inspecting;
        inspectDialog.close();
        add(metricId, hours);
    });
    element("#inspect-alert").addEventListener("click", () => {
        const { metricId } = inspecting;
        inspectDialog.close();
        navigate("alerts", undefined, () => alertMenu.openRule(metricId));
    });
    inspectDialog.addEventListener("close", () => {
        inspecting = undefined;
        renderCharts();
    });
    element("#add-profile").addEventListener("submit", event => {
        event.preventDefault();
        const form = event.target;
        const success = attempt(() => {
            const origin = profileOrigin(form.elements.address.value);
            const name = form.elements.name.value.trim();
            if (!name || workspace.state.profiles.some(profile => profile.origin === origin)) {
                throw new Error("Use a profile name and an unused forwarded address.");
            }
            const profile = { id: crypto.randomUUID(), name, origin };
            workspace.update({ profiles: [...workspace.state.profiles, profile] });
        });
        if (success) {
            form.reset();
            renderProfiles();
        }
    });
    for (const [id, preference] of [["#contrast", "contrast"], ["#larger", "larger"]]) {
        element(id).addEventListener("change", event => {
            attempt(() => workspace.update({ [preference]: event.target.checked }));
            applySettings();
        });
    }
    element("#settings-export").addEventListener("click", deck.exportDeck);
    element("#reset-demo").addEventListener("click", () => {
        if (window.confirm("Clear favorites for the sample profile?")) {
            attempt(() => workspace.update({ favorites: { ...workspace.state.favorites, demo: [] } }));
            status.textContent ||= "Sample preferences reset.";
        }
    });
    applySettings();
    show("monitor");

    return {
        inspect,
        pick,
        render,
        // Includes visible comparisons and previews in the shared request planner.
        visibleWidgets() {
            if (inspecting) {
                return [inspecting, ...(page === "history" ? historyWidgets() : [])];
            }
            return page === "history" ? historyWidgets() : page === "library"
                ? displayedMetrics().map(metric => ({ metricId: metric.id, hours: 1 })) : [];
        }
    };

    // Performs a local change and reports validation or storage failures in place.
    function attempt(run, target = "#menu-status") {
        const message = element(target);
        message.textContent = "";
        try {
            run();
            return true;
        } catch (error) {
            message.textContent = error.message;
            return false;
        }
    }

    // Offers to save or discard the current draft before a navigation action.
    function leaveDraft(next) {
        if (!deck.editing) {
            next();
            return;
        }
        pending = next;
        confirmDialog.returnValue = "";
        confirmDialog.showModal();
    }

    // Navigates to a menu with a draft guard and initializes any deep-linked choices.
    function navigate(next, initialize, after) {
        // Applies the navigation after any required draft decision.
        const go = () => {
            if (next === "history") {
                fillHistory();
            }
            initialize?.();
            show(next);
            after?.();
        };
        if (page === "monitor" && next !== "monitor") {
            leaveDraft(go);
        } else {
            go();
        }
    }

    // Switches visible panels and requests readings appropriate to the new view.
    function show(next) {
        page = next;
        status.textContent = "";
        for (const view of root.querySelectorAll("[data-view]")) {
            view.hidden = view.dataset.view !== next;
        }
        for (const link of root.querySelectorAll("#navigation [data-page]")) {
            if (link.dataset.page === next) {
                link.setAttribute("aria-current", "page");
            } else {
                link.removeAttribute("aria-current");
            }
        }
        render();
        const heading = element(`[data-view="${next}"] h1`);
        heading.tabIndex = -1;
        heading.focus({ preventScroll: true });
        loadReadings();
    }

    // Refreshes the currently visible menu and any open inspection.
    function render() {
        element("#profile-link").textContent = getProfile().name;
        if (page === "decks") renderDecks();
        if (page === "library") renderLibrary();
        if (page === "profiles") renderProfiles();
        if (page === "history") fillHistory();
        if (page === "alerts" || page === "inbox") alertMenu.render();
        renderCharts();
    }

    // Opens the name form for a new deck, rename or duplicate operation.
    function promptDeck(title, initial, command) {
        deckCommand = command;
        element("#deck-dialog-title").textContent = title;
        element("#deck-dialog-status").textContent = "";
        deckForm.elements.name.value = initial;
        deckDialog.showModal();
    }

    // Shows stored deck tiles, miniature rectangles and management actions.
    function renderDecks() {
        if (renderedDecks === workspace.state.decks) return;
        renderedDecks = workspace.state.decks;
        element("#deck-list").replaceChildren(...Object.entries(workspace.state.decks).map(([id, layout]) => {
            const item = card(layout.name, `${layout.widgets.length} widgets`, [
                action("Open", () => {
                    if (attempt(() => workspace.selectDeck(id))) {
                        deck.redraw();
                        show("monitor");
                    }
                }),
                action("Rename", () => promptDeck("Rename deck", layout.name, name => {
                    workspace.renameDeck(id, name);
                })),
                action("Duplicate", () => promptDeck("Duplicate deck", `${layout.name} copy`, name => {
                    workspace.addDeck(name, layout.widgets);
                })),
                action("Delete", () => {
                    if (window.confirm(`Delete “${layout.name}”?`) && attempt(() => workspace.removeDeck(id))) {
                        deck.redraw();
                        renderDecks();
                    }
                })
            ]);
            const miniature = document.createElement("div");
            miniature.className = "deck-miniature";
            miniature.setAttribute("aria-hidden", "true");
            for (const widget of layout.widgets) {
                const rectangle = document.createElement("span");
                rectangle.style.gridArea = `${widget.row + 1} / ${widget.column + 1} / span ${widget.height} / span ${widget.width}`;
                miniature.append(rectangle);
            }
            item.prepend(miniature);
            return item;
        }));
    }

    // Returns the current profile's favorite IDs.
    function favorites() {
        return workspace.state.favorites[getProfile().id] ?? [];
    }

    // Finds metrics matching the current library filters.
    function displayedMetrics() {
        return filterMetrics(metrics(), element("#library-search").value, element("#library-filter").value, favorites());
    }

    // Shows metric readings and per-profile favorites in the searchable library.
    function renderLibrary() {
        const list = element("#library-list");
        const matching = displayedMetrics();
        if (!matching.length) {
            list.textContent = "No metrics match this search.";
            return;
        }
        // Keep focused controls intact while polling by updating readings in place.
        const sameList = [...list.children].map(item => item.dataset.metric).join() === matching.map(metric => metric.id).join();
        if (sameList) {
            for (const [index, metric] of matching.entries()) {
                updateLibraryCard(list.children[index], metric);
            }
            return;
        }
        list.replaceChildren(...matching.map(metric => {
            const favored = favorites().includes(metric.id);
            const favorite = action(favored ? "Unfavorite" : "Favorite", () => {
                const current = favorites();
                const ids = current.includes(metric.id) ? current.filter(id => id !== metric.id) : [...current, metric.id];
                if (attempt(() => workspace.update({ favorites: { ...workspace.state.favorites, [getProfile().id]: ids } }))) {
                    favorite.textContent = ids.includes(metric.id) ? "Unfavorite" : "Favorite";
                    favorite.setAttribute("aria-pressed", String(ids.includes(metric.id)));
                    renderLibrary();
                }
            });
            favorite.setAttribute("aria-pressed", String(favored));
            const item = card(metric.name, "", [
                favorite, action("Inspect", () => inspect(metric.id)), action("Add", () => add(metric.id, 1))
            ]);
            item.dataset.metric = metric.id;
            const trend = document.createElement("span");
            trend.className = "library-trend";
            trend.setAttribute("role", "img");
            item.querySelector("p").after(trend);
            updateLibraryCard(item, metric);
            return item;
        }));
        loadReadings();
    }

    // Updates a value and compact trend without moving focus from the library controls.
    function updateLibraryCard(item, metric) {
        const view = reading(metric, read(metric, 1));
        item.querySelector("p").textContent = `${view.status} · ${view.value}`;
        const trend = item.querySelector(".library-trend");
        const values = view.series?.flat().slice(-10).map(sample => sample.value) ?? [];
        trend.hidden = values.length < 2;
        if (!trend.hidden) {
            const low = Math.min(...values);
            const span = Math.max(1, Math.max(...values) - low);
            trend.textContent = values.map(value => "▁▂▃▄▅▆▇█"[Math.round(7 * (value - low) / span)]).join("");
            trend.setAttribute("aria-label", `Recent ${metric.name} observations: ${values.join(", ")}`);
        }
    }

    // Opens the same registry as the library while retaining any clicked grid anchor.
    function pick(anchored = false) {
        element("#picker-title").textContent = anchored ? "Add widget at selected cell" : "Add widget";
        element("#picker-search").value = "";
        element("#picker-filter").value = "All";
        renderPicker();
        pickerDialog.showModal();
    }

    // Applies the library filters within the add-widget dialog.
    function renderPicker() {
        const list = element("#picker-list");
        const matching = filterMetrics(metrics(), element("#picker-search").value, element("#picker-filter").value, favorites());
        list.replaceChildren(...matching.map(metric => card(metric.name, metric.category, [action("Add", () => {
            pickerDialog.close();
            add(metric.id, 1);
        })])));
        if (!matching.length) list.textContent = "No metrics match this search.";
    }

    // Places an independent copy in the current draft and returns to Monitor.
    function add(id, hours) {
        show("monitor");
        deck.addMetric(id, hours);
        loadReadings();
    }

    // Opens a metric inspector with an expanded shared chart.
    function inspect(id, hours = 1) {
        const metric = metrics().find(item => item.id === id);
        inspecting = { metricId: id, hours };
        element("#inspect-title").textContent = metric?.name ?? id;
        element("#inspect-add").disabled = !metric;
        element("#inspect-compare").disabled = !metric;
        element("#inspect-alert").disabled = metric?.mode !== "live" || !alertMenu.connected();
        inspectDialog.showModal();
        renderCharts();
        loadReadings();
    }

    // Keeps two independent metric choices for the shared history window.
    function fillHistory() {
        const definitions = metrics();
        const firstVisit = !historyFields[1].options.length;
        for (const field of historyFields) {
            const ids = definitions.map(metric => metric.id).join();
            if ([...field.options].map(option => option.value).join() !== ids) {
                fillSelect(field, definitions);
            }
        }
        if (firstVisit && definitions.length > 1) {
            historyFields[1].selectedIndex = 1;
        }
    }

    // Describes the requested comparison widgets using the shared time range.
    function historyWidgets() {
        return historyFields.map(field => ({ metricId: field.value, hours: Number(range.value) }));
    }

    // Draws the active comparison and inspector without rebuilding them on each poll.
    function renderCharts() {
        const comparison = page === "history" ? historyWidgets() : [];
        const preview = inspecting ? [inspecting] : [];
        const definitions = metrics();
        const nextKey = JSON.stringify([comparison, preview, definitions.map(metric => [metric.id, metric.mode, metric.unit])]);
        if (chartKey !== nextKey) {
            chartKey = nextKey;
            charts = [];
            for (const [selector, widgets] of [["#history-charts", comparison], ["#inspect-chart", preview]]) {
                element(selector).replaceChildren(...widgets.map((widget, index) => {
                    const metric = definitions.find(item => item.id === widget.metricId);
                    const view = createWidget(template, { ...widget, id: `chart-${index}`, width: 3, height: 3,
                        chart: "line", axes: true, accent: index ? "violet" : "blue" }, metric, false, read);
                    view.tile.removeAttribute("tabindex");
                    view.tile.removeAttribute("role");
                    charts.push(view);
                    return view.tile;
                }));
            }
        }
        for (const chart of charts) chart.render();
    }

    // Lists live and sample profiles and scopes switches to the selected server.
    function renderProfiles() {
        const state = workspace.state;
        if (renderedProfiles === state) return;
        renderedProfiles = state;
        const list = element("#profile-list");
        list.replaceChildren(...workspace.state.profiles.map(profile => {
            const current = profile.id === getProfile().id;
            const select = action(current ? "Selected" : "Switch", () => {
                if (attempt(() => workspace.update({ profileId: profile.id }))) {
                    element("#library-list").replaceChildren();
                    profileChanged(profile);
                    show("monitor");
                }
            });
            select.disabled = current;
            const controls = [select];
            if (profile.id !== "local" && profile.id !== "demo") {
                controls.push(action("Remove", () => {
                    if (window.confirm(`Remove “${profile.name}”?`) && attempt(() => workspace.update({
                        profiles: workspace.state.profiles.filter(item => item.id !== profile.id),
                        profileId: current ? "local" : workspace.state.profileId
                    }))) {
                        if (current) profileChanged(workspace.state.profiles[0]);
                        render();
                    }
                }));
            }
            return card(profile.name, profile.id === "demo" ? "Sample fixtures" : profile.origin || location.origin, controls);
        }));
    }

    // Applies appearance preferences without changing stored layouts.
    function applySettings() {
        const { contrast, larger } = workspace.state;
        document.documentElement.classList.toggle("high-contrast", contrast);
        document.documentElement.classList.toggle("large-labels", larger);
        element("#contrast").checked = contrast;
        element("#larger").checked = larger;
    }
}
