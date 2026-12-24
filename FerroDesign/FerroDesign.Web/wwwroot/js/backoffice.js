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
    // Pressing Save twice sends the form once. Coming back to the page with the browser's button allows it again.
    let sent = false;
    form.addEventListener("submit", (event) => {
        if (sent) event.preventDefault();
        sent = true;
    });
    window.addEventListener("pageshow", () => { sent = false; });
    // Any form that is really sent, including the delete button's, leaves on purpose.
    document.addEventListener("submit", (event) => {
        if (!event.defaultPrevented) unsaved = false;
    });
    window.addEventListener("beforeunload", (event) => {
        if (unsaved) event.preventDefault();
    });
});

// Lists that are arranged by dragging or with the arrow buttons. Every move is saved straight away.
document.querySelectorAll("[data-reorder]").forEach((list) => {
    const form = document.querySelector("[data-reorder-form]");
    const status = document.querySelector("[data-reorder-status]");
    let dragged = null;
    let before = "";
    let saving = Promise.resolve();

    const items = () => [...list.children].map((item) => item.dataset.id);

    const send = async () => {
        const body = new FormData(form);
        items().forEach((id) => body.append("ids", id));
        status.textContent = "Αποθήκευση σειράς…";
        try {
            const response = await fetch(form.action, { method: "POST", body, redirect: "manual" });
            if (response.status !== 204) throw new Error(`Status ${response.status}`);
            status.textContent = "Η σειρά αποθηκεύτηκε.";
        } catch {
            status.textContent = "Η σειρά δεν αποθηκεύτηκε. Ανανεώστε τη σελίδα και δοκιμάστε ξανά.";
        }
    };
    // One after the other, so the last arrangement is the one that stays.
    const save = () => { saving = saving.then(send); };

    list.addEventListener("click", (event) => {
        const button = event.target.closest("[data-move]");
        if (!button) return;
        const item = button.closest("[data-id]");
        if (button.dataset.move === "up" && item.previousElementSibling) item.previousElementSibling.before(item);
        else if (button.dataset.move === "down" && item.nextElementSibling) item.nextElementSibling.after(item);
        else return;
        // At either end one of the arrows is hidden, so the other one keeps the focus.
        (getComputedStyle(button).visibility === "hidden" ? item.querySelector(`[data-move]:not([data-move=${button.dataset.move}])`) : button).focus();
        save();
    });

    [...list.children].forEach((item) => { item.draggable = true; });
    list.addEventListener("dragstart", (event) => {
        dragged = event.target.closest("[data-id]");
        before = items().join();
        event.dataTransfer.effectAllowed = "move";
        dragged.classList.add("is-dragged");
    });
    list.addEventListener("dragover", (event) => {
        if (!dragged) return;
        event.preventDefault();
        const over = event.target.closest("[data-id]");
        if (!over || over === dragged) return;
        const { top, height } = over.getBoundingClientRect();
        if (event.clientY < top + height / 2) over.before(dragged);
        else over.after(dragged);
    });
    list.addEventListener("drop", (event) => event.preventDefault());
    list.addEventListener("dragend", () => {
        dragged.classList.remove("is-dragged");
        dragged = null;
        if (items().join() !== before) save();
    });
});

// Tells about a file that is too large before it is sent.
document.querySelectorAll("input[type=file][data-max-bytes]").forEach((input) =>
    input.addEventListener("change", () => {
        const tooLarge = [...input.files].some((file) => file.size > Number(input.dataset.maxBytes));
        input.setCustomValidity(tooLarge ? "Το αρχείο ξεπερνά τα 20 MB." : "");
        input.reportValidity();
    })
);

// Filters apply as soon as they are chosen.
document.querySelectorAll("select[data-autosubmit]").forEach((select) =>
    select.addEventListener("change", () => select.form.requestSubmit())
);

// The type list only offers the types of the chosen category.
document.querySelectorAll("select[data-type-list]").forEach((category) => {
    const types = document.getElementById(category.dataset.typeList);
    const groups = [...types.querySelectorAll("optgroup")];
    const show = () => {
        // Removed rather than hidden: Safari shows hidden options anyway.
        groups.forEach((group) => {
            if (group.dataset.category === category.value) types.append(group);
            else group.remove();
        });
    };
    category.addEventListener("change", () => {
        show();
        types.value = "";
    });
    show();
});
