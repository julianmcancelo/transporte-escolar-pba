(function () {
    "use strict";

    document.addEventListener("DOMContentLoaded", function () {
        // Toast inicial tras redirección clásica (sin HTMX)
        var toastInit = document.getElementById("detalle-toast-inicial");
        if (toastInit && toastInit.dataset.toastInicial && window.TransporteToast) {
            window.TransporteToast.mostrar(toastInit.dataset.toastInicial);
        }

        // Navegación por teclado en solapas WCAG 2.2 (ArrowLeft / ArrowRight / Home / End)
        document.body.addEventListener("keydown", function (event) {
            var tab = event.target && event.target.closest ? event.target.closest('#detalle-tablist [role="tab"]') : null;
            if (!tab) return;

            var tablist = document.getElementById("detalle-tablist");
            if (!tablist) return;
            var tabs = Array.from(tablist.querySelectorAll('[role="tab"]'));
            var idx = tabs.indexOf(tab);
            if (idx < 0) return;

            var nextIdx = null;
            if (event.key === "ArrowRight") nextIdx = (idx + 1) % tabs.length;
            else if (event.key === "ArrowLeft") nextIdx = (idx - 1 + tabs.length) % tabs.length;
            else if (event.key === "Home") nextIdx = 0;
            else if (event.key === "End") nextIdx = tabs.length - 1;

            if (nextIdx !== null) {
                event.preventDefault();
                var destino = tabs[nextIdx];
                destino.focus();
                destino.click();
            }
        });

        // Estado persistente en cliente para colegios seleccionados durante búsquedas HTMX
        var seleccionadosMap = null;

        function leerSeleccionInicialDesdeDom() {
            var map = new Map();
            document.querySelectorAll("#chips-colegios [data-quitar-colegio]").forEach(function (btn) {
                var val = (btn.dataset.quitarColegio || "").trim();
                if (val) map.set(val.toLowerCase(), val);
            });
            document.querySelectorAll('#inputs-colegios-seleccionados input[name="colegios"]').forEach(function (inp) {
                var val = (inp.value || "").trim();
                if (val) map.set(val.toLowerCase(), val);
            });
            document.querySelectorAll("#lista-colegios .exp-col-check:checked").forEach(function (chk) {
                var val = (chk.value || "").trim();
                if (val) map.set(val.toLowerCase(), val);
            });
            return map;
        }

        function crearChipElemento(nombre) {
            var li = document.createElement("li");
            var btn = document.createElement("button");
            btn.type = "button";
            btn.className = "exp-chip";
            btn.setAttribute("data-quitar-colegio", nombre);
            btn.setAttribute("aria-label", "Quitar " + nombre);

            var span = document.createElement("span");
            span.textContent = nombre;
            btn.appendChild(span);

            var svg = document.createElementNS("http://www.w3.org/2000/svg", "svg");
            svg.setAttribute("aria-hidden", "true");
            svg.setAttribute("width", "12");
            svg.setAttribute("height", "12");
            svg.setAttribute("viewBox", "0 0 24 24");
            svg.setAttribute("fill", "none");
            svg.setAttribute("stroke", "currentColor");
            svg.setAttribute("stroke-width", "2.8");
            svg.setAttribute("stroke-linecap", "round");

            var path = document.createElementNS("http://www.w3.org/2000/svg", "path");
            path.setAttribute("d", "M6 6l12 12M18 6L6 18");
            svg.appendChild(path);
            btn.appendChild(svg);

            li.appendChild(btn);
            return li;
        }

        function sincronizarUiDesignacion() {
            var chipsEl = document.getElementById("chips-colegios");
            var contadorEl = document.getElementById("contador-colegios-sel");
            var msgEmptyEl = document.getElementById("msg-sin-colegios");
            var hiddenWrap = document.getElementById("inputs-colegios-seleccionados");
            if (!chipsEl || !hiddenWrap) return;

            if (!seleccionadosMap) {
                seleccionadosMap = leerSeleccionInicialDesdeDom();
            }

            // Sincronizar checkboxes actualmente renderizados en #lista-colegios
            var visiblesMarcados = new Set();
            document.querySelectorAll("#lista-colegios .exp-col-check").forEach(function (chk) {
                var key = (chk.value || "").trim().toLowerCase();
                var esta = seleccionadosMap.has(key);
                chk.checked = esta;
                var label = chk.closest(".exp-col-option");
                if (label) label.classList.toggle("is-selected", esta);
                if (esta) visiblesMarcados.add(key);
            });

            // Sincronizar hidden inputs solo para seleccionados fuera de la vista actual (evita duplicados)
            hiddenWrap.innerHTML = "";
            seleccionadosMap.forEach(function (nombre, key) {
                if (visiblesMarcados.has(key)) return;
                var inp = document.createElement("input");
                inp.type = "hidden";
                inp.name = "colegios";
                inp.value = nombre;
                hiddenWrap.appendChild(inp);
            });

            // Re-renderizar chips
            chipsEl.innerHTML = "";
            var total = seleccionadosMap.size;
            seleccionadosMap.forEach(function (nombre) {
                chipsEl.appendChild(crearChipElemento(nombre));
            });
            chipsEl.hidden = total === 0;
            if (msgEmptyEl) msgEmptyEl.hidden = total > 0;

            if (contadorEl) {
                contadorEl.textContent = total === 0
                    ? "Sin asignar"
                    : total === 1
                        ? "1 asignado"
                        : total + " asignados";
                contadorEl.classList.toggle("is-ok", total > 0);
                contadorEl.classList.toggle("is-warn", total === 0);
            }
        }

        document.body.addEventListener("change", function (event) {
            var target = event.target;
            if (!target) return;

            if (target.classList && target.classList.contains("exp-col-check")) {
                if (!seleccionadosMap) seleccionadosMap = leerSeleccionInicialDesdeDom();
                var val = (target.value || "").trim();
                var key = val.toLowerCase();
                if (!key) return;
                if (target.checked) seleccionadosMap.set(key, val);
                else seleccionadosMap.delete(key);
                sincronizarUiDesignacion();
                return;
            }

            if (target.matches('.exp-persona-check input[type="checkbox"]')) {
                var label = target.closest(".exp-persona-check");
                if (label) label.classList.toggle("is-selected", target.checked);
            }
        });

        document.body.addEventListener("click", function (event) {
            var chipBtn = event.target && event.target.closest ? event.target.closest("#chips-colegios [data-quitar-colegio]") : null;
            if (!chipBtn) return;

            if (!seleccionadosMap) seleccionadosMap = leerSeleccionInicialDesdeDom();
            var val = (chipBtn.dataset.quitarColegio || "").trim().toLowerCase();
            seleccionadosMap.delete(val);
            sincronizarUiDesignacion();
        });

        // Sincronizar aria-labelledby y estado de designación luego de intercambios HTMX
        document.body.addEventListener("htmx:afterSwap", function (event) {
            var target = event.detail && event.detail.target;
            if (!target) return;

            if (target.id === "panel-exp") {
                var activo = document.querySelector('#detalle-tablist [role="tab"][aria-selected="true"]');
                if (activo) target.setAttribute("aria-labelledby", activo.id);

                if (document.getElementById("chips-colegios")) {
                    seleccionadosMap = leerSeleccionInicialDesdeDom();
                    sincronizarUiDesignacion();
                } else {
                    seleccionadosMap = null;
                }
            } else if (target.id === "resultados-colegios") {
                sincronizarUiDesignacion();
            }
        });

        if (document.getElementById("chips-colegios")) {
            seleccionadosMap = leerSeleccionInicialDesdeDom();
            sincronizarUiDesignacion();
        }

        // Buscador en vivo y contador de Personal (Choferes / Celadores)
        document.addEventListener("input", function (e) {
            var input = e.target && e.target.closest("[data-filtro-personal]");
            if (!input) return;
            var grupo = input.getAttribute("data-filtro-personal");
            var q = (input.value || "").trim().toLowerCase();
            var lista = document.querySelector('[data-lista-personal="' + grupo + '"]');
            if (!lista) return;
            lista.querySelectorAll("[data-item-personal]").forEach(function (li) {
                var texto = li.getAttribute("data-item-personal") || "";
                li.style.display = (!q || texto.indexOf(q) !== -1) ? "" : "none";
            });
        });

        document.addEventListener("change", function (e) {
            var chk = e.target && e.target.closest("[data-check-personal]");
            if (!chk) return;
            var grupo = chk.getAttribute("data-check-personal");
            var lbl = chk.closest("label");
            if (lbl) lbl.classList.toggle("bg-[#E3F3FB]/60", chk.checked);
            var lista = document.querySelector('[data-lista-personal="' + grupo + '"]');
            var badge = document.querySelector('[data-personal-count="' + grupo + '"]');
            if (!lista || !badge) return;
            var total = lista.querySelectorAll('input[type="checkbox"]:checked').length;
            badge.textContent = total === 0 ? "Sin asignar" : total === 1 ? "1 seleccionado" : total + " seleccionados";
            badge.className = "inline-flex px-2.5 py-0.5 rounded-full text-xs font-bold " +
                (total > 0 ? "bg-[#E5F4EC] text-[#1E6B44]" : "bg-[#FFF2DC] text-[#7A4200]");
        });
    });
})();
