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

    // Desktop: hovering a category shows its photo on the right.
    const image = menu.querySelector("[data-menu-preview-image]");
    const caption = menu.querySelector("[data-menu-preview-caption]");
    menu.querySelectorAll(".menu__item").forEach((item) => {
        const show = () => {
            if (image) image.textContent = item.dataset.photo;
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

// Quantity stepper.
document.querySelectorAll("[data-stepper]").forEach((stepper) => {
    const input = stepper.querySelector("input");
    stepper.querySelectorAll("[data-step]").forEach((button) =>
        button.addEventListener("click", () => {
            const next = Number(input.value || 1) + Number(button.dataset.step);
            input.value = Math.min(Math.max(next, Number(input.min) || 1), Number(input.max) || 99);
        })
    );
});

// Sort dropdown submits its form straight away.
document.querySelectorAll("[data-autosubmit]").forEach((select) =>
    select.addEventListener("change", () => select.form.submit())
);
