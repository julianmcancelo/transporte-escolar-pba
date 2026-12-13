document.addEventListener("DOMContentLoaded", function () {
    // Inyectar token antiforgery en solicitudes HTMX que modifican estado
    document.body.addEventListener("htmx:configRequest", function (event) {
        var meta = document.querySelector('meta[name="request-verification-token"]');
        if (meta && event.detail && event.detail.headers) {
            event.detail.headers["RequestVerificationToken"] = meta.getAttribute("content");
        }
    });

    // Anunciar actualizaciones de regiones dinámicas para lectores de pantalla
    document.body.addEventListener("htmx:afterSwap", function (event) {
        var target = event.detail && event.detail.target;
        if (target && target.dataset && target.dataset.announce) {
            var region = document.getElementById("estado-accesibilidad");
            if (region) {
                region.textContent = target.dataset.announce;
            }
        }
    });

    // Auto-formateo de campos en tiempo real (Expediente, DNI, CUIT, Dominio, Licencia)
    function formatearExpediente(valor) {
        var texto = String(valor || "").toUpperCase();
        if (texto.indexOf("/") !== -1) {
            var slashMatch = texto.replace(/[^A-Z0-9\/]/g, "").match(/^([A-Z])(\d{0,6})\/(\d{0,4})/);
            if (slashMatch) {
                var head = slashMatch[1] + (slashMatch[2] ? "-" + slashMatch[2] : "-");
                return head + "/" + slashMatch[3];
            }
        }
        var limpio = texto.replace(/[^A-Z0-9]/g, "");
        if (!limpio) return "";
        var letra = limpio.charAt(0).replace(/[^A-Z]/g, "");
        if (!letra) return "";
        var digitos = limpio.slice(1).replace(/\D/g, "").slice(0, 10);
        if (digitos.length === 0) return letra + "-";
        if (digitos.length <= 6) return letra + "-" + digitos;
        return letra + "-" + digitos.slice(0, 6) + "/" + digitos.slice(6, 10);
    }

    function formatearDni(digitos) {
        var d = digitos.slice(0, 8);
        if (d.length <= 2) return d;
        if (d.length <= 5) return d.slice(0, 2) + "." + d.slice(2);
        if (d.length === 7) return d.slice(0, 1) + "." + d.slice(1, 4) + "." + d.slice(4);
        return d.slice(0, 2) + "." + d.slice(2, 5) + "." + d.slice(5);
    }

    function formatearCuit(digitos) {
        var d = digitos.slice(0, 11);
        if (d.length <= 2) return d;
        if (d.length <= 10) return d.slice(0, 2) + "-" + d.slice(2);
        return d.slice(0, 2) + "-" + d.slice(2, 10) + "-" + d.slice(10);
    }

    function aplicarFormato(input) {
        var tipo = input.dataset.formato;
        if (!tipo) return;
        var val = input.value;
        if (tipo === "expediente") {
            input.value = formatearExpediente(val);
        } else if (tipo === "dni") {
            input.value = formatearDni(val.replace(/\D/g, ""));
        } else if (tipo === "cuit") {
            input.value = formatearCuit(val.replace(/\D/g, ""));
        } else if (tipo === "dni-cuit") {
            var soloDigitos = val.replace(/\D/g, "");
            input.value = soloDigitos.length <= 8 ? formatearDni(soloDigitos) : formatearCuit(soloDigitos);
        } else if (tipo === "dominio") {
            input.value = val.toUpperCase().replace(/[^A-Z0-9]/g, "").slice(0, 7);
        } else if (tipo === "licencia") {
            var d = val.replace(/\D/g, "").slice(0, 7);
            input.value = d.length <= 3 ? d : d.slice(0, 3) + "-" + d.slice(3);
        }
    }

    document.body.addEventListener("input", function (event) {
        var el = event.target;
        if (!el) return;
        if (el.dataset && el.dataset.formato) {
            aplicarFormato(el);
            return;
        }
        if (el.hasAttribute("data-no-uppercase") || (el.closest && el.closest(".auth-canvas"))) {
            return;
        }
        if ((el.tagName === "INPUT" && (!el.type || el.type === "text")) || el.tagName === "TEXTAREA") {
            var pos = el.selectionStart;
            el.value = el.value.toUpperCase();
            if (typeof pos === "number") el.setSelectionRange(pos, pos);
        }
    });

    // Toast global accesible (soportando HX-Trigger "mostrarToast" y mensajes iniciales)
    var toastTimer = null;
    function mostrarToast(mensaje) {
        var texto = String(mensaje || "").trim();
        if (!texto) return;
        var toastEl = document.getElementById("app-toast");
        var textEl = document.getElementById("app-toast-text");
        if (toastEl && textEl) {
            textEl.textContent = texto;
            toastEl.hidden = false;
            clearTimeout(toastTimer);
            toastTimer = setTimeout(function () {
                toastEl.hidden = true;
            }, 3200);
        }
        var region = document.getElementById("estado-accesibilidad");
        if (region) {
            region.textContent = texto;
        }
    }

    window.TransporteToast = { mostrar: mostrarToast };

    document.body.addEventListener("mostrarToast", function (event) {
        var detail = event.detail || {};
        var msg = typeof detail === "string" ? detail : (detail.mensaje || detail.value || "");
        mostrarToast(msg);
    });

    // Barra de progreso del checklist heredada (solo fuera del asistente por pasos)
    function actualizarProgresoChecklist() {
        if (document.querySelector("[data-asist-pagina]")) return;
        var checkboxes = document.querySelectorAll('input[name="DocumentosSeleccionados"]');
        if (!checkboxes.length) return;
        var total = checkboxes.length;
        var marcados = Array.from(checkboxes).filter(function (cb) { return cb.checked; }).length;
        var pct = Math.round((marcados / total) * 100);

        var texto = document.getElementById("checklist-progreso-texto");
        var barra = document.getElementById("checklist-progreso-barra");
        var pres = document.getElementById("PresentarInmediatamente");

        if (texto) texto.textContent = marcados + " de " + total;
        if (barra) {
            barra.style.width = pct + "%";
            barra.className = "h-full rounded-full transition-all duration-200 " + (marcados === total ? "bg-emerald-500" : "bg-amber-400");
        }
        if (pres) {
            pres.disabled = marcados !== total;
            if (marcados !== total) pres.checked = false;
        }
    }

    // Asignar prefijo de 3 dígitos del partido en N° de Licencia (Res. 122/2018, Anexo III)
    var codigosPartido = {
        "Avellaneda": "004", "Almirante Brown": "003", "Berazategui": "010", "Esteban Echeverría": "030",
        "Ezeiza": "130", "Florencio Varela": "032", "La Matanza": "070", "La Plata": "055",
        "Lanús": "168", "Lomas de Zamora": "061", "Morón": "074", "Quilmes": "093",
        "San Isidro": "098", "San Martín": "047", "Tigre": "109", "Tres de Febrero": "117", "Vicente López": "123"
    };

    document.body.addEventListener("change", function (event) {
        if (!event.target) return;
        if (event.target.name === "DocumentosSeleccionados") {
            actualizarProgresoChecklist();
            return;
        }
        if (event.target.id === "Partido") {
            var licInput = document.getElementById("NumeroLicencia");
            if (!licInput) return;
            if (document.querySelector("[data-asist-pagina]") && !licInput.value.trim()) {
                return;
            }
            var partido = event.target.value;
            if (!partido) return;
            var codigo = codigosPartido[partido];
            if (!codigo) {
                var idx = event.target.selectedIndex;
                codigo = String(idx > 0 ? idx : 1).padStart(3, "0");
            }
            var resto = licInput.value.replace(/^\d{3}-?/, "").replace(/\D/g, "").slice(0, 4);
            licInput.value = codigo + "-" + (resto || "0001");
        }
    });

    document.body.addEventListener("click", function (event) {
        var btnModal = event.target.closest("[data-abrir-modal]");
        if (btnModal) {
            var dlg = document.getElementById(btnModal.dataset.abrirModal);
            if (dlg && typeof dlg.showModal === "function") dlg.showModal();
            return;
        }
        var btnCerrar = event.target.closest("[data-cerrar-modal]");
        if (btnCerrar) {
            var dlgCerrar = btnCerrar.closest("dialog");
            if (dlgCerrar) dlgCerrar.close();
            return;
        }

        var btn = event.target.closest("[data-checklist-accion]");
        if (!btn) return;
        var marcar = btn.dataset.checklistAccion === "todos";
        document.querySelectorAll('input[name="DocumentosSeleccionados"]').forEach(function (cb) {
            cb.checked = marcar;
        });
        actualizarProgresoChecklist();
    });

    actualizarProgresoChecklist();

    // Credencial CR80 (/Habilitaciones/Credencial/{id})
    function inicializarCredencial() {
        var pagina = document.querySelector("[data-cred-pagina]");
        var escena = document.querySelector("[data-cred-escena]");
        var tarjeta = document.querySelector("[data-cred-tarjeta]");
        if (!pagina || !escena || !tarjeta) return;

        var frente = tarjeta.querySelector("[data-cred-frente]");
        var dorso = tarjeta.querySelector("[data-cred-dorso]");
        var btnsCara = Array.from(document.querySelectorAll("[data-cred-cara]"));
        var btnGirar = document.querySelector("[data-cred-girar]");
        var btnGirarTexto = document.querySelector("[data-cred-girar-texto]");
        var formPrint = document.querySelector("[data-cred-print-form]");

        pagina.classList.add("is-interactive");
        escena.classList.add("is-interactive");

        var toastInit = document.getElementById("credencial-toast-inicial");
        if (toastInit && toastInit.dataset.toastInicial) {
            mostrarToast(toastInit.dataset.toastInicial);
        }

        var mostrandoDorso = false;
        function actualizarCara(verDorso) {
            mostrandoDorso = !!verDorso;
            tarjeta.classList.toggle("is-dorso", mostrandoDorso);

            if (frente) frente.setAttribute("aria-hidden", String(mostrandoDorso));
            if (dorso) dorso.setAttribute("aria-hidden", String(!mostrandoDorso));

            btnsCara.forEach(function (b) {
                var esDorsoBtn = b.dataset.credCara === "dorso";
                var activo = esDorsoBtn === mostrandoDorso;
                b.classList.toggle("is-active", activo);
                b.setAttribute("aria-pressed", String(activo));
            });

            if (btnGirarTexto) {
                btnGirarTexto.textContent = mostrandoDorso ? "Ver frente" : "Ver dorso";
            }

            var region = document.getElementById("estado-accesibilidad");
            if (region) {
                region.textContent = mostrandoDorso
                    ? "Mostrando el dorso de la credencial."
                    : "Mostrando el frente de la credencial.";
            }
        }

        actualizarCara(false);

        btnsCara.forEach(function (b) {
            b.addEventListener("click", function () {
                actualizarCara(b.dataset.credCara === "dorso");
            });
        });

        if (btnGirar) {
            btnGirar.addEventListener("click", function () {
                actualizarCara(!mostrandoDorso);
            });
        }

        tarjeta.addEventListener("click", function (event) {
            if (event.target && event.target.closest("a, button")) return;
            actualizarCara(!mostrandoDorso);
        });

        if (formPrint) {
            formPrint.addEventListener("submit", function (event) {
                event.preventDefault();
                var esValida = formPrint.dataset.esValida === "true";

                if (esValida) {
                    var meta = document.querySelector('meta[name="request-verification-token"]');
                    var headers = { "X-Requested-With": "XMLHttpRequest" };
                    if (meta) {
                        headers["RequestVerificationToken"] = meta.getAttribute("content");
                    }

                    fetch(formPrint.action, {
                        method: "POST",
                        headers: headers,
                        keepalive: true
                    }).then(function (resp) {
                        return resp.ok ? resp.json() : null;
                    }).then(function (data) {
                        if (data && data.mensaje) {
                            mostrarToast(data.mensaje);
                        }
                    }).catch(function () {
                        // Continuar con impresión aunque falle la notificación
                    });
                }

                try {
                    window.print();
                } catch (_) {
                    // Ignorar si el navegador bloquea window.print
                }
            });
        }
    }

    inicializarCredencial();

    // Asistente por pasos (/Habilitaciones/Crear)
    function inicializarAsistenteSolicitud() {
        var pagina = document.querySelector("[data-asist-pagina]");
        var form = document.getElementById("form-asistente-solicitud");
        if (!pagina || !form) return;

        var pasosEls = Array.from(form.querySelectorAll("[data-asist-paso]"));
        if (!pasosEls.length) return;

        pagina.classList.add("is-interactive");

        var anioActual = parseInt(pagina.dataset.anioActual || String(new Date().getFullYear()), 10) || 2026;
        var pasoInicial = parseInt(pagina.dataset.pasoInicial || "0", 10);
        if (isNaN(pasoInicial) || pasoInicial < 0 || pasoInicial >= pasosEls.length) pasoInicial = 0;

        var estado = {
            paso: pasoInicial,
            max: pasoInicial,
            dir: "fwd",
            intentos: {}
        };
        if (document.querySelector("[data-asist-alerta-servidor]")) {
            estado.intentos[pasoInicial] = true;
        }

        var badgePaso = pagina.querySelector("[data-asist-badge-paso]");
        var stepBtns = Array.from(pagina.querySelectorAll("[data-asist-step-btn]"));
        var barraAvance = pagina.querySelector("[data-asist-barra]");
        var cardKicker = form.querySelector("[data-asist-kicker]");
        var cardTitulo = form.querySelector("[data-asist-titulo]");
        var cardAyuda = form.querySelector("[data-asist-ayuda]");
        var alertaBox = document.getElementById("asist-alerta-errores");
        var alertaTitulo = form.querySelector("[data-asist-alerta-titulo]");
        var alertaLista = form.querySelector("[data-asist-alerta-lista]");

        var btnCancelar = form.querySelector("[data-asist-cancelar]");
        var btnAnterior = form.querySelector("[data-asist-anterior]");
        var btnSiguiente = form.querySelector("[data-asist-siguiente]");
        var btnSigTxt = form.querySelector("[data-asist-sig-txt]");
        var btnSubmit = form.querySelector("[data-asist-submit]");

        var tipoSelect = document.getElementById("TipoTramite");
        var expInput = document.getElementById("NumeroExpediente");
        var licInput = document.getElementById("NumeroLicencia");
        var cuitInput = document.getElementById("CuitCuil");
        var tipoPerSelect = document.getElementById("TipoTitular");
        var nombreInput = document.getElementById("TitularNombre");
        var correoInput = document.getElementById("CorreoElectronico");
        var domInput = document.getElementById("DomicilioLegal");
        var partidoSelect = document.getElementById("Partido");
        var alcanceSelect = document.getElementById("Alcance");
        var vehSelect = document.getElementById("VehiculoSeleccionadoId");
        var vehGrid = document.getElementById("asist-vehiculos-grid");
        var domVehInput = document.getElementById("DominioVehiculo");
        var anioVehInput = document.getElementById("AnioFabricacion");
        var marcaVehInput = document.getElementById("MarcaModeloVehiculo");
        var marcaSelect = document.getElementById("veh-marca-select");
        var modeloSelect = document.getElementById("veh-modelo-select");
        var catalogoVehiculos = null;
        if (marcaSelect && marcaSelect.dataset.catalogoVehiculos) {
            try {
                catalogoVehiculos = JSON.parse(marcaSelect.dataset.catalogoVehiculos);
            } catch (_) {
                catalogoVehiculos = null;
            }
        }

        function poblarModelosDeMarca(marca) {
            if (!modeloSelect) return;
            modeloSelect.innerHTML = "";
            if (!marca || marca === "__OTRA__" || !catalogoVehiculos || !catalogoVehiculos[marca]) {
                var optVacio = document.createElement("option");
                optVacio.value = "";
                optVacio.textContent = marca === "__OTRA__" ? "Escribí abajo marca y modelo" : "Elegí primero la marca…";
                modeloSelect.appendChild(optVacio);
                modeloSelect.disabled = true;
                return;
            }
            var optIni = document.createElement("option");
            optIni.value = "";
            optIni.textContent = "Elegí un modelo…";
            modeloSelect.appendChild(optIni);
            catalogoVehiculos[marca].forEach(function (mod) {
                var opt = document.createElement("option");
                opt.value = mod;
                opt.textContent = mod;
                modeloSelect.appendChild(opt);
            });
            var optOtro = document.createElement("option");
            optOtro.value = "__OTRO__";
            optOtro.textContent = "Otro modelo…";
            modeloSelect.appendChild(optOtro);
            modeloSelect.disabled = false;
        }

        if (marcaSelect) {
            marcaSelect.addEventListener("change", function () {
                var m = marcaSelect.value;
                poblarModelosDeMarca(m);
                if (m && m !== "__OTRA__" && marcaVehInput) {
                    marcaVehInput.value = m.toUpperCase();
                    actualizarTodoUi();
                } else if (m === "__OTRA__" && marcaVehInput) {
                    marcaVehInput.focus();
                }
            });
        }

        if (modeloSelect) {
            modeloSelect.addEventListener("change", function () {
                var m = marcaSelect ? marcaSelect.value : "";
                var mod = modeloSelect.value;
                if (m && m !== "__OTRA__" && mod && mod !== "__OTRO__" && marcaVehInput) {
                    marcaVehInput.value = (m + " " + mod).toUpperCase();
                    actualizarTodoUi();
                } else if (mod === "__OTRO__" && marcaVehInput) {
                    marcaVehInput.focus();
                }
            });
        }
        var asientosInput = document.getElementById("CapacidadAsientos");
        var btnMenosAsientos = document.getElementById("btn-menos-asientos");
        var btnMasAsientos = document.getElementById("btn-mas-asientos");
        var presentarCheck = document.getElementById("PresentarInmediatamente");
        var switchBtn = form.querySelector("[data-asist-switch-presentar]");
        var switchTrack = switchBtn ? switchBtn.querySelector(".asist-switch__track") : null;
        var switchNota = document.getElementById("asist-switch-nota");

        var patenteBox = document.getElementById("asist-patente-box");
        var patenteTxt = document.getElementById("asist-patente-txt");
        var patenteNota = document.getElementById("asist-patente-nota");
        var antiguedadEl = document.getElementById("asist-antiguedad");

        var anilloEl = document.getElementById("asist-anillo");
        var anilloPctEl = document.getElementById("asist-anillo-pct");

        var reduceMotion = typeof window.matchMedia === "function" &&
            window.matchMedia("(prefers-reduced-motion: reduce)").matches;
        var ultimoDomValido = false;
        var colegiosMap = null;

        function digitos(v) {
            return String(v || "").replace(/\D/g, "");
        }

        function compacto(v) {
            return String(v || "").toUpperCase().replace(/[^A-Z0-9]/g, "");
        }

        function expNormalizado(v) {
            var m = compacto(v).match(/^([A-Z])(\d{1,6})(20\d{2})$/);
            if (!m) return "";
            return m[1] + "-" + ("000000" + m[2]).slice(-6) + "/" + m[3];
        }

        function docFormateado(d) {
            if (d.length === 11) return d.slice(0, 2) + "-" + d.slice(2, 10) + "-" + d.slice(10);
            if (d.length === 7) return d.slice(0, 1) + "." + d.slice(1, 4) + "." + d.slice(4);
            if (d.length === 8) return d.slice(0, 2) + "." + d.slice(2, 5) + "." + d.slice(5);
            return "";
        }

        function domValido(c) {
            return /^[A-Z]{2}\d{3}[A-Z]{2}$/.test(c) || /^[A-Z]{3}\d{3}$/.test(c);
        }

        function domFormateado(c) {
            if (/^[A-Z]{2}\d{3}[A-Z]{2}$/.test(c)) return c.slice(0, 2) + " " + c.slice(2, 5) + " " + c.slice(5);
            if (/^[A-Z]{3}\d{3}$/.test(c)) return c.slice(0, 3) + " " + c.slice(3);
            return c;
        }

        function msgElDe(campo) {
            return campo ? form.querySelector('[data-asist-msg="' + campo.id + '"]') : null;
        }

        function setCampoEstado(campo, errMsg, okMsg) {
            if (!campo) return;
            var msgEl = msgElDe(campo);
            if (errMsg) {
                campo.classList.add("is-invalid");
                campo.setAttribute("aria-invalid", "true");
                if (msgEl) {
                    msgEl.textContent = errMsg;
                    msgEl.className = "asist-campo__msg is-error";
                }
                return;
            }
            campo.classList.remove("is-invalid");
            campo.removeAttribute("aria-invalid");
            if (msgEl) {
                if (okMsg) {
                    msgEl.textContent = okMsg;
                    msgEl.className = "asist-campo__msg is-ok";
                } else {
                    msgEl.textContent = msgEl.dataset.ayuda || "";
                    msgEl.className = "asist-campo__msg";
                }
            }
        }

        function obtenerErroresPaso(pasoIdx) {
            var errs = [];

            if (pasoIdx === 0) {
                var expVal = expInput ? expInput.value.trim() : "";
                var expNorm = expNormalizado(expVal);
                if (!expVal) {
                    errs.push({ campo: expInput, msg: (expInput && expInput.dataset.valRequired) || "Cargá el número de expediente." });
                } else if (!expNorm) {
                    errs.push({ campo: expInput, msg: "Formato: inicial del apellido + 6 dígitos + año (G-001234/2026)." });
                }

                var licVal = licInput ? licInput.value.trim() : "";
                if (licVal && !/^\d{3}-?\d{4}$/.test(licVal)) {
                    errs.push({ campo: licInput, msg: "Formato: 3 dígitos del partido + 4 correlativos (025-0001)." });
                }
            } else if (pasoIdx === 1) {
                var docD = digitos(cuitInput ? cuitInput.value : "");
                if (!docD) {
                    errs.push({ campo: cuitInput, msg: (cuitInput && cuitInput.dataset.valRequired) || "Ingresá el DNI, CUIT o CUIL." });
                } else if (!docFormateado(docD)) {
                    errs.push({ campo: cuitInput, msg: "Un DNI tiene 7 u 8 dígitos; un CUIT/CUIL, 11." });
                }

                if (!nombreInput || !nombreInput.value.trim()) {
                    errs.push({ campo: nombreInput, msg: (nombreInput && nombreInput.dataset.valRequired) || "Falta el nombre o razón social." });
                }

                var mailVal = correoInput ? correoInput.value.trim() : "";
                if (!mailVal) {
                    errs.push({ campo: correoInput, msg: (correoInput && correoInput.dataset.valRequired) || "Falta el correo electrónico." });
                } else if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(mailVal)) {
                    errs.push({ campo: correoInput, msg: (correoInput && correoInput.dataset.valEmail) || "Ese correo no parece válido." });
                }

                if (!domInput || !domInput.value.trim()) {
                    errs.push({ campo: domInput, msg: (domInput && domInput.dataset.valRequired) || "Falta el domicilio legal." });
                }
            } else if (pasoIdx === 2) {
                if (!partidoSelect || !partidoSelect.value.trim()) {
                    errs.push({ campo: partidoSelect, msg: (partidoSelect && partidoSelect.dataset.valRequired) || "Elegí el partido." });
                }

                var domC = compacto(domVehInput ? domVehInput.value : "");
                if (!domC) {
                    errs.push({ campo: domVehInput, msg: (domVehInput && domVehInput.dataset.valRequired) || "Cargá el dominio de la unidad." });
                } else if (!domValido(domC)) {
                    errs.push({ campo: domVehInput, msg: "El dominio debe ser AA123BB o ABC123." });
                }

                var asiVal = parseInt(asientosInput ? asientosInput.value : "15", 10);
                if (isNaN(asiVal) || asiVal < 1 || asiVal > 60) {
                    errs.push({ campo: asientosInput, msg: "La capacidad debe estar entre 1 y 60 asientos." });
                }
            }

            return errs;
        }

        function leerColegiosIniciales() {
            var map = new Map();
            form.querySelectorAll("#crear-chips-colegios [data-crear-quitar-colegio]").forEach(function (btn) {
                var val = (btn.dataset.crearQuitarColegio || "").trim();
                if (val) map.set(val.toLowerCase(), val);
            });
            form.querySelectorAll("#crear-lista-colegios input[data-crear-colegio-cb]:checked").forEach(function (cb) {
                var val = (cb.value || "").trim();
                if (val) map.set(val.toLowerCase(), val);
            });
            return map;
        }

        function crearChipColegio(nombre) {
            var li = document.createElement("li");
            var btn = document.createElement("button");
            btn.type = "button";
            btn.className = "asist-chip";
            btn.setAttribute("data-crear-quitar-colegio", nombre);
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

        function sincronizarColegios() {
            if (!colegiosMap) {
                colegiosMap = leerColegiosIniciales();
            }

            var visiblesMarcados = new Set();
            form.querySelectorAll("#crear-lista-colegios input[data-crear-colegio-cb]").forEach(function (cb) {
                var key = (cb.value || "").trim().toLowerCase();
                var esta = colegiosMap.has(key);
                cb.checked = esta;
                var lbl = cb.closest(".asist-col-option");
                if (lbl) lbl.classList.toggle("is-selected", esta);
                if (esta) visiblesMarcados.add(key);
            });

            var hiddenWrap = document.getElementById("crear-inputs-colegios");
            if (hiddenWrap) {
                hiddenWrap.innerHTML = "";
                colegiosMap.forEach(function (nombre, key) {
                    if (visiblesMarcados.has(key)) return;
                    var inp = document.createElement("input");
                    inp.type = "hidden";
                    inp.name = "ColegiosSeleccionados";
                    inp.value = nombre;
                    hiddenWrap.appendChild(inp);
                });
            }

            var chipsEl = document.getElementById("crear-chips-colegios");
            var selTxtEl = document.getElementById("crear-colegios-sel-txt");
            var total = colegiosMap.size;
            if (chipsEl) {
                chipsEl.innerHTML = "";
                colegiosMap.forEach(function (nombre) {
                    chipsEl.appendChild(crearChipColegio(nombre));
                });
                chipsEl.hidden = total === 0;
            }
            if (selTxtEl) {
                selTxtEl.textContent = total === 0
                    ? "Ninguno todavía (opcional)"
                    : total === 1
                        ? "1 elegido"
                        : total + " elegidos";
                selTxtEl.className = "asist-col-sel-txt " + (total > 0 ? "is-ok" : "");
            }
        }

        function renderCheckmarkSvg() {
            var svg = document.createElementNS("http://www.w3.org/2000/svg", "svg");
            svg.setAttribute("width", "16");
            svg.setAttribute("height", "16");
            svg.setAttribute("viewBox", "0 0 24 24");
            svg.setAttribute("fill", "none");
            svg.setAttribute("stroke", "currentColor");
            svg.setAttribute("stroke-width", "3");
            svg.setAttribute("stroke-linecap", "round");
            svg.setAttribute("stroke-linejoin", "round");
            var path = document.createElementNS("http://www.w3.org/2000/svg", "path");
            path.setAttribute("d", "M5 12l5 5 9-10");
            svg.appendChild(path);
            return svg;
        }

        function setRevDato(clave, texto, claseEstado) {
            var el = form.querySelector('[data-rev="' + clave + '"]');
            if (!el) return;
            el.textContent = texto;
            el.classList.remove("is-error", "is-warn");
            if (claseEstado) el.classList.add(claseEstado);
        }

        function actualizarTodoUi() {
            var errs0 = obtenerErroresPaso(0);
            var errs1 = obtenerErroresPaso(1);
            var errs2 = obtenerErroresPaso(2);
            var valid = [errs0.length === 0, errs1.length === 0, errs2.length === 0];

            var docCbs = Array.from(form.querySelectorAll('input[name="DocumentosSeleccionados"]'));
            var docTotal = docCbs.length || 13;
            var docOk = docCbs.filter(function (cb) { return cb.checked; }).length;
            var docPct = Math.round(docOk / docTotal * 100);

            var selCols = colegiosMap ? colegiosMap.size : 0;
            var chofCount = form.querySelectorAll('input[data-asist-chofer-cb]:checked').length;
            var celCount = form.querySelectorAll('input[data-asist-celador-cb]:checked').length;

            // Live hints Paso 1 & 2
            var expNorm = expNormalizado(expInput ? expInput.value : "");
            var docD = digitos(cuitInput ? cuitInput.value : "");
            var docFmt = docFormateado(docD);
            var domC = compacto(domVehInput ? domVehInput.value : "");
            var domOk = domValido(domC);

            // Mensajes contextuales cuando no hay error activo mostrado en el campo
            var errActuales = obtenerErroresPaso(estado.paso);
            var errMap = new Map();
            errActuales.forEach(function (e) {
                if (e.campo && !errMap.has(e.campo.id)) errMap.set(e.campo.id, e.msg);
            });
            var mostrarErrPaso = !!estado.intentos[estado.paso];

            if (estado.paso === 0) {
                setCampoEstado(
                    expInput,
                    mostrarErrPaso ? errMap.get("NumeroExpediente") : null,
                    expNorm ? "Se guardará como " + expNorm : null);
                setCampoEstado(
                    licInput,
                    mostrarErrPaso ? errMap.get("NumeroLicencia") : null,
                    null);
            } else if (estado.paso === 1) {
                setCampoEstado(
                    cuitInput,
                    mostrarErrPaso ? errMap.get("CuitCuil") : null,
                    docFmt ? ((docD.length === 11 ? "CUIT/CUIL " : "DNI ") + docFmt) : null);
                setCampoEstado(nombreInput, mostrarErrPaso ? errMap.get("TitularNombre") : null, null);
                setCampoEstado(correoInput, mostrarErrPaso ? errMap.get("CorreoElectronico") : null, null);
                setCampoEstado(domInput, mostrarErrPaso ? errMap.get("DomicilioLegal") : null, null);
            } else if (estado.paso === 2) {
                setCampoEstado(partidoSelect, mostrarErrPaso ? errMap.get("Partido") : null, null);
                setCampoEstado(domVehInput, mostrarErrPaso ? errMap.get("DominioVehiculo") : null, null);
            }

            // Recuadro de alerta del paso
            if (alertaBox && alertaTitulo && alertaLista) {
                if (mostrarErrPaso && errActuales.length > 0) {
                    alertaTitulo.textContent = "Revisá " + errActuales.length + " dato(s) antes de seguir:";
                    alertaLista.innerHTML = "";
                    errActuales.forEach(function (e) {
                        var li = document.createElement("li");
                        li.textContent = e.msg;
                        alertaLista.appendChild(li);
                    });
                    alertaBox.hidden = false;
                } else {
                    alertaBox.hidden = true;
                }
            }

            // Patente Mercosur y Antigüedad en vivo
            if (patenteTxt && patenteBox && patenteNota) {
                var esViejaPatente = /^[A-Z]{3}\d{3}$/.test(domC);
                var anioPat = anioVehInput ? parseInt(anioVehInput.value || "", 10) : NaN;
                var placeholderPat = (!isNaN(anioPat) && anioPat <= 2015) ? "ABC 123" : "AA 123 BB";
                patenteTxt.textContent = domC ? domFormateado(domC) : placeholderPat;
                patenteTxt.classList.toggle("is-placeholder", !domC);
                patenteBox.classList.toggle("asist-patente--vieja", esViejaPatente);
                patenteBox.classList.toggle("asist-patente--mercosur", !esViejaPatente);
                var bandaPat = document.getElementById("asist-patente-banda");
                if (bandaPat) bandaPat.textContent = esViejaPatente ? "ARGENTINA" : "REPÚBLICA ARGENTINA";
                patenteBox.setAttribute("aria-label", "Vista previa de la patente: " + (domC ? domFormateado(domC) : "sin cargar"));
                if (domOk && !ultimoDomValido && !reduceMotion) {
                    patenteBox.classList.remove("asist-pop");
                    void patenteBox.offsetWidth;
                    patenteBox.classList.add("asist-pop");
                }
                ultimoDomValido = domOk;

                var incoherente = domOk && !isNaN(anioPat) &&
                    ((esViejaPatente && anioPat >= 2016) || (!esViejaPatente && anioPat <= 2015));

                if (!domC) {
                    patenteNota.textContent = "Se dibuja mientras escribís";
                    patenteNota.className = "asist-patente-nota";
                } else if (incoherente) {
                    patenteNota.textContent = esViejaPatente
                        ? "Modelo viejo (ABC 123): revisá el año, se usó hasta 2015"
                        : "Modelo Mercosur (AA 123 BB): revisá el año, rige desde 2016";
                    patenteNota.className = "asist-patente-nota is-warn";
                } else if (domOk) {
                    patenteNota.textContent = esViejaPatente ? "✓ Dominio válido · modelo viejo" : "✓ Dominio válido · modelo Mercosur";
                    patenteNota.className = "asist-patente-nota is-ok";
                } else {
                    patenteNota.textContent = "Formato AA123BB o ABC123";
                    patenteNota.className = "asist-patente-nota is-error";
                }
            }

            if (antiguedadEl && anioVehInput) {
                var anioVal = parseInt(anioVehInput.value || "", 10);
                if (!isNaN(anioVal) && anioVal >= 1950 && anioVal <= anioActual + 1) {
                    var antig = anioActual - anioVal;
                    antiguedadEl.textContent = antig === 1 ? "1 año" : antig + " años";
                    antiguedadEl.className = "asist-antiguedad " + (antig > 16 ? "is-error" : "is-ok");
                } else {
                    antiguedadEl.textContent = "Cargá el año";
                    antiguedadEl.className = "asist-antiguedad";
                }
            }

            // Documentos UI
            docCbs.forEach(function (cb) {
                var fila = cb.closest(".asist-doc-fila");
                if (fila) fila.classList.toggle("is-checked", cb.checked);
            });
            form.querySelectorAll("[data-doc-grupo]").forEach(function (grupoEl) {
                var clave = grupoEl.dataset.docGrupo;
                var items = Array.from(grupoEl.querySelectorAll('input[name="DocumentosSeleccionados"]'));
                var okG = items.filter(function (cb) { return cb.checked; }).length;
                var cuentaEl = grupoEl.querySelector('[data-doc-grupo-cuenta="' + clave + '"]');
                if (cuentaEl) {
                    cuentaEl.textContent = okG + " de " + items.length;
                    cuentaEl.className = "asist-doc-grupo__cuenta " + (okG === items.length ? "is-ok" : "is-warn");
                }
            });

            var docCounter = document.getElementById("checklist-progreso-texto");
            var docEstadoTxt = document.getElementById("asist-doc-estado-txt");
            var docBarra = document.getElementById("checklist-progreso-barra");
            if (docCounter) {
                docCounter.textContent = docOk + "/" + docTotal;
                docCounter.className = "asist-doc-counter " + (docOk === docTotal ? "is-ok" : "is-warn");
            }
            if (docEstadoTxt) {
                docEstadoTxt.textContent = docOk === docTotal
                    ? "¡Documentación completa!"
                    : (docTotal - docOk) + " requisito(s) sin tildar";
            }
            if (docBarra) {
                docBarra.style.width = docPct + "%";
                docBarra.className = "asist-doc-barra__fill " + (docOk === docTotal ? "is-ok" : "");
            }

            // Porcentaje global & Stepper
            var pasoOk = [valid[0], valid[1], valid[2], true, docOk === docTotal, false];
            var completos = [valid[0], valid[1], valid[2], selCols > 0 || chofCount > 0 || celCount > 0, docOk === docTotal].filter(Boolean).length;
            var pctGlobal = Math.round(completos / 5 * 100);

            if (badgePaso) {
                badgePaso.textContent = "Paso " + (estado.paso + 1) + " de 6 · " + pctGlobal + "% completo";
            }
            if (barraAvance) {
                barraAvance.style.width = pctGlobal + "%";
            }
            if (anilloEl && anilloPctEl) {
                anilloEl.style.setProperty("--asist-pct-deg", Math.round(pctGlobal * 3.6) + "deg");
                anilloPctEl.textContent = pctGlobal + "%";
            }

            stepBtns.forEach(function (btn, i) {
                var actual = i === estado.paso;
                var alcanzado = i <= estado.max;
                var ok = !actual && alcanzado && pasoOk[i] && i < 5;
                var aviso = !actual && alcanzado && !pasoOk[i] && i < 5 && i !== estado.max;

                btn.classList.toggle("is-actual", actual);
                btn.classList.toggle("is-ok", ok);
                btn.classList.toggle("is-aviso", aviso);
                btn.classList.toggle("is-futuro", !actual && !ok && !aviso);
                btn.disabled = !alcanzado;
                btn.setAttribute("aria-current", actual ? "step" : "false");

                var icon = btn.querySelector("[data-asist-step-icon]");
                if (icon) {
                    icon.classList.remove("asist-pop");
                    if (ok) {
                        icon.innerHTML = "";
                        icon.appendChild(renderCheckmarkSvg());
                        if (!reduceMotion) icon.classList.add("asist-pop");
                    } else if (aviso) {
                        icon.textContent = "!";
                    } else {
                        icon.textContent = String(i + 1);
                    }
                }
            });

            // Resumen lateral carbón
            var tipoVal = tipoSelect ? tipoSelect.value : "Nueva";
            var tipoLabelCorto = tipoVal === "Renovacion" ? "Renovación" : "Nueva";
            var nombreTrim = nombreInput && nombreInput.value.trim() ? nombreInput.value.trim() : "—";

            var resTipo = document.getElementById("res-tipo");
            var resExp = document.getElementById("res-exp");
            var resTit = document.getElementById("res-titular");
            var resUni = document.getElementById("res-unidad");
            var resCol = document.getElementById("res-colegios");
            var resDocs = document.getElementById("res-docs");

            if (resTipo) resTipo.textContent = tipoLabelCorto;
            if (resExp) {
                resExp.textContent = expNorm || "—";
                resExp.className = "asist-mono " + (expNorm ? "" : "is-muted");
            }
            if (resTit) {
                resTit.textContent = nombreTrim;
                resTit.className = nombreTrim !== "—" ? "" : "is-muted";
            }
            if (resUni) {
                resUni.textContent = domC ? domFormateado(domC) : "—";
                resUni.className = "asist-mono " + (domC ? "" : "is-muted");
            }
            if (resCol) {
                resCol.textContent = String(selCols);
                resCol.className = selCols > 0 ? "" : "is-muted";
            }
            if (resDocs) {
                resDocs.textContent = docOk + "/" + docTotal;
                resDocs.className = docOk === docTotal ? "is-ok" : "is-warn";
            }

            // Revisión Paso 6
            var cardsOk = [valid[0], valid[1], valid[2], true, docOk === docTotal];
            cardsOk.forEach(function (okCard, idx) {
                var card = form.querySelector('[data-rev-card="' + idx + '"]');
                var dot = form.querySelector('[data-rev-dot="' + idx + '"]');
                if (card) card.classList.toggle("is-warn", !okCard);
                if (dot) {
                    dot.classList.toggle("is-ok", okCard);
                    dot.textContent = okCard ? "✓" : "!";
                }
            });

            var tipoPerVal = tipoPerSelect ? tipoPerSelect.value : "PersonaFisica";
            var licTexto = licInput && licInput.value.trim() ? licInput.value.trim() : "Sin asignar";
            setRevDato("tipo", tipoVal === "Renovacion" ? "Renovación" : "Nueva habilitación");
            setRevDato("exp", expNorm || "Falta", expNorm ? "" : "is-error");
            setRevDato("lic", licTexto, licTexto === "Sin asignar" ? "is-warn" : "");

            setRevDato("nombre", nombreTrim, nombreTrim === "—" ? "is-error" : "");
            setRevDato("doc", docFmt || "Falta", docFmt ? "" : "is-error");
            var mailTrim = correoInput && correoInput.value.trim() ? correoInput.value.trim() : "Falta";
            setRevDato("correo", mailTrim, mailTrim === "Falta" ? "is-error" : "");
            setRevDato("tipoPer", tipoPerVal === "PersonaJuridica" ? "Persona jurídica" : "Persona física");

            setRevDato("dom", domC ? domFormateado(domC) : "Falta", domC ? "" : "is-error");
            setRevDato("marca", marcaVehInput && marcaVehInput.value.trim() ? marcaVehInput.value.trim() : "—");
            setRevDato("asientos", asientosInput && asientosInput.value ? asientosInput.value : "15");
            var alcanceVal = alcanceSelect ? alcanceSelect.value : "Comunal";
            var partidoVal = partidoSelect && partidoSelect.value ? partidoSelect.value : "—";
            setRevDato("servicio", alcanceVal + " · " + partidoVal);

            setRevDato("choferes", chofCount > 0 ? chofCount + " asignado(s)" : "Sin asignar", chofCount > 0 ? "" : "is-warn");
            setRevDato("celadores", celCount > 0 ? celCount + " asignado(s)" : "Sin asignar", celCount > 0 ? "" : "is-warn");
            setRevDato("colegios", selCols > 0 ? selCols + " asignado(s)" : "Sin asignar", selCols > 0 ? "" : "is-warn");

            setRevDato("docPresentados", docOk + " de " + docTotal);
            setRevDato("docPendientes", docOk === docTotal ? "Ninguno" : String(docTotal - docOk), docOk === docTotal ? "" : "is-warn");

            // Switch Presentar & Botones
            var quierePresentar = !presentarCheck || presentarCheck.checked;
            if (switchBtn) switchBtn.setAttribute("aria-checked", String(quierePresentar));
            if (switchTrack) switchTrack.classList.toggle("is-on", quierePresentar);
            if (switchNota) {
                switchNota.textContent = !quierePresentar
                    ? "Se guarda como borrador para seguir después."
                    : docOk === docTotal
                        ? "Queda en estado Presentada y pasa a revisión."
                        : "Con documentación incompleta se guarda como borrador.";
            }

            if (btnSigTxt) {
                btnSigTxt.textContent = estado.paso === 4 && docOk < docTotal
                    ? "Seguir con " + (docTotal - docOk) + " pendiente(s)"
                    : "Siguiente";
            }

            if (btnSubmit) {
                btnSubmit.textContent = quierePresentar && docOk === docTotal
                    ? "Presentar solicitud"
                    : "Guardar solicitud";
            }

            // Visibilidad navegación inferior
            var esPrimero = estado.paso === 0;
            var esUltimo = estado.paso === pasosEls.length - 1;
            if (btnCancelar) btnCancelar.hidden = !esPrimero;
            if (btnAnterior) btnAnterior.hidden = esPrimero;
            if (btnSiguiente) btnSiguiente.hidden = esUltimo;
            if (btnSubmit) btnSubmit.hidden = !esUltimo;
        }

        function irAPaso(destino, focoPrimerError) {
            if (destino < 0 || destino >= pasosEls.length) return;
            estado.dir = destino < estado.paso ? "back" : "fwd";
            estado.paso = destino;
            if (destino > estado.max) estado.max = destino;

            pasosEls.forEach(function (fs, i) {
                var activo = i === estado.paso;
                fs.classList.toggle("is-active", activo);
                fs.classList.remove("asist-entra-der", "asist-entra-izq");
                if (activo && !reduceMotion) {
                    void fs.offsetWidth;
                    fs.classList.add(estado.dir === "back" ? "asist-entra-izq" : "asist-entra-der");
                }
            });

            var activeFs = pasosEls[estado.paso];
            if (cardKicker) cardKicker.textContent = "Paso " + (estado.paso + 1);
            if (cardTitulo && activeFs) cardTitulo.textContent = activeFs.dataset.titulo || "";
            if (cardAyuda && activeFs) cardAyuda.textContent = activeFs.dataset.ayuda || "";

            actualizarTodoUi();

            if (focoPrimerError) {
                var errs = obtenerErroresPaso(estado.paso);
                if (errs.length && errs[0].campo) {
                    errs[0].campo.focus();
                }
            }
        }

        // Sincronización de tarjetas radio + radiogroups
        function sincronizarGrupoRadio(nombreSelect, valor) {
            form.querySelectorAll('[data-radio-sync="' + nombreSelect + '"]').forEach(function (btn) {
                var on = btn.dataset.radioVal === valor;
                btn.classList.toggle("is-on", on);
                btn.setAttribute("aria-checked", String(on));
            });
        }

        form.querySelectorAll("[data-radio-sync]").forEach(function (btn) {
            btn.addEventListener("click", function () {
                var targetId = btn.dataset.radioSync;
                var val = btn.dataset.radioVal || "";
                var sel = document.getElementById(targetId);
                if (sel) sel.value = val;
                sincronizarGrupoRadio(targetId, val);
                actualizarTodoUi();
            });
        });

        form.querySelectorAll('[role="radiogroup"]').forEach(function (group) {
            group.addEventListener("keydown", function (event) {
                var radios = Array.from(group.querySelectorAll('[role="radio"]'));
                var actual = document.activeElement;
                var idx = radios.indexOf(actual);
                if (idx < 0 || !radios.length) return;
                var sig = null;
                if (event.key === "ArrowRight" || event.key === "ArrowDown") sig = (idx + 1) % radios.length;
                else if (event.key === "ArrowLeft" || event.key === "ArrowUp") sig = (idx - 1 + radios.length) % radios.length;
                if (sig !== null) {
                    event.preventDefault();
                    radios[sig].focus();
                    radios[sig].click();
                }
            });
        });

        // Tarjetas de vehículos en Paso 3 (padrón + titular + manual)
        function seleccionarTarjetaVehiculo(btn) {
            if (!vehGrid) return;
            vehGrid.querySelectorAll("[data-veh-card]").forEach(function (c) {
                var on = c === btn;
                c.classList.toggle("is-on", on);
                c.setAttribute("aria-checked", String(on));
            });

            var vehId = btn.dataset.vehId || "";
            if (vehSelect) vehSelect.value = vehId;

            if (btn.dataset.vehManual === "true") {
                if (domVehInput) domVehInput.value = "";
                if (anioVehInput) anioVehInput.value = String(anioActual - 2);
                if (marcaVehInput) marcaVehInput.value = "";
                if (asientosInput) asientosInput.value = "15";
            } else {
                if (domVehInput && btn.dataset.dominio) domVehInput.value = btn.dataset.dominio;
                if (anioVehInput && btn.dataset.anio) anioVehInput.value = btn.dataset.anio;
                if (marcaVehInput && btn.dataset.marca) marcaVehInput.value = btn.dataset.marca;
                if (asientosInput && btn.dataset.asientos) asientosInput.value = btn.dataset.asientos;
            }
            actualizarTodoUi();
        }

        function crearTarjetaVehiculo(datos) {
            var btn = document.createElement("button");
            btn.type = "button";
            btn.setAttribute("role", "radio");
            btn.setAttribute("aria-checked", "false");
            btn.setAttribute("data-veh-card", "");
            btn.setAttribute("data-veh-titular", "true");
            btn.setAttribute("data-veh-id", datos.Id || "");
            btn.setAttribute("data-dominio", datos.Dominio || "");
            btn.setAttribute("data-marca", datos.MarcaModelo || "");
            btn.setAttribute("data-anio", String(datos.AnioInscripcion || ""));
            btn.setAttribute("data-asientos", String(datos.CapacidadAsientos || 15));
            btn.className = "asist-opcion asist-opcion--veh";

            var k = document.createElement("span");
            k.className = "asist-opcion__kicker";
            k.textContent = "Del padrón del titular";
            btn.appendChild(k);

            var t = document.createElement("span");
            t.className = "asist-opcion__t";
            t.textContent = domFormateado(compacto(datos.Dominio)) + " · " + (datos.MarcaModelo || "Unidad");
            btn.appendChild(t);

            var s = document.createElement("span");
            s.className = "asist-opcion__s";
            s.textContent = (datos.AnioInscripcion || "—") + " · " + (datos.CapacidadAsientos || 15) + " asientos";
            btn.appendChild(s);

            return btn;
        }

        if (vehGrid) {
            vehGrid.addEventListener("click", function (event) {
                var card = event.target && event.target.closest ? event.target.closest("[data-veh-card]") : null;
                if (card) seleccionarTarjetaVehiculo(card);
            });
        }

        // Eventos del botón Usar estos datos (dentro de #resultado-persona cargado vía HTMX)
        var resultadoPersona = document.getElementById("resultado-persona");
        if (resultadoPersona) {
            resultadoPersona.addEventListener("click", function (event) {
                var btnUsar = event.target && event.target.closest ? event.target.closest("[data-usar-persona]") : null;
                if (!btnUsar) return;

                if (nombreInput && btnUsar.dataset.nombre) nombreInput.value = btnUsar.dataset.nombre;
                if (domInput && btnUsar.dataset.domicilio) domInput.value = btnUsar.dataset.domicilio;
                if (correoInput && btnUsar.dataset.correo) correoInput.value = btnUsar.dataset.correo;
                if (tipoPerSelect && btnUsar.dataset.tipoTitular) {
                    tipoPerSelect.value = btnUsar.dataset.tipoTitular;
                    sincronizarGrupoRadio("TipoTitular", btnUsar.dataset.tipoTitular);
                }
                if (partidoSelect && btnUsar.dataset.partido) {
                    var opcPartido = Array.from(partidoSelect.options).find(function (o) {
                        return o.value.toLowerCase() === btnUsar.dataset.partido.toLowerCase();
                    });
                    if (opcPartido) partidoSelect.value = opcPartido.value;
                }

                // Cargar vehículos del titular en Paso 3
                if (vehGrid && btnUsar.dataset.vehiculosJson) {
                    try {
                        var vehiculosTit = JSON.parse(btnUsar.dataset.vehiculosJson);
                        if (Array.isArray(vehiculosTit)) {
                            vehGrid.querySelectorAll('[data-veh-titular="true"]').forEach(function (el) { el.remove(); });
                            var manualCard = vehGrid.querySelector('[data-veh-manual="true"]');
                            var tarjetasNuevas = [];

                            vehiculosTit.forEach(function (v) {
                                var yaExiste = Array.from(vehGrid.querySelectorAll("[data-veh-card]")).find(function (c) {
                                    return (c.dataset.dominio || "").toUpperCase() === (v.Dominio || "").toUpperCase();
                                });
                                if (yaExiste) {
                                    tarjetasNuevas.push(yaExiste);
                                    return;
                                }
                                var cardNueva = crearTarjetaVehiculo(v);
                                if (manualCard) vehGrid.insertBefore(cardNueva, manualCard);
                                else vehGrid.appendChild(cardNueva);
                                tarjetasNuevas.push(cardNueva);
                            });

                            if (tarjetasNuevas.length > 0) {
                                seleccionarTarjetaVehiculo(tarjetasNuevas[0]);
                            }
                        }
                    } catch (_) {
                        // Ignorar si JSON inválido
                    }
                }

                btnUsar.textContent = "✓ Datos cargados";
                actualizarTodoUi();
                mostrarToast("Completamos los datos del titular.");
            });
        }

        // Contador de asientos (- / +)
        function ajustarAsientos(delta) {
            if (!asientosInput) return;
            var actual = parseInt(asientosInput.value || "15", 10);
            if (isNaN(actual)) actual = 15;
            var nuevo = Math.max(1, Math.min(60, actual + delta));
            asientosInput.value = String(nuevo);
            actualizarTodoUi();
        }

        if (btnMenosAsientos) btnMenosAsientos.addEventListener("click", function () { ajustarAsientos(-1); });
        if (btnMasAsientos) btnMasAsientos.addEventListener("click", function () { ajustarAsientos(1); });

        // Switch PresentarInmediatamente
        if (switchBtn && presentarCheck) {
            switchBtn.addEventListener("click", function () {
                presentarCheck.checked = !presentarCheck.checked;
                actualizarTodoUi();
            });
        }

        // Clic en botones del stepper (viven fuera del <form>, dentro de .asist-pagina)
        pagina.addEventListener("click", function (event) {
            var stepBtn = event.target && event.target.closest ? event.target.closest("[data-asist-step-btn]") : null;
            if (!stepBtn || stepBtn.disabled) return;
            var pasoDest = parseInt(stepBtn.dataset.asistStepBtn || "0", 10);
            if (pasoDest <= estado.max) {
                irAPaso(pasoDest, false);
            }
        });

        // Botones Marcar todos / Desmarcar documentos
        form.addEventListener("click", function (event) {
            var btnDoc = event.target && event.target.closest ? event.target.closest("[data-checklist-accion]") : null;
            if (btnDoc) {
                var marcar = btnDoc.dataset.checklistAccion === "todos";
                form.querySelectorAll('input[name="DocumentosSeleccionados"]').forEach(function (cb) {
                    cb.checked = marcar;
                });
                actualizarTodoUi();
                return;
            }

            var btnChip = event.target && event.target.closest ? event.target.closest("#crear-chips-colegios [data-crear-quitar-colegio]") : null;
            if (btnChip) {
                if (!colegiosMap) colegiosMap = leerColegiosIniciales();
                colegiosMap.delete((btnChip.dataset.crearQuitarColegio || "").trim().toLowerCase());
                sincronizarColegios();
                actualizarTodoUi();
                return;
            }

            var btnEditar = event.target && event.target.closest ? event.target.closest("[data-asist-ir]") : null;
            if (btnEditar) {
                var dest = parseInt(btnEditar.dataset.asistIr || "0", 10);
                irAPaso(dest, false);
            }
        });

        form.addEventListener("change", function (event) {
            var t = event.target;
            if (!t) return;
            if (t.matches("#crear-lista-colegios input[data-crear-colegio-cb]")) {
                if (!colegiosMap) colegiosMap = leerColegiosIniciales();
                var val = (t.value || "").trim();
                var key = val.toLowerCase();
                if (t.checked) colegiosMap.set(key, val);
                else colegiosMap.delete(key);
                sincronizarColegios();
            }
            actualizarTodoUi();
        });

        form.addEventListener("input", function () {
            actualizarTodoUi();
        });

        // HTMX después de buscar colegios o crear vehículo desde modal
        document.body.addEventListener("htmx:afterSwap", function (event) {
            var target = event.detail && event.detail.target;
            if (!target) return;
            if (target.id === "crear-resultados-colegios") {
                sincronizarColegios();
                actualizarTodoUi();
            } else if (target.id === "VehiculoSeleccionadoId" && vehGrid) {
                var opc = vehSelect ? vehSelect.options[vehSelect.selectedIndex] : null;
                if (opc && opc.value) {
                    var nuevaCard = crearTarjetaVehiculo({
                        Id: opc.value,
                        Dominio: opc.dataset.dominio || "",
                        MarcaModelo: opc.dataset.marca || "",
                        AnioInscripcion: opc.dataset.anio || "",
                        CapacidadAsientos: opc.dataset.asientos || 15
                    });
                    nuevaCard.removeAttribute("data-veh-titular");
                    var kickerEl = nuevaCard.querySelector(".asist-opcion__kicker");
                    if (kickerEl) kickerEl.textContent = "Del padrón";
                    var manual = vehGrid.querySelector('[data-veh-manual="true"]');
                    if (manual) vehGrid.insertBefore(nuevaCard, manual);
                    else vehGrid.appendChild(nuevaCard);
                    seleccionarTarjetaVehiculo(nuevaCard);
                    mostrarToast("Vehículo agregado al padrón.");
                }
            }
        });

        if (btnAnterior) {
            btnAnterior.addEventListener("click", function () {
                irAPaso(estado.paso - 1, false);
            });
        }

        if (btnSiguiente) {
            btnSiguiente.addEventListener("click", function () {
                var errs = obtenerErroresPaso(estado.paso);
                if (errs.length > 0) {
                    estado.intentos[estado.paso] = true;
                    actualizarTodoUi();
                    if (errs[0].campo) errs[0].campo.focus();
                    return;
                }
                irAPaso(estado.paso + 1, false);
            });
        }

        form.addEventListener("submit", function (event) {
            for (var i = 0; i <= 2; i++) {
                var errs = obtenerErroresPaso(i);
                if (errs.length > 0) {
                    event.preventDefault();
                    estado.intentos[i] = true;
                    irAPaso(i, true);
                    return;
                }
            }

            if (expInput) {
                var norm = expNormalizado(expInput.value);
                if (norm) expInput.value = norm;
            }
            if (domVehInput) {
                domVehInput.value = compacto(domVehInput.value);
            }
            sincronizarColegios();
        });

        sincronizarColegios();
        irAPaso(estado.paso, false);
    }

    function inicializarLogin() {
        var formLogin = document.getElementById("form-login");
        if (!formLogin) return;

        var emailInput = document.getElementById("Input_Email");
        var passInput = document.getElementById("Input_Password");
        var capsEl = document.getElementById("l-caps");
        var vistaLogin = document.getElementById("vista-login");
        var vistaOlvido = document.getElementById("vista-olvido");
        var btnOlvido = document.getElementById("btn-olvido");
        var btnVolver = document.getElementById("btn-volver-login");
        var btnIngresar = document.getElementById("btn-ingresar");
        var btnSpinner = document.getElementById("btn-ingresar-spinner");
        var btnTxt = document.getElementById("btn-ingresar-txt");

        document.querySelectorAll("[data-toggle-pass]").forEach(function (btn) {
            btn.addEventListener("click", function () {
                var target = document.getElementById(btn.dataset.togglePass || "");
                if (!target) return;
                var mostrar = target.type === "password";
                target.type = mostrar ? "text" : "password";
                btn.textContent = mostrar ? "Ocultar" : "Mostrar";
                btn.setAttribute("aria-label", mostrar ? "Ocultar contraseña" : "Mostrar contraseña");
                btn.setAttribute("aria-pressed", String(mostrar));
            });
        });

        if (passInput && capsEl) {
            passInput.addEventListener("keyup", function (e) {
                var activo = !!(e.getModifierState && e.getModifierState("CapsLock"));
                capsEl.textContent = activo ? "⇪ Bloq Mayús está activado" : "";
            });
        }

        if (btnOlvido && vistaLogin && vistaOlvido) {
            btnOlvido.addEventListener("click", function () {
                vistaLogin.hidden = true;
                vistaOlvido.hidden = false;
                if (btnVolver) btnVolver.focus();
            });
        }

        if (btnVolver && vistaLogin && vistaOlvido) {
            btnVolver.addEventListener("click", function () {
                vistaOlvido.hidden = true;
                vistaLogin.hidden = false;
                if (emailInput) emailInput.focus();
            });
        }

        formLogin.addEventListener("submit", function () {
            if (btnIngresar) btnIngresar.disabled = true;
            if (btnSpinner) btnSpinner.hidden = false;
            if (btnTxt) btnTxt.textContent = "Verificando…";
        });
    }

    document.querySelectorAll("[data-print-page]").forEach(function (btn) {
        btn.addEventListener("click", function () {
            window.print();
        });
    });

    inicializarAsistenteSolicitud();
    inicializarLogin();
});
