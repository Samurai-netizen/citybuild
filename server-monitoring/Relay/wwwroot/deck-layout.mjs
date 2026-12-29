// Keeps Relay's geometry and undo history in grid cells.

export const columns = 8;
export const rows = 10;
export const accents = ["mint", "blue", "amber", "coral", "violet"];
export const charts = ["line", "bars", "value"];
export const historyHours = [1, 24, 720];

const placementOrder = [{ width: 2, height: 2 }, { width: 2, height: 1 }, { width: 1, height: 1 }];

/// Checks deck bounds and collisions, exempting the widget being moved or resized.
export function canPlace(widgets, rectangle) {
    const { id, column, row, width, height } = rectangle;
    return [column, row, width, height].every(Number.isInteger)
        && column >= 0 && row >= 0 && width > 0 && height > 0
        && column + width <= columns && row + height <= rows
        && !widgets.some(widget => (id === undefined || widget.id !== id)
            && column < widget.column + widget.width && column + width > widget.column
            && row < widget.row + widget.height && row + height > widget.row);
}

/// Tries preferred sizes at the clicked cell or scans across rows for each size.
export function findPlacement(widgets, sizes, anchor) {
    for (const size of placementOrder) {
        if (!sizes.some(item => item.width === size.width && item.height === size.height)) {
            continue;
        }

        for (let index = 0; index < (anchor ? 1 : columns * rows); index++) {
            const position = anchor ?? { column: index % columns, row: Math.floor(index / columns) };
            const rectangle = { ...position, ...size };
            if (canPlace(widgets, rectangle)) {
                return rectangle;
            }
        }
    }
}

/// Rounds pointer distance to cell steps, clamping movement or southeast resizing to the grid.
export function snapRectangle(rectangle, distance, steps, resizing) {
    const dx = Math.round(distance.x / steps.x);
    const dy = Math.round(distance.y / steps.y);
    if (resizing) {
        return {
            ...rectangle,
            width: clamp(rectangle.width + dx, 1, columns - rectangle.column),
            height: clamp(rectangle.height + dy, 1, rows - rectangle.row)
        };
    }

    return {
        ...rectangle,
        column: clamp(rectangle.column + dx, 0, columns - rectangle.width),
        row: clamp(rectangle.row + dy, 0, rows - rectangle.height)
    };
}

/// Keeps an integer inside its inclusive grid limits.
function clamp(value, min, max) {
    return Math.max(min, Math.min(max, value));
}

/// Opens a draft with snapshots for undo and a separate committed layout for cancel.
export function createDeckDraft(saved) {
    let current = saved;
    const history = [];
    return {
        get current() { return current; },
        get canUndo() { return history.length > 0; },
        // Rejects invalid and unchanged proposals without adding an undo entry.
        apply(next) {
            if (!validDeck(next) || encodeDeck(next) === encodeDeck(current)) {
                return false;
            }

            history.push(current);
            current = next;
            return true;
        },
        // Restores the preceding snapshot if one exists.
        undo() {
            current = history.pop() ?? current;
        },
        // Restores the original saved layout and clears the undo history.
        cancel() {
            current = saved;
            history.length = 0;
        }
    };
}

/// Exports an explicit allowlist of layout fields without session or metric data.
export function encodeDeck({ name, widgets }) {
    return JSON.stringify({
        version: 1,
        name,
        widgets: widgets.map(({ id, metricId, column, row, width, height, chart, hours, accent }) =>
            ({ id, metricId, column, row, width, height, chart, hours, accent }))
    }, null, 2);
}

/// Loads version 1 only when all widgets, settings and rectangles are valid.
export function decodeDeck(json) {
    try {
        const deck = JSON.parse(json);
        if (deck?.version === 1 && validDeck(deck)) {
            return { name: deck.name, widgets: deck.widgets };
        }
    } catch {
        // A corrupt saved value is handled like an unsupported schema.
    }
}

/// Checks names, stable widget IDs and all geometry as a single layout.
function validDeck(deck) {
    if (typeof deck.name !== "string" || !deck.name.trim() || deck.name.length > 64
        || !Array.isArray(deck.widgets) || deck.widgets.length > columns * rows) {
        return false;
    }

    const placed = [];
    const ids = new Set();
    for (const widget of deck.widgets) {
        if (!widget || typeof widget.id !== "string" || !widget.id || ids.has(widget.id)
            || typeof widget.metricId !== "string" || !widget.metricId
            || !charts.includes(widget.chart) || !historyHours.includes(widget.hours) || !accents.includes(widget.accent)
            || !canPlace(placed, widget)) {
            return false;
        }

        ids.add(widget.id);
        placed.push(widget);
    }

    return true;
}
