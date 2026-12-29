// Connects the Monitor draft controls, grid and browser-local save.

import { accents, canPlace, columns, createDeckDraft, encodeDeck, findPlacement, rows, snapRectangle } from "./deck-layout.mjs";
import { createWidget } from "./widget-view.mjs";

const directions = { ArrowLeft: [-1, 0], ArrowRight: [1, 0], ArrowUp: [0, -1], ArrowDown: [0, 1] };

/// Binds the active deck and returns callbacks for refreshing the shared readings and definitions.
export function bindDeck(root, metrics, read, workspace, inspect, pick) {
    // Looks up a control in the Monitor view.
    const element = selector => root.querySelector(selector);
    const grid = element(".deck");
    const editor = element("#editor");
    const edit = element("#edit-deck");
    const exportButton = element("#export-deck");
    const status = element("#editor-status");
    const undo = element("#undo-deck");
    const name = element("#deck-name");
    const picker = element("#add-metric");
    const settings = element("#widget-settings");
    const width = element("#widget-width");
    const height = element("#widget-height");
    const chart = element("#widget-chart");
    const hours = element("#widget-hours");
    const accent = element("#widget-accent");
    const template = element("#widget-template");
    const preview = document.createElement("div");
    preview.className = "placement-preview";
    preview.hidden = true;
    preview.setAttribute("aria-hidden", "true");
    let available = metrics;
    let draft;
    let selectedId;
    let anchor;
    let gesture;
    let tiles = [];
    if (workspace.warning) {
        announce(workspace.warning);
    }

    edit.addEventListener("click", () => begin());
    exportButton.addEventListener("click", exportDeck);
    element("#cancel-deck").addEventListener("click", () => closeDraft("Draft discarded."));
    element("#save-deck").addEventListener("click", save);
    undo.addEventListener("click", () => {
        draft.undo();
        anchor = undefined;
        redraw();
        announce("Undid the last change.");
        (undo.disabled ? name : undo).focus();
    });
    name.addEventListener("change", () => {
        if (name.value.trim()) {
            apply({ ...draft.current, name: name.value.trim() });
        }
    });
    element("#add-widget").addEventListener("click", () => addWidget());
    element("#remove-widget").addEventListener("click", () => {
        const current = draft.current;
        apply({ ...current, widgets: current.widgets.filter(widget => widget.id !== selectedId) });
        picker.focus();
        announce("Widget removed.");
    });

    for (const [control, key] of [[width, "width"], [height, "height"], [chart, "chart"], [hours, "hours"], [accent, "accent"]]) {
        control.addEventListener("change", () => {
            const value = control.type === "number" || key === "hours" ? Number(control.value) : control.value;
            updateWidget({ ...selectedWidget(), [key]: value });
            syncSettings();
        });
    }

    grid.addEventListener("click", clickGrid);
    grid.addEventListener("keydown", keyGrid);
    grid.addEventListener("pointerdown", startPointer);
    grid.addEventListener("pointermove", movePointer);
    grid.addEventListener("pointerup", finishPointer);
    grid.addEventListener("pointercancel", cancelPointer);
    grid.addEventListener("lostpointercapture", cancelPointer);
    new ResizeObserver(refresh).observe(grid);
    redraw();
    exportButton.disabled = false;
    return {
        refresh,
        begin,
        exportDeck,
        // Identifies when leaving Monitor requires a draft decision.
        get editing() { return Boolean(draft); },
        // Commits the draft or leaves it open when validation or storage fails.
        save,
        // Discards current changes before changing screens or decks.
        discard() { closeDraft("Draft discarded."); },
        // Updates Monitor after the workspace switches layouts.
        redraw,
        // Starts editing and places a chosen Library metric.
        addMetric(id, hours) {
            if (!draft) {
                begin();
            }
            picker.value = id;
            addWidget(hours);
        },
        // Refreshes metric options and placeholders when the authenticated catalog changes.
        setMetrics(next) {
            if (JSON.stringify(available) !== JSON.stringify(next)) {
                if (gesture) {
                    cancelPointer({ pointerId: gesture.pointerId });
                }

                available = next;
                redraw();
            }
        },
        // Returns the widgets and ranges currently on screen.
        visibleWidgets() {
            return (draft?.current ?? workspace.activeDeck).widgets;
        }
    };

    // Creates a draft from the active saved layout.
    function begin() {
        draft = createDeckDraft(workspace.activeDeck);
        redraw();
        name.focus();
        announce("Drag a widget or use its arrow keys. Use the corner handle to resize.");
    }

    // Announces editor feedback without affecting the selected widget.
    function announce(message) {
        if (status.textContent !== message) {
            status.textContent = message;
        }
    }

    // Finds the current definition, allowing missing metrics to retain their rectangles.
    function definition(id) {
        return available.find(metric => metric.id === id);
    }

    // Finds the widget selected within the current draft.
    function selectedWidget() {
        return draft?.current.widgets.find(widget => widget.id === selectedId);
    }

    // Synchronizes editor controls with the current selection.
    function syncSettings() {
        const widget = selectedWidget();
        settings.hidden = !widget;
        if (!widget) {
            return;
        }

        element("#widget-label").textContent = definition(widget.metricId)?.name ?? widget.metricId;
        width.value = widget.width;
        height.value = widget.height;
        chart.value = widget.chart;
        hours.value = widget.hours;
        accent.value = widget.accent;
    }

    // Rebuilds the grid after a layout change and restores focus to a surviving tile.
    function redraw() {
        const activeWidget = document.activeElement?.closest("[data-widget]")?.dataset.widget;
        const activeResize = document.activeElement?.classList.contains("resize-widget");
        const layout = draft?.current ?? workspace.activeDeck;
        const editing = Boolean(draft);
        element("h1").textContent = workspace.activeDeck.name;
        grid.setAttribute("aria-label", `${layout.name} widgets`);
        const occupied = layout.widgets.reduce((count, item) => count + item.width * item.height, 0);
        element("#deck-coverage").textContent = `${occupied} / ${columns * rows} cells`;
        edit.disabled = editing;
        editor.hidden = !editing;
        grid.classList.toggle("editing", editing);
        if (editing) {
            const previousMetric = picker.value;
            picker.replaceChildren(...available.map(metric => new Option(metric.name, metric.id)));
            if (definition(previousMetric)) {
                picker.value = previousMetric;
            }
            name.value = layout.name;
            undo.disabled = !draft.canUndo;
        }

        tiles = layout.widgets.map(widget => {
            const view = createWidget(template, widget, definition(widget.metricId), editing, read);
            position(view.tile, widget);
            return view;
        });
        grid.replaceChildren(...tiles.map(view => view.tile), preview);
        if (editing) {
            for (let row = 0; row < rows; row++) {
                for (let column = 0; column < columns; column++) {
                    const cell = { column, row, width: 1, height: 1 };
                    if (!canPlace(layout.widgets, cell)) {
                        continue;
                    }

                    const button = document.createElement("button");
                    button.type = "button";
                    button.className = "empty-cell";
                    button.dataset.cell = `${column},${row}`;
                    button.textContent = "+";
                    button.setAttribute("aria-label", `Add at column ${column + 1}, row ${row + 1}`);
                    button.setAttribute("aria-pressed", String(anchor?.column === column && anchor?.row === row));
                    position(button, cell);
                    grid.append(button);
                }
            }

            selectWidget(selectedId);
            const view = tiles.find(item => item.tile.dataset.widget === activeWidget);
            view?.tile.querySelector(activeResize ? ".resize-widget" : ".tile-select").focus({ preventScroll: true });
        }

        refresh();
    }

    // Paints observations at the current grid size.
    function refresh() {
        for (const view of tiles) {
            view.render();
        }
    }

    // Records a single undoable change and updates the editor.
    function apply(layout) {
        if (draft.apply(layout)) {
            redraw();
        }
    }

    // Updates one widget with the same collision rule for inputs, keyboard and pointer.
    function updateWidget(widget) {
        if (!canPlace(draft.current.widgets, widget)) {
            announce("That size or position exceeds the deck or overlaps another widget.");
            return;
        }

        apply({ ...draft.current, widgets: draft.current.widgets.map(item => item.id === widget.id ? widget : item) });
        announce(`Column ${widget.column + 1}, row ${widget.row + 1}, ${widget.width} × ${widget.height}.`);
    }

    // Highlights one widget and displays its independent settings.
    function selectWidget(id) {
        selectedId = id;
        for (const { tile } of tiles) {
            const selected = tile.dataset.widget === id;
            tile.classList.toggle("selected", selected);
            tile.querySelector(".tile-select").setAttribute("aria-pressed", String(selected));
        }
        syncSettings();
    }

    // Adds another view of the chosen metric, keeping the anchor if placement fails.
    function addWidget(hours = 1) {
        const metric = definition(picker.value);
        if (!metric) {
            return;
        }
        const rectangle = findPlacement(draft.current.widgets, metric.supportedSizes, anchor);
        if (!rectangle) {
            announce(anchor ? "Nothing fits at this cell. Choose another cell or free space." :
                "No room for this metric. Move, shrink or remove a widget to free space.");
            return;
        }

        const widget = { ...rectangle, id: crypto.randomUUID(), metricId: metric.id,
            chart: metric.defaultChart, hours, accent: accents.includes(metric.accent) ? metric.accent : "mint" };
        anchor = undefined;
        selectedId = widget.id;
        apply({ ...draft.current, widgets: [...draft.current.widgets, widget] });
        announce(`${metric.name} added at column ${widget.column + 1}, row ${widget.row + 1}.`);
        chart.focus();
    }

    // Enters anchored placement or selects a widget from the grid.
    function clickGrid(event) {
        if (!draft) {
            const tile = event.target.closest("[data-widget]");
            const widget = workspace.activeDeck.widgets.find(item => item.id === tile?.dataset.widget);
            if (widget) {
                inspect(widget.metricId, widget.hours);
            }
            return;
        }

        const empty = event.target.closest("[data-cell]");
        const tile = event.target.closest("[data-widget]");
        if (empty) {
            const [column, row] = empty.dataset.cell.split(",").map(Number);
            anchor = anchor?.column === column && anchor?.row === row ? undefined : { column, row };
            redraw();
            picker.focus();
            announce(anchor ? `Adding at column ${column + 1}, row ${row + 1}.` : "Adding at the first available cell.");
            pick(Boolean(anchor));
        } else if (tile) {
            selectWidget(tile.dataset.widget);
            if (event.target.closest(".resize-widget")) {
                width.focus();
            }
        }
    }

    // Moves with arrows on a widget name, or resizes with arrows on its corner.
    function keyGrid(event) {
        const tile = event.target.closest("[data-widget]");
        if (!draft && tile && (event.key === "Enter" || event.key === " ")) {
            event.preventDefault();
            clickGrid(event);
            return;
        }
        const direction = directions[event.key];
        if (!draft || !tile || !direction || gesture) {
            return;
        }

        event.preventDefault();
        selectWidget(tile.dataset.widget);
        const [x, y] = direction;
        const resizing = event.target.classList.contains("resize-widget");
        updateWidget(snapRectangle(selectedWidget(), { x, y }, { x: 1, y: 1 }, resizing));
    }

    // Remembers the original rectangle so pointer moves only change the preview.
    function startPointer(event) {
        const tile = event.target.closest("[data-widget]");
        if (!draft || !tile || event.button !== 0 || !event.isPrimary || gesture) {
            return;
        }

        selectWidget(tile.dataset.widget);
        const resizing = Boolean(event.target.closest(".resize-widget"));
        event.preventDefault();
        tile.querySelector(resizing ? ".resize-widget" : ".tile-select").focus({ preventScroll: true });
        const bounds = grid.getBoundingClientRect();
        const gap = parseFloat(getComputedStyle(grid).columnGap);
        gesture = {
            pointerId: event.pointerId, rectangle: selectedWidget(), resizing,
            x: event.clientX, y: event.clientY,
            steps: {
                x: (bounds.width + gap * bounds.width / grid.clientWidth) / columns,
                y: (bounds.height + gap * bounds.height / grid.clientHeight) / rows
            }
        };
        grid.setPointerCapture(event.pointerId);
    }

    // Shows a clamped, snapped proposal and explains whether it fits.
    function movePointer(event) {
        if (gesture?.pointerId !== event.pointerId) {
            return;
        }

        const distance = { x: event.clientX - gesture.x, y: event.clientY - gesture.y };
        if (!gesture.proposal && Math.hypot(distance.x, distance.y) < 4) {
            return;
        }

        const proposal = snapRectangle(gesture.rectangle, distance, gesture.steps, gesture.resizing);
        gesture.proposal = proposal;
        const fits = canPlace(draft.current.widgets, proposal);
        position(preview, proposal);
        preview.hidden = false;
        preview.classList.toggle("collision", !fits);
        announce(fits ? `Fits at column ${proposal.column + 1}, row ${proposal.row + 1}, ${proposal.width} × ${proposal.height}.`
            : "That rectangle overlaps another widget.");
    }

    // Commits the final valid rectangle only on release.
    function finishPointer(event) {
        if (gesture?.pointerId !== event.pointerId) {
            return;
        }

        movePointer(event);
        const proposal = gesture.proposal;
        gesture = undefined;
        preview.hidden = true;
        if (proposal) {
            updateWidget(proposal);
        }
    }

    // Clears a canceled gesture without changing the saved or draft rectangle.
    function cancelPointer(event) {
        if (gesture?.pointerId === event.pointerId) {
            gesture = undefined;
            preview.hidden = true;
            announce("Move or resize canceled.");
        }
    }

    // Commits the named draft only after storage succeeds.
    function save() {
        const layout = { ...draft.current, name: name.value.trim() };
        if (!layout.name) {
            name.value = "";
            name.reportValidity();
            return false;
        }

        try {
            workspace.saveDeck(layout);
        } catch (error) {
            announce(error.message);
            return false;
        }

        closeDraft(`${layout.name} saved on this browser.`);
        return true;
    }

    // Returns to the saved deck and restores focus to its edit action.
    function closeDraft(message) {
        draft = gesture = selectedId = anchor = undefined;
        preview.hidden = true;
        redraw();
        announce(message);
        edit.focus();
    }

    // Downloads the last saved layout as versioned JSON.
    function exportDeck() {
        const url = URL.createObjectURL(new Blob([encodeDeck(workspace.activeDeck)], { type: "application/json" }));
        const link = document.createElement("a");
        link.href = url;
        link.download = "relay-deck.json";
        link.click();
        setTimeout(() => URL.revokeObjectURL(url), 1000);
    }
}

/// Places an element on the one-based CSS grid using the stored zero-based rectangle.
function position(element, { column, row, width, height }) {
    element.style.gridColumnStart = column + 1;
    element.style.gridColumnEnd = `span ${width}`;
    element.style.gridRowStart = row + 1;
    element.style.gridRowEnd = `span ${height}`;
}
