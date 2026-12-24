// Rows that can be added, removed and moved. The order on screen is the order that gets saved.
document.querySelectorAll("[data-rows]").forEach((list) => {
    const body = list.querySelector("[data-rows-body]");
    const template = list.querySelector("template");
    let added = 0;

    const changed = () => body.dispatchEvent(new Event("change", { bubbles: true }));

    list.querySelector("[data-row-add]").addEventListener("click", () => {
        added += 1;
        body.insertAdjacentHTML("beforeend", template.innerHTML.replaceAll("__index__", `n${added}`));
        body.lastElementChild.querySelector("input:not([type=hidden])")?.focus();
        changed();
    });

    body.addEventListener("click", (event) => {
        const button = event.target.closest("button");
        const row = button?.closest("[data-row]");
        if (!row) return;

        if (button.hasAttribute("data-row-remove")) {
            const next = row.nextElementSibling ?? row.previousElementSibling;
            row.remove();
            (next?.querySelector("input:not([type=hidden])") ?? list.querySelector("[data-row-add]")).focus();
        } else if (button.hasAttribute("data-row-up")) {
            row.previousElementSibling?.before(row);
            button.focus();
        } else if (button.hasAttribute("data-row-down")) {
            row.nextElementSibling?.after(row);
            button.focus();
        } else {
            return;
        }
        changed();
    });
});

// Asks before a delete.
document.querySelectorAll("form[data-confirm]").forEach((form) =>
    form.addEventListener("submit", (event) => {
        if (!window.confirm(form.dataset.confirm)) event.preventDefault();
    })
);

// Asks before leaving a form with unsaved changes. A form that came back with errors counts as changed.
document.querySelectorAll("form[data-unsaved]").forEach((form) => {
    let unsaved = form.dataset.unsaved === "changed";
    const mark = () => { unsaved = true; };
    form.addEventListener("input", mark);
    form.addEventListener("change", mark);
    // Any form that is really sent, including the delete button's, leaves on purpose.
    document.addEventListener("submit", (event) => {
        if (!event.defaultPrevented) unsaved = false;
    });
    window.addEventListener("beforeunload", (event) => {
        if (unsaved) event.preventDefault();
    });
});
