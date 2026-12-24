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

// True while product photos are being sent. Leaving the page then would lose the ones still waiting.
let uploading = false;

// Asks before leaving a form with unsaved changes. A form that came back with errors counts as changed.
document.querySelectorAll("form[data-unsaved]").forEach((form) => {
    let unsaved = form.dataset.unsaved === "changed";
    // Product photos are saved the moment they are chosen.
    const mark = (event) => { if (!event.target.matches("[data-photo-files]")) unsaved = true; };
    form.addEventListener("input", mark);
    form.addEventListener("change", mark);
    // Pressing Save twice sends the form once. Coming back to the page with the browser's button allows it again.
    let sent = false;
    form.addEventListener("submit", (event) => {
        if (uploading) {
            event.preventDefault();
            window.alert("Οι φωτογραφίες ανεβαίνουν ακόμη. Περιμένετε να τελειώσουν και πατήστε ξανά «Αποθήκευση».");
            return;
        }
        if (sent) event.preventDefault();
        sent = true;
    });
    window.addEventListener("pageshow", () => { sent = false; });
    // Saving and a confirmed delete leave on purpose. Signing out does not save, so it asks.
    document.addEventListener("submit", (event) => {
        if (!event.defaultPrevented && (event.target === form || event.target.matches("[data-confirm]"))) unsaved = false;
    });
    window.addEventListener("beforeunload", (event) => {
        if (unsaved || uploading) event.preventDefault();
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
        const { left, top, width, height } = over.getBoundingClientRect();
        const isBefore = list.dataset.reorder === "across" ? event.clientX < left + width / 2 : event.clientY < top + height / 2;
        if (isBefore) over.before(dragged);
        else over.after(dragged);
    });
    list.addEventListener("drop", (event) => event.preventDefault());
    list.addEventListener("dragend", () => {
        dragged.classList.remove("is-dragged");
        dragged = null;
        if (items().join() !== before) save();
    });
});

// Photos of a product: added one after the other and removed straight away, without the Save button.
document.querySelectorAll("[data-photos]").forEach((list) => {
    const input = document.querySelector("[data-photo-files]");
    const progress = document.querySelector("[data-photo-progress]");
    const status = document.querySelector("[data-reorder-status]");
    const template = document.querySelector("[data-photo-template]");
    const token = document.querySelector("[data-reorder-form] [name=__RequestVerificationToken]").value;
    const failed = "Κάτι πήγε στραβά. Ανανεώστε τη σελίδα και δοκιμάστε ξανά.";

    // XMLHttpRequest because fetch cannot tell how much of an upload has been sent.
    const post = (url, fields, onProgress) => new Promise((resolve) => {
        const body = new FormData();
        body.append("__RequestVerificationToken", token);
        Object.entries(fields).forEach(([name, value]) => body.append(name, value));
        const request = new XMLHttpRequest();
        request.open("POST", url);
        request.upload.addEventListener("progress", (event) => onProgress?.(event.loaded / event.total));
        request.addEventListener("loadend", () => {
            let answer = null;
            try { answer = JSON.parse(request.responseText); } catch { /* no answer, or a page such as the login */ }
            const ok = request.status === 204 || (request.status === 200 && answer !== null);
            resolve({ answer, error: ok ? null : answer?.error ?? failed });
        });
        request.send(body);
    });

    const say = (lines) => status.replaceChildren(...lines.map((line) => {
        const paragraph = document.createElement("p");
        paragraph.textContent = line;
        return paragraph;
    }));

    input.addEventListener("change", async () => {
        const files = [...input.files];
        const errors = [];
        input.disabled = true;
        uploading = true;
        progress.hidden = false;
        for (const [index, file] of files.entries()) {
            say([`Ανέβασμα ${index + 1} από ${files.length}…`, ...errors]);
            progress.value = 0;
            const { answer, error } = file.size > Number(input.dataset.maxBytes)
                ? { error: "Το αρχείο ξεπερνά τα 20 MB." }
                : await post(input.dataset.add, { photo: file }, (part) => { progress.value = part; });
            if (error) {
                errors.push(`${file.name}: ${error}`);
                continue;
            }
            list.insertAdjacentHTML("beforeend", template.innerHTML.replaceAll("__id__", answer.id).replaceAll("__src__", answer.src));
            list.lastElementChild.draggable = true;
        }
        const added = files.length - errors.length;
        say([...(added > 0 ? [added === 1 ? "Προστέθηκε 1 φωτογραφία." : `Προστέθηκαν ${added} φωτογραφίες.`] : []), ...errors]);
        progress.hidden = true;
        uploading = false;
        input.disabled = false;
        input.value = "";
    });

    list.addEventListener("click", async (event) => {
        const button = event.target.closest("[data-photo-remove]");
        if (!button || !window.confirm("Να αφαιρεθεί η φωτογραφία; Δεν αναιρείται.")) return;
        const item = button.closest("[data-id]");
        button.disabled = true;
        const { error } = await post(input.dataset.remove, { photoId: item.dataset.id });
        button.disabled = false;
        say([error ?? "Η φωτογραφία αφαιρέθηκε."]);
        if (error) return;
        item.remove();
        input.focus();
    });
});

// Tells about a file that is too large before it is sent.
document.querySelectorAll("input[type=file][data-max-bytes]:not([data-photo-files])").forEach((input) =>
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
