// Holds Relay's grid and draft rules.

/// Checks deck bounds and collisions.
export function canPlace() { throw new Error("Placement is not implemented"); }

/// Searches for an allowed rectangle.
export function findPlacement() { throw new Error("Placement search is not implemented"); }

/// Converts pointer distance to deck cells.
export function snapRectangle() { throw new Error("Snapping is not implemented"); }

/// Opens an undoable edit draft.
export function createDeckDraft() { throw new Error("Drafts are not implemented"); }

/// Serializes a versioned layout.
export function encodeDeck() { throw new Error("Layout export is not implemented"); }

/// Opens a validated layout.
export function decodeDeck() { throw new Error("Layout loading is not implemented"); }
