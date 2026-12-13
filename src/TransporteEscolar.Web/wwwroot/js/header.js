(function () {
    "use strict";

    // Cargar polyfill de Popover API solo si el navegador no lo soporta nativamente
    if (!Object.hasOwn(HTMLElement.prototype, "popover")) {
        var polyfill = document.createElement("script");
        polyfill.src = "https://unpkg.com/@oddbird/popover-polyfill@latest/dist/popover.min.js";
        polyfill.defer = true;
        document.head.appendChild(polyfill);
    }

    document.addEventListener("DOMContentLoaded", function () {
        var header = document.querySelector("[data-site-header]");
        if (!header) return;

        var inner = header.querySelector("[data-header-inner]");
        var menu = header.querySelector("[data-site-menu]");
        var menuTrigger = header.querySelector("[data-menu-trigger]");
        var userTrigger = header.querySelector("[data-user-trigger]");
        var userPanel = header.querySelector("[data-user-panel]");

        var isWide = false;
        var lastCollapsedWidth = 0;

        function measureNavigation() {
            if (!inner || !menu) return;

            var wasOpen = false;
            try {
                wasOpen = !isWide && menu.matches(":popover-open");
            } catch (_) {
                wasOpen = false;
            }

            header.classList.add("is-measuring");
            header.classList.add("is-wide");
            menu.removeAttribute("popover");

            var fitsInline = inner.scrollWidth <= inner.clientWidth;

            if (fitsInline) {
                isWide = true;
                if (menuTrigger) menuTrigger.setAttribute("aria-expanded", "false");
            } else {
                isWide = false;
                lastCollapsedWidth = header.getBoundingClientRect().width;
                header.classList.remove("is-wide");
                menu.setAttribute("popover", "auto");
                if (wasOpen && typeof menu.showPopover === "function") {
                    try {
                        menu.showPopover();
                    } catch (_) {
                        // Ignorar si ya está abierto o sin polyfill listo
                    }
                }
            }

            requestAnimationFrame(function () {
                header.classList.remove("is-measuring");
            });
        }

        if (menu && menuTrigger) {
            menu.addEventListener("toggle", function (event) {
                menuTrigger.setAttribute("aria-expanded", String(event.newState === "open"));
            });
        }

        if (inner && menu && typeof ResizeObserver === "function") {
            var ro = new ResizeObserver(function () {
                var currentWidth = header.getBoundingClientRect().width;
                if (isWide || currentWidth > lastCollapsedWidth) {
                    measureNavigation();
                }
            });
            ro.observe(header);
            ro.observe(menu);
            measureNavigation();
        } else if (inner && menu) {
            measureNavigation();
        }

        // Posicionamiento fallback del panel de cuenta cuando falta CSS Anchor Positioning (position-area)
        function positionUserPanelFallback() {
            if (!userTrigger || !userPanel) return;
            var triggerRect = userTrigger.getBoundingClientRect();
            var panelRect = userPanel.getBoundingClientRect();
            var margin = 8;

            var top = triggerRect.bottom + margin;
            if (top + panelRect.height > window.innerHeight - margin) {
                top = Math.max(margin, triggerRect.top - panelRect.height - margin);
            }

            var left = triggerRect.right - panelRect.width;
            left = Math.max(margin, Math.min(left, window.innerWidth - panelRect.width - margin));

            userPanel.style.top = top + "px";
            userPanel.style.left = left + "px";
        }

        if (userPanel && userTrigger) {
            userPanel.addEventListener("toggle", function (event) {
                var abierto = event.newState === "open";
                userTrigger.setAttribute("aria-expanded", String(abierto));
                if (abierto && !CSS.supports("position-area", "block-end")) {
                    positionUserPanelFallback();
                }
            });
        }

        // Elevación sutil al desplazarse por la página
        function syncScrollState() {
            header.classList.toggle("is-scrolled", window.scrollY > 8);
        }

        window.addEventListener("scroll", syncScrollState, { passive: true });
        syncScrollState();
    });
})();
