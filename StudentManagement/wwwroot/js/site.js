// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.

(() => {
    const sidebar = document.getElementById("appSidebar");
    const toggleButton = document.querySelector("[data-sidebar-toggle]");
    const backdrop = document.querySelector("[data-sidebar-close]");

    if (!sidebar || !toggleButton || !backdrop) {
        return;
    }

    const mobileNavigation = window.matchMedia("(max-width: 700px)");

    const setOpen = (isOpen, restoreFocus = false) => {
        sidebar.classList.toggle("is-open", isOpen);
        backdrop.classList.toggle("is-visible", isOpen);
        backdrop.hidden = !isOpen;
        sidebar.inert = mobileNavigation.matches && !isOpen;
        document.body.classList.toggle("sidebar-open", isOpen);
        toggleButton.setAttribute("aria-expanded", String(isOpen));
        toggleButton.setAttribute("aria-label", isOpen ? "Close navigation" : "Open navigation");

        if (isOpen) {
            sidebar.querySelector(".sidebar-link")?.focus();
        } else if (restoreFocus && mobileNavigation.matches) {
            toggleButton.focus();
        }
    };

    const syncNavigationMode = () => {
        document.body.classList.toggle("app-navigation-ready", mobileNavigation.matches);
        setOpen(false);
    };

    toggleButton.addEventListener("click", () => {
        setOpen(!sidebar.classList.contains("is-open"));
    });
    backdrop.addEventListener("click", () => setOpen(false, true));

    sidebar.querySelectorAll("a[href]").forEach(link => {
        link.addEventListener("click", () => setOpen(false));
    });

    document.addEventListener("keydown", event => {
        if (!mobileNavigation.matches || !sidebar.classList.contains("is-open")) {
            return;
        }

        if (event.key === "Escape") {
            event.preventDefault();
            setOpen(false, true);
            return;
        }

        if (event.key === "Tab") {
            const focusableElements = Array.from(
                sidebar.querySelectorAll("a[href], button:not([disabled])"));
            const firstElement = focusableElements[0];
            const lastElement = focusableElements[focusableElements.length - 1];

            if (event.shiftKey && (document.activeElement === firstElement || !sidebar.contains(document.activeElement))) {
                event.preventDefault();
                lastElement?.focus();
            } else if (!event.shiftKey &&
                (document.activeElement === lastElement || !sidebar.contains(document.activeElement))) {
                event.preventDefault();
                firstElement?.focus();
            }
        }
    });

    mobileNavigation.addEventListener("change", syncNavigationMode);
    syncNavigationMode();
})();
