// Burger menu: a native <dialog>, so Esc closes it and focus stays inside while open.
(() => {
    const menu = document.getElementById("site-menu");
    if (!menu) return;

    const openers = document.querySelectorAll("[data-menu-open]");
    const setExpanded = (value) => openers.forEach((b) => b.setAttribute("aria-expanded", String(value)));

    openers.forEach((button) =>
        button.addEventListener("click", () => {
            menu.showModal();
            document.documentElement.classList.add("menu-open");
            setExpanded(true);
        })
    );

    menu.querySelectorAll("[data-menu-close]").forEach((button) =>
        button.addEventListener("click", () => menu.close())
    );

    menu.addEventListener("close", () => {
        document.documentElement.classList.remove("menu-open");
        setExpanded(false);
    });

    // Desktop: hovering a category shows its photo on the right, or its name when it has none.
    const image = menu.querySelector("[data-menu-preview-image]");
    const caption = menu.querySelector("[data-menu-preview-caption]");
    const showPreview = (item) => {
        const { photo, name } = item.dataset;
        const preview = document.createElement(photo ? "img" : "div");
        preview.className = photo ? "photo" : "placeholder";
        if (photo) {
            preview.alt = "";
            preview.src = photo;
        } else {
            preview.textContent = name;
        }
        image.replaceChildren(preview);
    };
    menu.querySelectorAll(".menu__item").forEach((item) => {
        const show = () => {
            if (image) showPreview(item);
            if (caption) caption.textContent = item.dataset.caption;
        };
        item.addEventListener("mouseenter", show);
        item.addEventListener("focus", show);
    });
})();

// Product page tabs (Description, Specifications, Care & delivery).
document.querySelectorAll("[data-tabs]").forEach((tabs) => {
    const buttons = tabs.querySelectorAll("[role=tab]");
    buttons.forEach((button) =>
        button.addEventListener("click", () => {
            buttons.forEach((b) => {
                const selected = b === button;
                b.setAttribute("aria-selected", String(selected));
                document.getElementById(b.getAttribute("aria-controls")).hidden = !selected;
            });
        })
    );
});

// Product photo gallery: a thumbnail shows its photo in the main image.
document.querySelectorAll("[data-gallery]").forEach((gallery) => {
    const main = gallery.querySelector("[data-gallery-main]");
    const thumbs = gallery.querySelectorAll(".gallery__thumb[data-src]");
    thumbs.forEach((thumb) =>
        thumb.addEventListener("click", () => {
            main.src = thumb.dataset.src;
            main.alt = thumb.dataset.alt;
            thumbs.forEach((t) => {
                t.classList.toggle("is-selected", t === thumb);
                t.setAttribute("aria-pressed", String(t === thumb));
            });
        })
    );
});

// "Order by email" keeps the chosen options in the email it opens.
document.querySelectorAll("[data-order-email]").forEach((link) => {
    const form = link.closest("form");
    form.addEventListener("change", () => {
        const options = [...form.querySelectorAll("fieldset")].map((group) => {
            const checked = group.querySelector("input:checked");
            const label = checked ? form.querySelector(`label[for="${checked.id}"]`) : null;
            return `${group.querySelector("legend strong").textContent}: ${label ? label.textContent.trim() : ""}`;
        });
        const body = [link.dataset.intro, ...options, "", link.dataset.fields].join("\n");
        link.href = `mailto:${link.dataset.to}?subject=${encodeURIComponent(link.dataset.subject)}&body=${encodeURIComponent(body)}`;
    });
});

// Sort dropdown submits its form straight away.
document.querySelectorAll("[data-autosubmit]").forEach((select) =>
    select.addEventListener("change", () => select.form.submit())
);
