// Owns shared deck definitions and browser-local workspace preferences.
import { decodeDeck, encodeDeck } from "./deck-layout.mjs";
import { starterDeck, gameDeck } from "./starter-deck.mjs";

const key = "relay.workspace";
export const defaultProfiles = [
    { id: "local", name: "CityBuilder VPS", origin: "" },
    { id: "demo", name: "Sample data", origin: "" }
];

/// Opens the workspace and migrates a deck saved before the workspace existed.
export function openWorkspace(storage) {
    let state;
    let warning = "";
    let prior;
    try {
        const raw = storage.getItem(key);
        if (raw !== null) {
            const parsed = JSON.parse(raw);
            if (parsed.version !== 1 || !parsed.decks?.[parsed.activeId]
                || Object.values(parsed.decks).some(deck => !decodeDeck(encodeDeck(deck)))) {
                throw new Error("Invalid saved workspace");
            }
            state = parsed;
        } else {
            const legacy = storage.getItem("relay.deck");
            prior = legacy === null ? undefined : decodeDeck(legacy);
            if (legacy !== null && !prior) {
                warning = "The previous deck could not be opened.";
            }
        }
    } catch {
        warning = "Saved workspace could not be opened.";
    }
    state ??= {
        version: 1, activeId: "operations",
        decks: prior ? { operations: prior } : { operations: starterDeck, game: gameDeck },
        profiles: defaultProfiles, profileId: "local", favorites: {}, contrast: false, larger: false
    };

    return {
        warning,
        get state() { return state; },
        get activeId() { return state.activeId; },
        get activeDeck() { return state.decks[state.activeId]; },
        // Persists an updated workspace before changing the displayed state.
        update(changes) {
            commit({ ...state, ...changes });
        },
        // Opens a saved deck by stable ID.
        selectDeck(id) {
            if (Object.hasOwn(state.decks, id)) {
                commit({ ...state, activeId: id });
            }
        },
        // Adds a blank deck or an independent copy of a layout.
        addDeck(name, widgets = []) {
            const id = crypto.randomUUID();
            commit({ ...state, activeId: id,
                decks: { ...state.decks, [id]: { name: uniqueName(name), widgets } } });
        },
        // Saves changes to the active deck after validating its name.
        saveDeck(deck) {
            const id = state.activeId;
            commit({ ...state, decks: { ...state.decks, [id]: { ...deck, name: uniqueName(deck.name, id) } } });
        },
        // Renames a deck without switching the active layout.
        renameDeck(id, name) {
            if (Object.hasOwn(state.decks, id)) {
                commit({ ...state, decks: { ...state.decks,
                    [id]: { ...state.decks[id], name: uniqueName(name, id) } } });
            }
        },
        // Removes a deck but preserves at least one.
        removeDeck(id) {
            const decks = { ...state.decks };
            delete decks[id];
            const activeId = id === state.activeId ? Object.keys(decks)[0] : state.activeId;
            if (!activeId) {
                throw new Error("Keep at least one deck.");
            }
            commit({ ...state, decks, activeId });
        }
    };

    // Validates a deck name for this workspace.
    function uniqueName(value, id) {
        const name = value.trim();
        if (!name || name.length > 64 || Object.entries(state.decks)
            .some(([other, deck]) => other !== id && deck.name.toLowerCase() === name.toLowerCase())) {
            throw new Error("Use a unique deck name of 1–64 characters.");
        }
        return name;
    }

    // Retains the old state when browser storage fails.
    function commit(next) {
        try {
            storage.setItem(key, JSON.stringify(next));
        } catch {
            throw new Error("Browser storage is unavailable or full.");
        }
        state = next;
    }
}

/// Validates a bare HTTP origin for an existing local SSH forward.
export function profileOrigin(value) {
    const input = value.trim();
    if (!/^http:\/\/(?:127\.0\.0\.1|localhost):[0-9]+\/?$/.test(input)) {
        throw new Error("Enter a loopback HTTP address with its forwarded port.");
    }
    const url = new URL(input);
    return url.origin;
}

/// Applies the library category and case-insensitive search together.
export function filterMetrics(metrics, query, category, favorites) {
    const term = query.trim().toLowerCase();
    return metrics.filter(metric => metric.name.toLowerCase().includes(term) &&
        (category === "All" || (category === "Favorites" ? favorites.includes(metric.id) : metric.category === category)));
}
