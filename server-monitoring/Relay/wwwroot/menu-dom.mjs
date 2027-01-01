// Creates menu controls using text-only DOM APIs.

/// Creates a button with its application action.
export function action(label, run) {
    const button = document.createElement("button");
    button.type = "button";
    button.textContent = label;
    button.addEventListener("click", run);
    return button;
}

/// Creates a labeled card with optional operator actions.
export function card(title, summary, actions = []) {
    const item = document.createElement("article");
    item.className = "menu-card";
    const heading = document.createElement("h2");
    const detail = document.createElement("p");
    const controls = document.createElement("div");
    controls.className = "deck-actions";
    heading.textContent = title;
    detail.textContent = summary;
    controls.append(...actions);
    item.append(heading, detail, controls);
    return item;
}

/// Replaces options and retains the current choice if it is still available.
export function fillSelect(select, metrics) {
    const value = select.value;
    select.replaceChildren(...metrics.map(metric => new Option(metric.name, metric.id)));
    if (metrics.some(metric => metric.id === value)) {
        select.value = value;
    }
}
